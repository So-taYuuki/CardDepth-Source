using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using BattleLogic_sandbox.Runner;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.CPU;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;

namespace BattleLogic_sandbox.Bench
{
    /// <summary>
    /// **1ターンの中で打てる手順が全部で何通りあるか**を数える。
    ///
    /// 動機(2026-10-16): CPU はターン内(カード最大3枚 + スキル)を貪欲に埋めている
    /// (<c>SearchCpuActionSelector.PlayOutTurn</c>)。ターン内の組み合わせを全部読む価値が
    /// あるかを決める前に、**全部読むと何通りになるか**を今のルールで測る。
    /// 1回の判断あたりの分岐(<see cref="AiFeasibilityBench"/>)は旧ルールの値しか無い。
    ///
    /// 数え方: ターン開始の局面を複製し、<see cref="ActionExpander"/> で展開した候補を
    /// 1つずつ打って、ターンが続く限り潜る。ターンが閉じた(= 続きの要求が来ない)所を1通りと数える。
    /// 同じカードを違う順で出す手順は別々に数える(探索がそのまま辿る数なので)。
    ///
    /// ⚠ 検査ツール。局面を丸ごと複製して打つので、情報ポリシーとは無関係。
    ///    1ターン目の自分の手札だけで決まる数なので、相手の手札には依存しない
    ///    (ドローで引くカードは局面の山の並びのまま = 本番の並び)。
    /// </summary>
    internal static class TurnTreeBench
    {
        /// <summary>1ターンでこれを超えたら数えるのをやめる(打ち切りとして別に数える)。</summary>
        private const long LeafCap = 200_000;

        public static void Run(int baseSeed, int matches, string cpuName, TextWriter output)
        {
            output.WriteLine($"baseSeed={baseSeed} / matches={matches} / 打ち手={cpuName}");
            output.WriteLine($"1ターンの手順が {LeafCap:N0} を超えたら打ち切り");
            output.WriteLine();

            var expander = new ActionExpander();
            var leaves = new List<long>();
            var firstWidth = new List<int>();
            var millis = new List<double>();
            int truncated = 0;

            for (int i = 0; i < matches; i++)
            {
                var facade = new BattleFacadeFactory().Create(
                    new BattleStartRequest(SandboxEncounter.Id, "debug_skill001", (ulong)(baseSeed + i)));
                var cpu = CpuAgent.Create(cpuName);

                while (true)
                {
                    var start = (TurnStartResult)facade.BeginTurn();
                    var request = start.BattleActionRequest;

                    firstWidth.Add(expander.Expand(request.BattleActionRequests).Count);

                    var sw = Stopwatch.StartNew();
                    long count = 0;
                    bool cut = !Count(facade.CloneForSearch(), request, expander, ref count);
                    sw.Stop();

                    if (cut) { truncated++; }
                    else
                    {
                        leaves.Add(count);
                        millis.Add(sw.Elapsed.TotalMilliseconds);
                    }

                    var end = TurnLoop.Play(
                        facade, request, r => cpu.Play(r, facade.CreateView(), facade));
                    if (end is BattleFinishedResult) { break; }
                }
            }

            int turns = leaves.Count + truncated;
            output.WriteLine($"---- 1ターンの手順の数(ターン開始時に全部辿る) / {turns} ターン ----");
            output.WriteLine($"  手順の数    : {Describe(leaves.Select(x => (double)x).ToList())}");
            output.WriteLine($"  1つ目の分岐 : {Describe(firstWidth.Select(x => (double)x).ToList())}");
            output.WriteLine($"  辿った時間  : {Describe(millis, "ms")}");
            output.WriteLine($"  打ち切り    : {truncated} ターン ({Percent(truncated, turns)})");
            output.WriteLine();
            output.WriteLine("  手順の数の分布:");
            foreach (var bound in new long[] { 1, 8, 64, 512, 4_096, 32_768, LeafCap })
            {
                int within = leaves.Count(x => x <= bound);
                output.WriteLine($"    ≤ {bound,7:N0} : {within,6} ({Percent(within, turns)})");
            }
        }

        /// <summary>
        /// ターンが閉じるまで全部の候補を辿り、閉じた所を数える。
        /// 打ち切りに当たったら false。
        /// </summary>
        private static bool Count(
            BattleFacade probe, BattleActionRequest request, ActionExpander expander, ref long count)
        {
            var expanded = expander.Expand(request.BattleActionRequests);
            if (expanded.Count == 0)
            {
                count++;
                return count <= LeafCap;
            }

            foreach (var candidate in expanded)
            {
                var child = probe.CloneForSearch();
                BattleFlowResult acted;
                try { acted = child.SubmitAction(candidate); }
                catch (InvalidOperationException) { continue; }

                if (acted is ContinueTurnResult cont)
                {
                    if (!Count(child, cont.BattleActionRequest, expander, ref count)) { return false; }
                }
                else
                {
                    count++;
                    if (count > LeafCap) { return false; }
                }
            }

            return true;
        }

        private static string Describe(List<double> values, string unit = "")
        {
            if (values.Count == 0) { return "(なし)"; }
            values.Sort();
            string F(double v) => unit == "" ? $"{v:N0}" : $"{v:N2}{unit}";
            return $"median {F(At(values, 0.5))} / p90 {F(At(values, 0.9))} / "
                + $"p99 {F(At(values, 0.99))} / max {F(values[^1])} / 平均 {F(values.Average())}";
        }

        private static double At(List<double> sorted, double q)
            => sorted[Math.Min(sorted.Count - 1, (int)Math.Floor(q * sorted.Count))];

        private static string Percent(int part, int whole)
            => whole == 0 ? "-" : $"{100.0 * part / whole:F1}%";
    }
}
