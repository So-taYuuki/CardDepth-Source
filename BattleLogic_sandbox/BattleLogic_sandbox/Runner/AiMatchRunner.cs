using System;
using System.Collections.Generic;
using System.IO;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.CPU;
using BattleLogic_sandbox.Log;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;

namespace BattleLogic_sandbox.Runner
{
    /// <summary>
    /// Player 側と Enemy 側に別々の CPU を挿して1戦回す。
    ///
    /// BattleRunner との違いは「両側に同じ CPU を使うか、別々にするか」だけ。
    /// BattleRunner は今までどおり単一 CPU の素の挙動確認用に残してある(役割を混ぜない)。
    /// 出力は MatchResult なので MatchSummary がそのまま使える。
    ///
    /// 先読みする CPU には ClonePositionRebuilder を渡す(既定)。
    /// useReplayRebuilder を立てると旧方式の ReplayPositionRebuilder に切り替わる。
    /// **両者が同じ手を返すことが Clone の正しさの検証**なので、切り替えを残してある。
    /// → Bench/CloneEquivalenceBench
    ///
    /// 確定した手を _history に積むのはこのクラスの責務で、
    /// **手を決めてから積む**(先に積むと Replay 方式のプローブが1手先の局面になる)。
    /// </summary>
    internal sealed class AiMatchRunner
    {
        private static string EncounterId => SandboxEncounter.Id;
        private const string PlayerSkillId = "debug_skill001";

        private readonly ICpuActionSelector _player;
        private readonly ICpuActionSelector _enemy;
        private readonly string? _logDirectory;
        private readonly bool _continueOnError;
        private readonly bool _useReplayRebuilder;

        /// <summary>
        /// 集計を横から足すための口。**MatchStats に入れたくない、目的が一本の計測**
        /// (例: Bench/DiveOutcomeBench) がここに乗る。
        /// null なら何も起きないので、既定の経路は一切変わらない。
        /// </summary>
        private Action<IReadOnlyList<BattleEvent>>? _observer;

        /// <summary>確定した手の観測者。→ ObserveActions</summary>
        private Action<BattleView, BattleActionResult>? _actionObserver;

        /// <summary>直近の試合で確定した手の列。Clone と Replay の一致検証に使う。</summary>
        public IReadOnlyList<BattleActionResult> LastHistory { get; private set; }
            = new List<BattleActionResult>();

        /// <param name="useReplayRebuilder">
        /// 旧方式(seed から打ち直す)で探索させる。**検証用**。
        /// 既定の Clone 方式と結果が1手も違わないことを確かめるためにだけ立てる。
        /// </param>
        public AiMatchRunner(
            ICpuActionSelector player,
            ICpuActionSelector enemy,
            string? logDirectory = null,
            bool continueOnError = false,
            bool useReplayRebuilder = false)
        {
            _player = player;
            _enemy = enemy;
            _logDirectory = logDirectory;
            _continueOnError = continueOnError;
            _useReplayRebuilder = useReplayRebuilder;
        }

        /// <summary>
        /// 1戦ぶんのイベント列を横から受け取る観測者を差す。RunOne の前に呼ぶ。
        /// 試合をまたいで残るので、試合ごとに差し替えること。
        /// </summary>
        public void Observe(Action<IReadOnlyList<BattleEvent>>? observer)
        {
            _observer = observer;
        }

        /// <summary>
        /// 確定した手を、決めたときの View と一緒に受け取る口(2026-11-04)。
        /// イベントには「何を捨てたか・深度をどちらに動かしたか」の答えが出ないので、
        /// 手で打ち直す手順書(Bench/MatchShapeBench)はここから取る。差し替えは Observe と同じ。
        /// </summary>
        public void ObserveActions(Action<BattleView, BattleActionResult>? observer)
        {
            _actionObserver = observer;
        }

        public MatchResult RunOne(int seed)
        {
            StreamWriter? file = _logDirectory == null
                ? null
                : MatchLogFile.Create(_logDirectory, seed);
            try
            {
                var log = new BattleLogWriter(file ?? TextWriter.Null);
                return RunMatch(seed, log);
            }
            finally
            {
                file?.Dispose();
            }
        }

        private MatchResult RunMatch(int seed, BattleLogWriter log)
        {
            var startRequest = new BattleStartRequest(EncounterId, PlayerSkillId, (ulong)seed);
            var facade = new BattleFacadeFactory().Create(startRequest);
            var stats = new MatchStats(facade.CreateView().DepthReached.Length - 1);

            // 確定済みの手。Replay 方式のプローブはこれを打ち直して現在の局面を作る。
            // Clone 方式では使わないが、一致検証のために常に積んでおく。
            var history = new List<BattleActionResult>();
            LastHistory = history;

            IPositionRebuilder rebuilder = _useReplayRebuilder
                ? new ReplayPositionRebuilder(startRequest, history)
                : (IPositionRebuilder)new ClonePositionRebuilder(facade);

            log.WriteMatchStart(seed);

            int turn = 0;
            while (true)
            {
                try
                {
                    var start = (TurnStartResult)facade.BeginTurn();
                    var view = facade.CreateView();
                    turn = view.Turn;
                    log.WriteTurnHeader(view);
                    Record(log, stats, start.Events);

                    var me = view.CurrentActor;
                    var cpu = me == BattleActor.Player ? _player : _enemy;
                    var request = start.BattleActionRequest;
                    while (true)
                    {
                        var answer = cpu.Play(new CpuTurnContext(
                            request, view, me, rebuilder));

                        // 決めてから積む。順序を逆にすると rebuilder が1手ずれる。
                        history.Add(answer);
                        _actionObserver?.Invoke(view, answer);
                        var acted = facade.SubmitAction(answer);
                        Record(log, stats, acted.Events);

                        if (acted is not ContinueTurnResult cont) { break; }
                        request = cont.BattleActionRequest;
                        view = facade.CreateView();
                    }

                    var end = facade.EndTurn();
                    Record(log, stats, end.Events);

                    if (end is BattleFinishedResult finished)
                    {
                        stats.Finish();
                        log.WriteMatchEnd(finished.Winner, turn);
                        return new MatchResult(seed, finished.Winner, turn, stats);
                    }
                }
                catch (Exception ex) when (_continueOnError)
                {
                    var message = $"{ex.GetType().Name}: {ex.Message}";
                    log.WriteFailure(turn, message);
                    stats.Finish();
                    return MatchResult.Crashed(seed, turn, stats, message);
                }
            }
        }

        private void Record(
            BattleLogWriter log,
            MatchStats stats,
            IReadOnlyList<BattleEvent> events)
        {
            log.WriteEvents(events);
            stats.Consume(events);
            _observer?.Invoke(events);
        }
    }
}
