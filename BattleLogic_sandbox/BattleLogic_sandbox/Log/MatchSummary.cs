using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleLogic.Core.Battle;
using BattleLogic_sandbox.Runner;

namespace BattleLogic_sandbox.Log
{
    /// <summary>
    /// N戦の集計。明細はファイル、これはコンソールに出す想定。
    /// 「怪しい試合の seed」を必ず出すこと。単発再実行の入口になる。
    /// </summary>
    internal static class MatchSummary
    {
        public static void Print(IReadOnlyList<MatchResult> results, TextWriter output)
        {
            if (results.Count == 0)
            {
                output.WriteLine("試合結果がありません。");
                return;
            }

            output.WriteLine($"===== {results.Count} 戦 =====");

            var failed = results.Where(r => !r.IsCompleted).ToList();
            if (failed.Count > 0)
            {
                output.WriteLine($"[落ちた試合] {failed.Count} 件");
                foreach (var group in failed.GroupBy(r => r.Failure)
                                            .OrderByDescending(g => g.Count()))
                {
                    var seeds = string.Join(", ", group.Take(5).Select(r => r.Seed));
                    output.WriteLine($"  {group.Count()}件 seed={seeds}{(group.Count() > 5 ? " …" : "")}");
                    output.WriteLine($"    {group.Key}");
                }
                output.WriteLine();
            }

            var completed = results.Where(r => r.IsCompleted).ToList();
            if (completed.Count == 0) { return; }

            output.WriteLine("[勝敗]");
            foreach (var group in completed.GroupBy(r => r.Result)
                                           .OrderByDescending(g => g.Count()))
            {
                var rate = 100.0 * group.Count() / completed.Count;
                output.WriteLine($"  {group.Key,-10} {group.Count(),4} ({rate,5:F1}%)");
            }

            var turns = completed.Select(r => r.Turn).OrderBy(t => t).ToList();
            output.WriteLine("[決着ターン]");
            output.WriteLine($"  min {turns.First()} / median {Median(turns)} " +
                             $"/ avg {turns.Average():F1} / max {turns.Last()}");

            var shortest = completed.OrderBy(r => r.Turn).First();
            var longest = completed.OrderByDescending(r => r.Turn).First();
            output.WriteLine($"  最短 seed={shortest.Seed} ({shortest.Turn}) " +
                             $"/ 最長 seed={longest.Seed} ({longest.Turn})");

            output.WriteLine("[イベント集計 / 1戦あたり平均]");
            WriteAverage(output, "カード使用", completed.Select(r => r.Stats.CardPlayed));
            WriteAverage(output, "スキル使用", completed.Select(r => r.Stats.SkillPlayed));
            WriteAverage(output, "効果スキップ", completed.Select(r => r.Stats.SkippedEffect));
            WriteAverage(output, "手札溢れ", completed.Select(r => r.Stats.HandOverflow));
            WriteAverage(output, "自傷ダメージ", completed.Select(r => r.Stats.SelfDamage));
            WriteAverage(output, "final 0 のダメージ", completed.Select(r => r.Stats.ZeroFinalHpChange));
            WriteAverage(output, "到達最大深度", completed.Select(r => r.Stats.MaxDepthReached));
            WriteAverage(output, "深度税の徴収回数", completed.Select(r => r.Stats.TollCollected));

            // 深度ルールを足すときの土台。最大到達深度だけでは
            // 「触れたが1ターンで戻った」と「ずっと居た」が区別できない。
            // 最大深度はエンカウントで決まる(同じ集計の中では全試合同じ)。以前は 4 の決め打ち。
            int maxDepth = completed.Max(r => r.Stats.MaxDepth);
            var turnsAtDepth = new long[maxDepth + 1];
            var passesAtDepth = new long[maxDepth + 1];
            var damageAtDepth = new long[maxDepth + 1];
            var healAtDepth = new long[maxDepth + 1];
            var tollAtDepth = new long[maxDepth + 1];
            var cardsAtDepth = new long[maxDepth + 1];
            var sumAtDepth = new long[maxDepth + 1];
            var subAtDepth = new long[maxDepth + 1];
            var mulAtDepth = new long[maxDepth + 1];
            foreach (var result in completed)
            {
                for (int depth = 1; depth <= maxDepth; depth++)
                {
                    turnsAtDepth[depth] += result.Stats.TurnsAtDepth[depth];
                    passesAtDepth[depth] += result.Stats.PassesAtDepth[depth];
                    damageAtDepth[depth] += result.Stats.DamageAtDepth[depth];
                    healAtDepth[depth] += result.Stats.HealAtDepth[depth];
                    tollAtDepth[depth] += result.Stats.TollAtDepth[depth];
                    cardsAtDepth[depth] += result.Stats.CardsAtDepth[depth];
                    sumAtDepth[depth] += result.Stats.SumAtDepth[depth];
                    subAtDepth[depth] += result.Stats.SubAtDepth[depth];
                    mulAtDepth[depth] += result.Stats.MulAtDepth[depth];
                }
            }
            long totalTurns = turnsAtDepth.Sum();
            if (totalTurns > 0)
            {
                output.WriteLine("[深度別 / 1戦あたり平均(深度はターン開始時で数える)]");
                // 与ダメに税は含めない。深度3の与ダメ/1ターンは A と E を切り分けるための
                // 指標なので、深度ルールが徴収した分を混ぜると測定器側が水増しする。
                // パス率は「カードもスキルも出さずに終わったターン / その深度で始まったターン」。
                // ターゲット規則(A)を測る指標はここ。与ダメ/ターンではない。
                output.WriteLine("  深度   ターン    (割合)    与ダメ    回復      税   パス率");
                for (int depth = 1; depth <= maxDepth; depth++)
                {
                    double passRate = turnsAtDepth[depth] == 0
                        ? 0.0
                        : (double)passesAtDepth[depth] / turnsAtDepth[depth];
                    output.WriteLine(
                        $"    {depth}  {(double)turnsAtDepth[depth] / completed.Count,7:F2}"
                        + $"  ({(double)turnsAtDepth[depth] / totalTurns,6:P1})"
                        + $"  {(double)damageAtDepth[depth] / completed.Count,7:F2}"
                        + $" {(double)healAtDepth[depth] / completed.Count,7:F2}"
                        + $" {(double)tollAtDepth[depth] / completed.Count,7:F2}"
                        + $"  {passRate,6:P1}");
                }

                long tollTotal = tollAtDepth.Sum();
                long tollCount = completed.Sum(r => (long)r.Stats.TollCollected);
                if (tollCount > 0)
                {
                    output.WriteLine(
                        $"  税 計 {tollTotal} / 徴収 {tollCount} 回"
                        + $" = 1回あたり {(double)tollTotal / tollCount:F2}");
                }
                output.WriteLine(
                    $"  パス 計 {passesAtDepth.Sum()} / 全ターン {totalTurns}"
                    + $" = {(double)passesAtDepth.Sum() / totalTurns:P1}");
            }

            if (cardsAtDepth.Sum() > 0)
            {
                // 目標値(A)が手札の何を生かすかを見る指標。1枚で複数の演算が同時に
                // 成立するので、和 + 差 + 積 は 100% を超える。分母は「その深度で出した札」。
                output.WriteLine("[深度別の成立演算 / 出した札に対する割合]");
                output.WriteLine("  深度   出した札       和       差       積");
                for (int depth = 1; depth <= maxDepth; depth++)
                {
                    long cards = cardsAtDepth[depth];
                    if (cards == 0) { continue; }
                    output.WriteLine(
                        $"    {depth}  {cards,9}"
                        + $"  {(double)sumAtDepth[depth] / cards,7:P1}"
                        + $" {(double)subAtDepth[depth] / cards,7:P1}"
                        + $" {(double)mulAtDepth[depth] / cards,7:P1}");
                }
            }

            var suspects = new Dictionary<string, int>();
            foreach (var pair in completed.SelectMany(r => r.Stats.SuspectCards))
            {
                suspects.TryGetValue(pair.Key, out var count);
                suspects[pair.Key] = count + pair.Value;
            }
            if (suspects.Count > 0)
            {
                output.WriteLine("[怪しいイベントを出したカード]");
                foreach (var pair in suspects.OrderByDescending(p => p.Value).Take(15))
                {
                    output.WriteLine($"  {pair.Value,5}  {pair.Key}");
                }
            }
        }

        private static void WriteAverage(
            TextWriter output, string label, IEnumerable<int> values)
        {
            var list = values.ToList();
            output.WriteLine($"  {label,-18} 計 {list.Sum(),6} / 平均 {list.Average(),7:F2}");
        }

        private static double Median(IReadOnlyList<int> sorted)
        {
            int mid = sorted.Count / 2;
            return sorted.Count % 2 == 1
                ? sorted[mid]
                : (sorted[mid - 1] + sorted[mid]) / 2.0;
        }
    }
}
