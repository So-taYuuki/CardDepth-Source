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
    /// BattleFacade の3メソッドを回すだけ。ターン進行・勝敗判定・手番交代は
    /// すべて EndTurn の中にあるので、ここはルールを一切知らない。
    /// </summary>
    internal sealed class BattleRunner
    {
        private static string EncounterId => SandboxEncounter.Id;
        private const string PlayerSkillId = "debug_skill001";

        private readonly string? _logDirectory;
        private readonly bool _continueOnError;

        /// <param name="logDirectory">明細ログの出力先。null なら書かない。</param>
        /// <param name="continueOnError">
        /// true にすると例外を握って次の試合へ進む。
        /// 挙動が固まるまでは false のまま(バグが「失敗1件」に丸められると気づけない)。
        /// </param>
        public BattleRunner(string? logDirectory, bool continueOnError = false)
        {
            _logDirectory = logDirectory;
            _continueOnError = continueOnError;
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
            var cpu = new SimpleCpuActionSelector();
            var facade = new BattleFacadeFactory().Create(
                new BattleStartRequest(EncounterId, PlayerSkillId, (ulong)seed));

            // 深度ルールは局面で変わらないので、頭で1回だけ書く。
            var firstView = facade.CreateView();
            var stats = new MatchStats(firstView.DepthReached.Length - 1);
            log.WriteMatchStart(seed, firstView);

            int turn = 0;
            while (true)
            {
                try
                {
                    var start = (TurnStartResult)facade.BeginTurn();

                    // Target は BeginTurn の中で再生成されるので、View はその後に取る。
                    var view = facade.CreateView();
                    turn = view.Turn;
                    log.WriteTurnHeader(view);
                    Record(log, stats, start.Events);

                    var request = start.BattleActionRequest;
                    while (true)
                    {
                        var acted = facade.SubmitAction(cpu.Play(request, view));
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

        private static void Record(
            BattleLogWriter log,
            MatchStats stats,
            IReadOnlyList<BattleEvent> events)
        {
            log.WriteEvents(events);
            stats.Consume(events);
        }
    }
}
