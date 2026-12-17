using BattleLogic_sandbox.Runner;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects.PlayerChoice;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CPU;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;

namespace BattleLogic_sandbox.Bench
{
    /// <summary>
    /// 「1手読み + ロールバック」を実際に走らせて、1戦あたりの実コストを測る。
    /// ロールバック手段は現状ひとつしかない = seed から作り直して同じ手を打ち直す。
    /// </summary>
    internal static class SearchCostBench
    {
        private static string EncounterId => SandboxEncounter.Id;
        private const string PlayerSkillId = "debug_skill001";

        public static void Run(int baseSeed, int matches)
        {
            Console.WriteLine("---- 調査1c: 1手読み(ロールバック実装)の実コスト ----");
            Console.WriteLine("  Player 側だけ1手読み / Enemy 側は SimpleCpu。評価関数は HP差のみ。");
            Console.WriteLine();

            // ウォームアップ
            RunSearchMatch(baseSeed, 64, out _, out _, out _);

            Sanity(baseSeed, matches);

            foreach (int cap in new[] { 8, 32, 128 })
            {
                var sw = Stopwatch.StartNew();
                long totalReplays = 0, totalDecisions = 0, totalTurns = 0;
                for (int i = 0; i < matches; i++)
                {
                    RunSearchMatch(baseSeed + i, cap, out var replays, out var decisions, out var turns);
                    totalReplays += replays;
                    totalDecisions += decisions;
                    totalTurns += turns;
                }
                sw.Stop();

                double perMatchMs = sw.Elapsed.TotalMilliseconds / matches;
                Console.WriteLine($"  分岐上限 {cap,4}: "
                    + $"{perMatchMs,7:F1} ms/戦 | "
                    + $"リプレイ {(double)totalReplays / matches,5:F0} 回/戦 | "
                    + $"判断点 {(double)totalDecisions / matches,4:F1} 回/戦 | "
                    + $"決着 {(double)totalTurns / matches,4:F1} ターン | "
                    + $"1000戦 {perMatchMs,6:F1} 秒");
            }
            Console.WriteLine();

            DeckCycle(baseSeed, matches);
            ClonePotential();
        }

        /// <summary>
        /// Clone があったら幾らで済むかの下限見積り。
        /// BattleState が抱える可変コレクション（場・山札・手札2つ・ActiveEffect）を
        /// 同じ規模だけ浅くコピーするコスト＝ Clone のコストの下限。
        /// CardInstance / CardDefinition は誰も書き換えないので参照共有で足りる。
        /// </summary>
        private static void ClonePotential()
        {
            Console.WriteLine("---- 参考: Clone を入れた場合のコスト下限（プロキシ計測）----");
            // 中盤の典型: 場30 + 山70 + 手札7/7 + ActiveEffect3
            var field = new List<object>(Enumerable.Range(0, 30).Select(i => (object)i));
            var deck = new List<object>(Enumerable.Range(0, 70).Select(i => (object)i));
            var handA = new List<object>(Enumerable.Range(0, 7).Select(i => (object)i));
            var handB = new List<object>(Enumerable.Range(0, 7).Select(i => (object)i));
            var effects = new List<object>(Enumerable.Range(0, 3).Select(i => (object)i));

            const int n = 200000;
            var sw = Stopwatch.StartNew();
            long sink = 0;
            for (int i = 0; i < n; i++)
            {
                var c = new List<object>(field);
                var d = new List<object>(deck);
                var a = new List<object>(handA);
                var b = new List<object>(handB);
                var e = new List<object>(effects);
                sink += c.Count + d.Count + a.Count + b.Count + e.Count;
            }
            sw.Stop();
            double us = sw.Elapsed.TotalMilliseconds * 1000.0 / n;
            Console.WriteLine($"  可変コレクションの浅いコピー(計117要素): {us,7:F2} us/回  (sink={sink})");
            Console.WriteLine($"  ※ 再構築リプレイ(turn30) は 0.35 ms = {350.0 / us,5:F0} 倍のコスト");
            Console.WriteLine();
        }

        /// <summary>
        /// 「ロールバック探索が本当に効いているか」の健全性チェック。
        /// SimpleCpu 同士と、Player だけ1手読みにした場合の勝率を比べる。
        /// ここが五分なら探索が空回りしている＝以降の速度計測に意味が無い。
        /// </summary>
        private static void Sanity(int baseSeed, int matches)
        {
            int baseWin = 0, baseLose = 0, baseDraw = 0;
            for (int i = 0; i < matches; i++)
            {
                switch (RunSimpleMatch(baseSeed + i))
                {
                    case BattleResultType.PlayerWin: baseWin++; break;
                    case BattleResultType.EnemyWin: baseLose++; break;
                    default: baseDraw++; break;
                }
            }

            int aiWin = 0, aiLose = 0, aiDraw = 0;
            for (int i = 0; i < matches; i++)
            {
                switch (RunSearchMatch(baseSeed + i, 128, out _, out _, out _))
                {
                    case BattleResultType.PlayerWin: aiWin++; break;
                    case BattleResultType.EnemyWin: aiLose++; break;
                    default: aiDraw++; break;
                }
            }

            Console.WriteLine($"  [健全性] Simple vs Simple : Player {baseWin}勝 {baseLose}敗 {baseDraw}分 "
                            + $"(勝率 {100.0 * baseWin / matches:F1}%)");
            Console.WriteLine($"  [健全性] 1手読み vs Simple : Player {aiWin}勝 {aiLose}敗 {aiDraw}分 "
                            + $"(勝率 {100.0 * aiWin / matches:F1}%)");
            Console.WriteLine();
        }

        private static BattleResultType RunSimpleMatch(int seed)
        {
            var cpu = new SimpleCpuActionSelector();
            var facade = new BattleFacadeFactory().Create(
                new BattleStartRequest(EncounterId, PlayerSkillId, (ulong)seed));
            while (true)
            {
                var start = (TurnStartResult)facade.BeginTurn();
                var end = TurnLoop.Play(
                    facade,
                    start.BattleActionRequest,
                    r => cpu.Play(r, facade.CreateView()));
                if (end is BattleFinishedResult f) return f.Winner;
            }
        }

        /// <summary>Player 手番だけ1手読みする1戦。</summary>
        private static BattleResultType RunSearchMatch(
            int seed, int branchCap, out long replays, out long decisions, out int turns)
        {
            replays = 0; decisions = 0; turns = 0;
            var simple = new SimpleCpuActionSelector();
            var history = new List<BattleActionResult>();
            var facade = new BattleFacadeFactory().Create(
                new BattleStartRequest(EncounterId, PlayerSkillId, (ulong)seed));

            while (true)
            {
                var start = (TurnStartResult)facade.BeginTurn();
                var view = facade.CreateView();
                turns = view.Turn;

                var request = start.BattleActionRequest;
                while (true)
                {
                    BattleActionResult chosen;
                    var choices = request.BattleActionRequests;

                    if (view.CurrentActor == BattleActor.Player && choices.Count > 0)
                    {
                        var candidates = Expand(choices, branchCap);
                        if (candidates.Count <= 1)
                        {
                            chosen = candidates.Count == 1
                                ? candidates[0]
                                : simple.Play(request, view);
                        }
                        else
                        {
                            decisions++;
                            int best = int.MinValue;
                            chosen = candidates[0];
                            foreach (var cand in candidates)
                            {
                                // ここが「試して戻す」。戻す手段が無いので毎回作り直す。
                                var probe = Rebuild(seed, history);
                                replays++;
                                int score;
                                try
                                {
                                    TurnLoop.Stop(probe, probe.SubmitAction(cand));
                                    var pv = probe.CreateView();
                                    score = (pv.PlayerHp - pv.EnemyHp) * 10 + pv.PlayerHand.Count;
                                }
                                catch (InvalidOperationException) { continue; }
                                if (score > best) { best = score; chosen = cand; }
                            }
                        }
                    }
                    else
                    {
                        chosen = simple.Play(request, view);
                    }

                    history.Add(chosen);
                    var acted = facade.SubmitAction(chosen);
                    if (acted is not ContinueTurnResult cont) { break; }
                    request = cont.BattleActionRequest;
                    view = facade.CreateView();
                }

                var end = facade.EndTurn();
                if (end is BattleFinishedResult finished) return finished.Winner;
            }
        }

        private static BattleFacade Rebuild(int seed, List<BattleActionResult> history)
        {
            var f = new BattleFacadeFactory().Create(
                new BattleStartRequest(EncounterId, PlayerSkillId, (ulong)seed));
            // ターンの切れ目は履歴に書いていないので、結果の型で見分ける。
            // 履歴がターンの途中で尽きたら、そこが現在地(WaitingAction のまま返す)。
            int i = 0;
            while (true)
            {
                f.BeginTurn();
                bool turnEnded = false;
                while (i < history.Count)
                {
                    if (f.SubmitAction(history[i++]) is ContinueTurnResult) { continue; }
                    turnEnded = true;
                    break;
                }
                if (!turnEnded) { return f; }
                if (f.EndTurn() is BattleFinishedResult) { return f; }
            }
        }

        /// <summary>合法手を「捨ての組み合わせ・深度方向」まで展開して BattleActionResult にする。</summary>
        internal static List<BattleActionResult> Expand(
            IReadOnlyList<BattleActionChoice> choices, int capPerChoice)
        {
            var results = new List<BattleActionResult>();
            foreach (var c in choices)
            {
                if (c is not PlayCardActionChoice play || play.Requests.Count == 0)
                {
                    results.Add(new BattleActionResult(c.ChoiceId, new List<ChoiceAnswer>()));
                    continue;
                }

                var perRequest = play.Requests
                    .Select(r => AnswersFor(r).ToList())
                    .ToList();

                foreach (var combo in CartesianProduct(perRequest, capPerChoice))
                    results.Add(new BattleActionResult(c.ChoiceId, combo));
            }
            return results;
        }

        private static IEnumerable<ChoiceAnswer> AnswersFor(ChoiceRequest r)
        {
            switch (r)
            {
                case DiscardRequest d:
                    foreach (var set in Choose(d.Candidates, d.Count))
                        yield return new DiscardAnswer(d.Id, set);
                    break;
                case DepthDirectionRequest dd:
                    yield return new DepthDirectionAnswer(dd.Id, DepthDirection.Dive);
                    yield return new DepthDirectionAnswer(dd.Id, DepthDirection.Surface);
                    break;
                default:
                    throw new NotSupportedException($"未知の ChoiceRequest: {r.GetType().Name}");
            }
        }

        private static IEnumerable<List<CardInstanceId>> Choose(
            IReadOnlyList<CardInstanceId> source, int k)
        {
            if (k == 0) { yield return new List<CardInstanceId>(); yield break; }
            for (int i = 0; i <= source.Count - k; i++)
            {
                var head = source[i];
                var rest = source.Skip(i + 1).ToList();
                foreach (var tail in Choose(rest, k - 1))
                {
                    tail.Insert(0, head);
                    yield return tail;
                }
            }
        }

        private static IEnumerable<List<ChoiceAnswer>> CartesianProduct(
            List<List<ChoiceAnswer>> lists, int cap)
        {
            var acc = new List<List<ChoiceAnswer>> { new List<ChoiceAnswer>() };
            foreach (var list in lists)
            {
                var next = new List<List<ChoiceAnswer>>();
                foreach (var prefix in acc)
                    foreach (var item in list)
                    {
                        if (next.Count >= cap) break;
                        var copy = new List<ChoiceAnswer>(prefix) { item };
                        next.Add(copy);
                    }
                acc = next;
            }
            return acc;
        }

        // =====================================================
        // 山札一巡（= 対戦中に RNG が消費される頻度）
        // =====================================================
        private static void DeckCycle(int baseSeed, int matches)
        {
            Console.WriteLine("---- 補足: 対戦中の RNG 消費（山札切れリシャッフル）----");
            var cpu = new SimpleCpuActionSelector();
            var drawTotals = new List<int>();

            for (int i = 0; i < matches; i++)
            {
                var facade = new BattleFacadeFactory().Create(
                    new BattleStartRequest(EncounterId, PlayerSkillId, (ulong)(baseSeed + i)));
                int draws = 0;
                while (true)
                {
                    var start = (TurnStartResult)facade.BeginTurn();
                    var view = facade.CreateView();
                    var answer = cpu.Play(start.BattleActionRequest, view);
                    var mid = facade.SubmitAction(answer);
                    draws += CountDraws(mid.Events);
                    var end = facade.EndTurn();
                    draws += CountDraws(end.Events);
                    if (end is BattleFinishedResult) break;
                }
                drawTotals.Add(draws);
            }

            // 初期山札 100 - 初期手札 14 = 86 枚。これを超えたらリシャッフルが起きている。
            int overflowed = drawTotals.Count(d => d > 86);
            Console.WriteLine($"  1戦あたりドロー枚数: avg {drawTotals.Average(),5:F1} / max {drawTotals.Max()}");
            Console.WriteLine($"  山札(86枚)を超えた試合: {overflowed} / {matches} "
                            + $"({100.0 * overflowed / matches:F1}%) = ここで Shuffle が走る");
            Console.WriteLine();
        }

        private static int CountDraws(IReadOnlyList<BattleEvent> events)
        {
            int n = 0;
            foreach (var (e, _) in Log.BattleEventTree.Flatten(events))
                if (e is DrawAppliedEvent d) n += d.DrawCount;
            return n;
        }
    }
}
