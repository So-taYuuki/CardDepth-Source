using BattleLogic_sandbox.Runner;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.Cards.Effects.PlayerChoice;
using BattleLogic.Core.CPU;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;

namespace BattleLogic_sandbox.Bench
{
    /// <summary>
    /// 探索型 CPU が成立するかの実測。ゲームロジックには一切触らない。
    /// BattleRunner / MatchSummary とは独立（あちらは通常の対戦集計用）。
    /// </summary>
    internal static class AiFeasibilityBench
    {
        private static string EncounterId => SandboxEncounter.Id;
        private const string PlayerSkillId = "debug_skill001";

        /// <summary>1試合ぶんの行動記録。seed + これで完全再現できるか？を試すための箱。</summary>
        internal sealed class Recorded
        {
            public int Seed;
            public List<BattleActionResult> Actions = new();
            public BattleResultType Winner;
            public int Turns;
            public string Fingerprint = "";
            public List<int> RawChoices = new();       // BattleActionChoice の個数
            public List<long> ExpandedChoices = new(); // 捨て組み合わせまで展開した数
        }

        public static void Run(int baseSeed, int matches)
        {
            Console.WriteLine("================ AI 実現可能性ベンチ ================");
            Console.WriteLine($"baseSeed={baseSeed} / matches={matches}");
            Console.WriteLine();

            var records = new List<Recorded>();
            for (int i = 0; i < matches; i++) records.Add(Record(baseSeed + i));

            Determinism(records);
            Timing(baseSeed, records);
            Branching(records);
            SearchCostBench.Run(baseSeed, Math.Min(matches, 150));
            ViewInventory(baseSeed);
        }

        // =====================================================
        // 記録つき1戦（分岐数もここで数える）
        // =====================================================
        private static Recorded Record(int seed)
        {
            var rec = new Recorded { Seed = seed };
            var cpu = new SimpleCpuActionSelector();
            var facade = new BattleFacadeFactory().Create(
                new BattleStartRequest(EncounterId, PlayerSkillId, (ulong)seed));

            while (true)
            {
                var start = (TurnStartResult)facade.BeginTurn();
                var view = facade.CreateView();
                rec.Turns = view.Turn;

                var choices = start.BattleActionRequest.BattleActionRequests;
                rec.RawChoices.Add(choices.Count);
                rec.ExpandedChoices.Add(CountExpanded(choices));

                var end = TurnLoop.Play(
                    facade,
                    start.BattleActionRequest,
                    r =>
                    {
                        var answer = cpu.Play(r, facade.CreateView());
                        rec.Actions.Add(answer);
                        return answer;
                    });
                if (end is BattleFinishedResult finished)
                {
                    rec.Winner = finished.Winner;
                    rec.Fingerprint = Fingerprint(facade.CreateView());
                    return rec;
                }
            }
        }

        /// <summary>捨てカードの組み合わせ・深度方向まで展開した1手の分岐数。</summary>
        private static long CountExpanded(IReadOnlyList<BattleActionChoice> choices)
        {
            long total = 0;
            foreach (var c in choices)
            {
                if (c is PlayCardActionChoice play)
                {
                    long n = 1;
                    foreach (var r in play.Requests) n *= RequestBranches(r);
                    total += n;
                }
                else total += 1; // Pass / Skill は分岐なし
            }
            return total;
        }

        private static long RequestBranches(ChoiceRequest r) => r switch
        {
            DiscardRequest d => Combination(d.Candidates.Count, d.Count),
            DepthDirectionRequest => 2,
            _ => 1
        };

        private static long Combination(int n, int k)
        {
            if (k < 0 || k > n) return 0;
            k = Math.Min(k, n - k);
            long result = 1;
            for (int i = 1; i <= k; i++) result = result * (n - k + i) / i;
            return result;
        }

        // =====================================================
        // 調査1a: 「seed から作り直して打ち直す」が再現するか
        // =====================================================
        private static void Determinism(List<Recorded> records)
        {
            Console.WriteLine("---- 調査1a: 再構築リプレイの再現性 ----");
            int ok = 0, ng = 0;
            foreach (var rec in records)
            {
                var replayed = Replay(rec.Seed, rec.Actions, rec.Actions.Count);
                var fp = Fingerprint(replayed.CreateView());
                if (fp == rec.Fingerprint) ok++;
                else
                {
                    ng++;
                    if (ng <= 3)
                    {
                        Console.WriteLine($"  [NG] seed={rec.Seed}");
                        Console.WriteLine($"       元  : {rec.Fingerprint}");
                        Console.WriteLine($"       再現: {fp}");
                    }
                }
            }
            Console.WriteLine($"  一致 {ok} / 不一致 {ng}  (計 {records.Count} 戦)");
            Console.WriteLine();
        }

        private static BattleFacade Replay(
            int seed, List<BattleActionResult> actions, int upTo)
        {
            var facade = new BattleFacadeFactory().Create(
                new BattleStartRequest(EncounterId, PlayerSkillId, (ulong)seed));
            // ターンの切れ目は履歴に書いていないので、結果の型で見分ける。
            int i = 0;
            while (i < upTo)
            {
                facade.BeginTurn();
                bool turnEnded = false;
                while (i < upTo)
                {
                    if (facade.SubmitAction(actions[i++]) is ContinueTurnResult) { continue; }
                    turnEnded = true;
                    break;
                }
                if (!turnEnded) { return facade; }
                if (facade.EndTurn() is BattleFinishedResult) { return facade; }
            }
            return facade;
        }

        private static string Fingerprint(BattleView v)
        {
            string Hand(IReadOnlyList<CardView> h) =>
                string.Join(",", h.Select(c => c.Id.Value + ":" + c.CardNumber));
            return $"T{v.Turn} D{v.Depth} G{v.CurrentTarget} F{v.FieldTopNumber} "
                 + $"P{v.PlayerHp} E{v.EnemyHp} U{v.CurrentActor} "
                 + $"| P[{Hand(v.PlayerHand)}] | E[{Hand(v.EnemyHand)}]";
        }

        // =====================================================
        // 調査1b: 速度
        // =====================================================
        private static void Timing(int baseSeed, List<Recorded> records)
        {
            Console.WriteLine("---- 調査1b: 「作り直して打ち直す」の実測コスト ----");

            for (int i = 0; i < 5; i++)
                Replay(baseSeed, records[0].Actions, records[0].Actions.Count);

            const int createN = 2000;
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < createN; i++)
                new BattleFacadeFactory().Create(
                    new BattleStartRequest(EncounterId, PlayerSkillId, (ulong)baseSeed));
            sw.Stop();
            double createUs = sw.Elapsed.TotalMilliseconds * 1000.0 / createN;
            Console.WriteLine($"  Facade生成(100枚デッキ構築+シャッフル+14ドロー): {createUs,8:F1} us/回");

            int totalTurns = records.Sum(r => r.Actions.Count);
            sw.Restart();
            foreach (var r in records) Replay(r.Seed, r.Actions, r.Actions.Count);
            sw.Stop();
            double perMatchMs = sw.Elapsed.TotalMilliseconds / records.Count;
            double perTurnUs = sw.Elapsed.TotalMilliseconds * 1000.0 / totalTurns;
            double avgTurns = (double)totalTurns / records.Count;
            Console.WriteLine($"  1戦フルリプレイ(平均{avgTurns,4:F1}ターン)         : {perMatchMs,8:F3} ms/戦");
            Console.WriteLine($"  1ターン進行(Begin+Submit+End)          : {perTurnUs,8:F1} us/ターン");

            Console.WriteLine();
            Console.WriteLine("  ▼ ロールバック1回 = 生成 + N ターン再実行 のコスト");
            Console.WriteLine("     turnN |  1回あたり  | 分岐20を試す | 深さ2相当(400回)");
            foreach (int n in new[] { 5, 10, 20, 30, 50 })
            {
                var pick = records.FirstOrDefault(r => r.Actions.Count > n);
                if (pick == null) continue;
                const int iter = 200;
                sw.Restart();
                for (int i = 0; i < iter; i++) Replay(pick.Seed, pick.Actions, n);
                sw.Stop();
                double oneMs = sw.Elapsed.TotalMilliseconds / iter;
                Console.WriteLine(
                    $"     {n,5} | {oneMs,7:F3} ms | {oneMs * 20,8:F1} ms | {oneMs * 400 / 1000.0,8:F2} s");
            }
            Console.WriteLine();
        }

        // =====================================================
        // 調査3: 分岐数
        // =====================================================
        private static void Branching(List<Recorded> records)
        {
            Console.WriteLine("---- 調査3: 1手の分岐数 ----");
            var raw = records.SelectMany(r => r.RawChoices).Select(x => (long)x).ToList();
            var exp = records.SelectMany(r => r.ExpandedChoices).ToList();

            void Stat(string label, List<long> xs)
            {
                var s = xs.OrderBy(x => x).ToList();
                Console.WriteLine(
                    $"  {label,-30}: avg {xs.Average(),6:F2} / median {s[s.Count / 2],4} " +
                    $"/ p90 {s[(int)(s.Count * 0.90)],5} / p99 {s[(int)(s.Count * 0.99)],6} / max {s[s.Count - 1],7}");
            }
            Stat("合法手(カード/スキル/パス)", raw);
            Stat("捨て組み合わせまで展開", exp);

            Console.WriteLine();
            Console.WriteLine("  展開後分岐数のヒストグラム:");
            var buckets = new (string label, Func<long, bool> hit)[]
            {
                ("      1", x => x == 1),
                ("    2-5", x => x >= 2 && x <= 5),
                ("   6-20", x => x >= 6 && x <= 20),
                ("  21-50", x => x >= 21 && x <= 50),
                (" 51-200", x => x >= 51 && x <= 200),
                ("201-999", x => x >= 201 && x <= 999),
                ("  1000+", x => x >= 1000),
            };
            foreach (var b in buckets)
            {
                int c = exp.Count(b.hit);
                Console.WriteLine(
                    $"    {b.label} : {c,6} ({100.0 * c / exp.Count,5:F1}%)  "
                    + new string('#', c * 40 / exp.Count));
            }
            Console.WriteLine();
        }

        // =====================================================
        // 調査4: BattleView から何が取れるか
        // =====================================================
        private static void ViewInventory(int seed)
        {
            Console.WriteLine("---- 調査4: BattleView の公開情報 ----");
            var facade = new BattleFacadeFactory().Create(
                new BattleStartRequest(EncounterId, PlayerSkillId, (ulong)seed));
            facade.BeginTurn();
            var v = facade.CreateView();
            Console.WriteLine($"  実値例 : Turn={v.Turn} Depth={v.Depth} Target={v.CurrentTarget} "
                            + $"FieldTop={v.FieldTopNumber} PlayerHp={v.PlayerHp} EnemyHp={v.EnemyHp} "
                            + $"CurrentActor={v.CurrentActor}");
            Console.WriteLine($"           PlayerHand={v.PlayerHand.Count}枚 / EnemyHand={v.EnemyHand.Count}枚 (=相手手札は全知)");
            Console.WriteLine();
            Console.WriteLine("  BattleView の public プロパティ:");
            foreach (var p in typeof(BattleView).GetProperties())
                Console.WriteLine($"    - {p.PropertyType.Name,-24} {p.Name}");
            Console.WriteLine();
            Console.WriteLine("  CardView の public プロパティ:");
            foreach (var p in typeof(CardView).GetProperties())
                Console.WriteLine($"    - {p.PropertyType.Name,-24} {p.Name}");
            Console.WriteLine();
        }
    }
}
