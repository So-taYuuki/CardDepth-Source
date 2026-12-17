using BattleLogic_sandbox.Runner;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.CPU;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;

namespace BattleLogic_sandbox.Bench
{
    /// <summary>
    /// **成立判定の写像を、Core を触らずに机上比較する。**
    ///
    /// 手順:
    ///  1. 現行ルールで N 戦回し、毎ターンの (場のトップ F / ターゲット T / 手札の値) を全部記録する
    ///  2. その同じ局面に候補写像を当て直して、「出せる枚数」がどう変わるかを数える
    ///
    /// ⚠ **限界。**写像を変えれば打ち筋が変わり、場のトップの分布も変わる。
    ///    ここで出るのは「**今の局面分布のまま**写像だけ差し替えたら」の値であって、
    ///    本番の値ではない。**候補を絞るための道具**であって、確定値ではない。
    ///    確定させるには Core の EstablishmentDefault を差し替えて実際に回す必要がある。
    ///
    /// 検算: 候補 "現行" は <c>--legal</c> の数字と一致しなければならない。
    ///       ズレたら記録か再計算が壊れている。
    /// </summary>
    internal static class MappingStudy
    {
        /// <summary>1局面ぶんの記録。手札は「値」だけあれば足りる。</summary>
        private readonly struct Situation
        {
            public readonly int FieldTop;
            public readonly int Target;
            public readonly int[] HandNumbers;

            public Situation(int fieldTop, int target, int[] handNumbers)
            {
                FieldTop = fieldTop;
                Target = target;
                HandNumbers = handNumbers;
            }
        }

        private sealed class Candidate
        {
            public string Name = "";
            public string Note = "";
            /// <summary>F / C / T を受けて (和, 差, 積) が成立したかを返す。</summary>
            public Func<int, int, int, (bool sum, bool sub, bool mul)> Match = null!;
            /// <summary>列挙表を出すときに使う T。局面ごとの T を写す。</summary>
            public Func<int, int> MapTarget = t => t;

            /// <summary>
            /// 出した札で**次の場のトップが何になるか**。既定は「出した札の値そのもの」= 現行。
            /// ここを変えると「出す条件」と「残す盤面」が切り離せる。
            /// </summary>
            public Func<int, int, int> NextField = (field, card) => card;
        }

        // 「6なら1、12なら2」= 5 で畳む。0 基点(5→0)と 1 基点(5→5)で挙動が変わるので両方見る。
        private static int Fold0(int v, int m) => ((v % m) + m) % m;
        private static int Fold1(int v, int m) => v == 0 ? 0 : ((v - 1) % m) + 1;

        /// <summary>
        /// 「出した札で次の場のトップが何になるか」の候補。
        /// **合法性の式は触らない**ので、どれを選んでもプレイアビリティは現行のまま。
        /// 動くのは連鎖の形(縛りと作りやすさの結びつき)だけ。
        /// </summary>
        private static IEnumerable<(string name, string note, Func<int, int, int> f)>
            NextFieldCandidates()
        {
            yield return ("場=C(現行)", "出した札の値そのもの", (f, c) => c);
            yield return ("場=(F+C)%5", "和の連鎖", (f, c) => Fold0(f + c, 5));
            yield return ("場=(F+C)%6", "和の連鎖(6状態)", (f, c) => Fold0(f + c, 6));
            yield return ("場=(F*C)%6", "積の連鎖(6状態)", (f, c) => Fold0(f * c, 6));
            yield return ("場=|F-C|", "差の連鎖", (f, c) => Math.Abs(f - c));
            yield return ("場=(C+1)%6", "出した札の1つ上。最小の非対称化", (f, c) => Fold0(c + 1, 6));
            yield return ("場=5-C", "出した札の鏡", (f, c) => 5 - c);
        }

        private static List<Candidate> Candidates()
        {
            var list = new List<Candidate>();

            list.Add(new Candidate
            {
                Name = "旧(畳みなし)",
                Note = "2026-08-27 まで。F+C==T / |F-C|==T / F*C==T",
                Match = (f, c, t) => (f + c == t, Math.Abs(f - c) == t, f * c == t),
            });

            // **いまの Core の実装。**Establishment.cs が正本なので、向こうを変えたらここも変える。
            list.Add(new Candidate
            {
                Name = "現行(和と積を法5)",
                Note = "2026-08-27 から。差は値域 0〜5 なので畳まない",
                Match = (f, c, t) => ((f + c) % 5 == t,
                                      Math.Abs(f - c) == t,
                                      (f * c) % 5 == t),
            });

            // ---- 畳む系 ----
            list.Add(new Candidate
            {
                Name = "法5(0基点)",
                Note = "5→0, 6→1, 12→2",
                Match = (f, c, t) => (Fold0(f + c, 5) == t,
                                      Fold0(Math.Abs(f - c), 5) == t,
                                      Fold0(f * c, 5) == t),
            });
            list.Add(new Candidate
            {
                Name = "法5(1基点)",
                Note = "5→5, 6→1, 12→2  ← 提案どおりの畳み方",
                Match = (f, c, t) => (Fold1(f + c, 5) == t,
                                      Fold1(Math.Abs(f - c), 5) == t,
                                      Fold1(f * c, 5) == t),
            });
            list.Add(new Candidate
            {
                Name = "法6(0基点)",
                Note = "6→0, 7→1, 12→0",
                Match = (f, c, t) => (Fold0(f + c, 6) == t,
                                      Fold0(Math.Abs(f - c), 6) == t,
                                      Fold0(f * c, 6) == t),
            });
            list.Add(new Candidate
            {
                Name = "法5(和と積のみ)",
                Note = "差は素のまま。畳みは「伸びる側」だけに掛ける",
                Match = (f, c, t) => (Fold0(f + c, 5) == t,
                                      Math.Abs(f - c) == t,
                                      Fold0(f * c, 5) == t),
            });
            list.Add(new Candidate
            {
                Name = "法6(和と積のみ)",
                Note = "現行の法だけ 6 に。差は素のまま",
                Match = (f, c, t) => (Fold0(f + c, 6) == t,
                                      Math.Abs(f - c) == t,
                                      Fold0(f * c, 6) == t),
            });
            list.Add(new Candidate
            {
                Name = "法7(和と積のみ)",
                Note = "同上で 7。値域 0..5 を超えるので畳みが効く回数が減る",
                Match = (f, c, t) => (Fold0(f + c, 7) == t,
                                      Math.Abs(f - c) == t,
                                      Fold0(f * c, 7) == t),
            });
            list.Add(new Candidate
            {
                Name = "法7(全部)",
                Note = "差も畳む。|F-C| は 0..5 なので実質変化なし",
                Match = (f, c, t) => (Fold0(f + c, 7) == t,
                                      Fold0(Math.Abs(f - c), 7) == t,
                                      Fold0(f * c, 7) == t),
            });

            // ---- 対称性を壊す系 ----
            // 和・積・|差| はどれも F と C について対称なので、
            // **「Fから出せる値の数」と「値Fを出せる場の数」が必ず一致する**
            // (= 相手を強く縛る値ほど自分も使えない)。ここを壊さないと連鎖に牙が出ない。
            list.Add(new Candidate
            {
                Name = "差に向き(負は不成立)",
                Note = "|F-C| → F-C。**非対称**。和積は法5のまま",
                Match = (f, c, t) => (Fold0(f + c, 5) == t,
                                      f - c == t,
                                      Fold0(f * c, 5) == t),
            });
            list.Add(new Candidate
            {
                Name = "差に向き(法5で畳む)",
                Note = "(F-C) mod 5。**非対称**かつ必ず値を持つ",
                Match = (f, c, t) => (Fold0(f + c, 5) == t,
                                      Fold0(f - c, 5) == t,
                                      Fold0(f * c, 5) == t),
            });
            // 場のトップの作り方だけを変える系。**成立条件は現行のまま**なので、
            // パス率・幅・演算バランスは一切動かない。連鎖の形だけが変わる。
            foreach (var next in NextFieldCandidates())
            {
                list.Add(new Candidate
                {
                    Name = next.name,
                    Note = next.note,
                    Match = (f, c, t) => (Fold0(f + c, 5) == t,
                                          Math.Abs(f - c) == t,
                                          Fold0(f * c, 5) == t),
                    NextField = next.f,
                });
            }

            // ---- T を上げる系(畳まない) ----
            for (int delta = 1; delta <= 3; delta++)
            {
                int d = delta;
                list.Add(new Candidate
                {
                    Name = $"T+{d}(畳まない)",
                    Note = $"ターゲットを一律 +{d}。T=1,2 → {1 + d},{2 + d}",
                    Match = (f, c, t) => (f + c == t, Math.Abs(f - c) == t, f * c == t),
                    MapTarget = t => t + d,
                });
            }

            return list;
        }

        public static void Run(int baseSeed, int matches, TextWriter output, string cpuName)
        {
            var situations = new List<Situation>();
            for (int i = 0; i < matches; i++) { Collect(baseSeed + i, cpuName, situations); }

            output.WriteLine($"baseSeed={baseSeed} / matches={matches} / cpu={cpuName}");
            output.WriteLine($"記録した局面 {situations.Count} 手番"
                             + $" / 手札 平均 {situations.Average(s => s.HandNumbers.Length):F2} 枚");
            output.WriteLine();
            output.WriteLine("---- 候補写像の比較(今の局面分布に当て直した値) ----");
            output.WriteLine();
            output.WriteLine("  写像              出せる枚数  パス   1枚のみ  決めなくてよい"
                             + "     和     差     積");

            foreach (var candidate in Candidates())
            {
                Evaluate(candidate, situations, output);
            }

            output.WriteLine();
            output.WriteLine("  ※ パス = 出せる札が0枚。決めなくてよい = 0枚 + 1枚。");
            output.WriteLine("  ※ 和/差/積 は「実際に出せた札のうち、その演算が成立していた割合」(重複あり)。");
            output.WriteLine();

            PrintEnumeration(output);
            output.WriteLine();
            PrintChainStudy(output);
            output.WriteLine();
            PrintTargetShiftStudy(situations, output);
        }

        /// <summary>
        /// **深度でルールが変わったことが、手札で実感できるか。**
        ///
        /// 2026-08-27 に方針が変わった: 計算規則は「戦略の層」ではなく
        /// **「ターゲットが変わったことを実感するための道具」**と位置づける。
        /// そうすると評価軸は「連鎖が読めるか」ではなく
        /// **「T が 1↔2 で切り替わったとき、出せる札がどれだけ入れ替わるか」**になる。
        ///
        /// 入れ替わりが小さい = 深度を動かしても手札の見え方が変わらない = ルール変更が伝わっていない。
        /// 入れ替わりが大きすぎる = 深度を動かすたびに手札が死ぬ = 出しやすさを損なう。
        /// **どちらでもない帯を探すための計測。**
        /// </summary>
        private static void PrintTargetShiftStudy(List<Situation> situations, TextWriter output)
        {
            output.WriteLine("---- ターゲットが変わると手札はどれだけ入れ替わるか(深度の実感) ----");
            output.WriteLine("  同じ場のトップ・同じ手札で T=1 と T=2 を突き合わせる。");
            output.WriteLine("  入替率 = 片方でしか出せない枚数 / どちらかで出せる枚数");
            output.WriteLine();

            long widthAt1 = 0, widthAt2 = 0, both = 0, either = 0;
            int completeSwap = 0, noChange = 0, deadAtOne = 0, counted = 0;

            foreach (var situation in situations)
            {
                int at1 = 0, at2 = 0, shared = 0;
                foreach (var number in situation.HandNumbers)
                {
                    bool ok1 = Playable(situation.FieldTop, number, 1);
                    bool ok2 = Playable(situation.FieldTop, number, 2);
                    if (ok1) { at1++; }
                    if (ok2) { at2++; }
                    if (ok1 && ok2) { shared++; }
                }

                widthAt1 += at1;
                widthAt2 += at2;
                int union = at1 + at2 - shared;
                if (union == 0) { continue; }

                counted++;
                both += shared;
                either += union;
                if (shared == 0) { completeSwap++; }
                if (at1 == at2 && shared == at1) { noChange++; }
                // 片方の T でだけ手が無くなる = 深度移動が「詰み」に直結する局面
                if (at1 == 0 || at2 == 0) { deadAtOne++; }
            }

            int turns = Math.Max(situations.Count, 1);
            output.WriteLine($"  出せる枚数  T=1 {(double)widthAt1 / turns:F2} / T=2 {(double)widthAt2 / turns:F2}");
            output.WriteLine($"  入替率      平均 {Pct(either - both, either)}"
                             + "   ← 深度を動かしたときに手札の見え方がどれだけ変わるか");
            output.WriteLine($"  完全に入替  {Pct(completeSwap, counted)}"
                             + "   ← T が変わると今出せる札が1枚も出せなくなる");
            output.WriteLine($"  全く不変    {Pct(noChange, counted)}"
                             + "   ← 深度を動かしても手札の見え方が変わらない");
            output.WriteLine($"  片側で全滅  {Pct(deadAtOne, counted)}"
                             + "   ← どちらかの T で手が無くなる(深度移動が詰みに直結)");
            output.WriteLine();

            output.WriteLine("  [場のトップ別に「出せる値」を並べる]");
            for (int field = 0; field <= 5; field++)
            {
                var atOne = new List<int>();
                var atTwo = new List<int>();
                for (int card = 0; card <= 5; card++)
                {
                    if (Playable(field, card, 1)) { atOne.Add(card); }
                    if (Playable(field, card, 2)) { atTwo.Add(card); }
                }
                bool disjoint = !atOne.Intersect(atTwo).Any();
                output.WriteLine($"    F={field}  T=1: {{{string.Join(",", atOne)}}}"
                                 + $"  T=2: {{{string.Join(",", atTwo)}}}"
                                 + (disjoint ? "   ← 重なりなし" : ""));
            }
        }

        /// <summary>正本は Establishment.cs。和と積だけ法5で畳む。</summary>
        private static bool Playable(int field, int card, int target)
            => Fold0(field + card, 5) == target
               || Math.Abs(field - card) == target
               || Fold0(field * card, 5) == target;

        /// <summary>
        /// **連鎖の形だけを見る。**合法性を変えない候補(場のトップの作り方だけ差し替え)を並べ、
        /// 「無作為に合法手を選び続けたとき、盤面がどこに居座るか」= 定常分布を出す。
        ///
        /// 幅と到達がずれていても、**緩い盤面に吸い込まれる写像は連鎖として機能しない**。
        /// 構造だけ見て決めると踏むので、居座り先まで見る。
        ///
        /// 近似: 合法手を等確率で選ぶ前提。実際の打ち手は偏るので、**傾向を見る道具**。
        /// 出せる札が無い盤面(幅0)はパス = 場のトップが動かない、として自己遷移にしている。
        /// </summary>
        private static void PrintChainStudy(TextWriter output)
        {
            output.WriteLine("---- 連鎖の形(場のトップの作り方だけを差し替え。合法性は現行のまま) ----");
            output.WriteLine("  定常 = 無作為に打ち続けたとき、その場のトップに居る割合");
            output.WriteLine("  期待幅 = 定常分布で重み付けした「出せる値の種類数」。**小さいほど締まったゲーム**");
            output.WriteLine();

            foreach (var candidate in Candidates())
            {
                if (!candidate.Name.StartsWith("場=")) { continue; }

                output.WriteLine($"  == {candidate.Name}  ({candidate.Note})");
                foreach (var rawTarget in new[] { 1, 2 })
                {
                    int target = candidate.MapTarget(rawTarget);
                    var width = new int[6];
                    var transition = new double[6][];

                    for (int field = 0; field <= 5; field++)
                    {
                        transition[field] = new double[6];
                        var destinations = new List<int>();
                        for (int card = 0; card <= 5; card++)
                        {
                            var (s, d, m) = candidate.Match(field, card, target);
                            if (!s && !d && !m) { continue; }
                            width[field]++;
                            int next = candidate.NextField(field, card);
                            if (next >= 0 && next <= 5) { destinations.Add(next); }
                        }

                        if (destinations.Count == 0)
                        {
                            transition[field][field] = 1.0;   // パス = 場は動かない
                            continue;
                        }
                        foreach (var next in destinations)
                        {
                            transition[field][next] += 1.0 / destinations.Count;
                        }
                    }

                    var stationary = Stationary(transition);
                    double expectedWidth = 0;
                    for (int i = 0; i < 6; i++) { expectedWidth += stationary[i] * width[i]; }

                    output.WriteLine($"     T={rawTarget}  幅 [{string.Join(",", width)}]"
                                     + $"  定常 [{string.Join(",", stationary.Select(p => $"{p * 100:F0}%"))}]"
                                     + $"  期待幅 {expectedWidth:F2}");
                }
            }
            output.WriteLine();
            output.WriteLine("  並びは 場のトップ 0,1,2,3,4,5 の順。");
        }

        private static double[] Stationary(double[][] transition)
        {
            var current = new double[6];
            for (int i = 0; i < 6; i++) { current[i] = 1.0 / 6; }

            for (int step = 0; step < 500; step++)
            {
                var next = new double[6];
                for (int from = 0; from < 6; from++)
                {
                    for (int to = 0; to < 6; to++)
                    {
                        next[to] += current[from] * transition[from][to];
                    }
                }
                current = next;
            }
            return current;
        }

        private static void Evaluate(Candidate candidate, List<Situation> situations, TextWriter output)
        {
            long handTotal = 0, legalTotal = 0;
            int pass = 0, single = 0;
            long sum = 0, sub = 0, mul = 0, playable = 0;

            foreach (var situation in situations)
            {
                int target = candidate.MapTarget(situation.Target);
                int legal = 0;
                handTotal += situation.HandNumbers.Length;

                foreach (var number in situation.HandNumbers)
                {
                    var (s, d, m) = candidate.Match(situation.FieldTop, number, target);
                    if (!s && !d && !m) { continue; }
                    legal++;
                    playable++;
                    if (s) { sum++; }
                    if (d) { sub++; }
                    if (m) { mul++; }
                }

                legalTotal += legal;
                if (legal == 0) { pass++; }
                if (legal == 1) { single++; }
            }

            int turns = situations.Count;

            // 場のトップの作り方を変える候補は、**記録した局面分布そのものが変わる**。
            // 合法性は同じでも、この行の数字は現行の分布に当てた値でしかない。黙って並べない。
            bool distributionShifts = candidate.NextField(3, 4) != 4;

            output.WriteLine(
                $"  {candidate.Name,-16}{(double)legalTotal / turns,8:F2}"
                + $"{Pct(pass, turns),7}{Pct(single, turns),8}{Pct(pass + single, turns),12}"
                + $"{Pct(sum, playable),8}{Pct(sub, playable),7}{Pct(mul, playable),7}"
                + $"   {(distributionShifts ? "⚠この行は無効(場の分布が変わる) " : "")}{candidate.Note}");
        }

        /// <summary>
        /// 写像そのものの性質。局面分布に依存しない**素の列挙**。
        /// 「その場のトップから何種類の値が出せるか」= 0 の欄があれば、そこは確実に詰む。
        /// </summary>
        private static void PrintEnumeration(TextWriter output)
        {
            output.WriteLine("---- 素の列挙(局面分布に依存しない) ----");
            output.WriteLine("  幅   = その場のトップから出せる値の種類数。**小さいほど相手を縛る(アンカー)**");
            output.WriteLine("  到達 = その場のトップを作れる (前の場, 出す札) の組数。**小さいほど作りにくい**");
            output.WriteLine("  幅と到達が比例していると『縛る盤面ほど作れない』= 連鎖に牙が出ない。");
            output.WriteLine();

            foreach (var candidate in Candidates())
            {
                output.WriteLine($"  == {candidate.Name}  ({candidate.Note})");
                foreach (var rawTarget in new[] { 1, 2 })
                {
                    int target = candidate.MapTarget(rawTarget);

                    var width = new int[6];
                    var reach = new int[6];
                    for (int field = 0; field <= 5; field++)
                    {
                        for (int card = 0; card <= 5; card++)
                        {
                            var (s, d, m) = candidate.Match(field, card, target);
                            if (!s && !d && !m) { continue; }
                            width[field]++;
                            int next = candidate.NextField(field, card);
                            if (next >= 0 && next <= 5) { reach[next]++; }
                        }
                    }

                    bool proportional = true;
                    for (int i = 0; i < 6; i++)
                    {
                        if (width[i] != reach[i]) { proportional = false; break; }
                    }

                    output.WriteLine($"     T={rawTarget}→{target}  幅 [{string.Join(",", width)}]"
                                     + $"  到達 [{string.Join(",", reach)}]"
                                     + (proportional ? "  ← 一致(対称。牙なし)" : "  ← ずれた(非対称)"));
                }
            }
            output.WriteLine();
            output.WriteLine("  並びは 場のトップ 0,1,2,3,4,5 の順。");
        }

        private static void Collect(int seed, string cpuName, List<Situation> into)
        {
            var facade = new BattleFacadeFactory().Create(
                new BattleStartRequest(SandboxEncounter.Id, "debug_skill001", (ulong)seed));
            var cpu = CpuAgent.Create(cpuName);

            while (true)
            {
                var start = (TurnStartResult)facade.BeginTurn();
                var view = facade.CreateView();
                var hand = view.CurrentActor == BattleActor.Player ? view.PlayerHand : view.EnemyHand;

                into.Add(new Situation(
                    view.FieldTopNumber,
                    view.CurrentTarget,
                    hand.Select(c => c.CardNumber).ToArray()));

                var end = TurnLoop.Play(
                    facade,
                    start.BattleActionRequest,
                    r => cpu.Play(r, facade.CreateView(), facade));
                if (end is BattleFinishedResult) { return; }
            }
        }

        private static string Pct(long part, long whole)
            => whole == 0 ? "-" : $"{100.0 * part / whole:F1}%";
    }
}
