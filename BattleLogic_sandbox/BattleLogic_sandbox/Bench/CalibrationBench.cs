using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.CPU;
using BattleLogic_sandbox.Runner;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;

namespace BattleLogic_sandbox.Bench
{
    /// <summary>
    /// **評価値と勝率の対応表**(2026-11-12)。「今のゲームは深く読んでも得しない性質なのか」を切り分ける物差しの1つ。
    ///
    /// 自己対戦(既定 pimc3 同士)の各ターンの終わり(ターンを閉じた局面)で、そのターンを打った側(手番側)の視点の
    /// 評価値を記録し、最終の勝敗と突き合わせる。評価はすべて <see cref="CpuKnowledge"/> から作る(= 手番側が画面で見られるものだけ)。
    ///
    /// 記録する値:
    ///   E   … Deep の評価関数を「対戦開始時の局面 → この局面」の差で当てた値。探索の葉の点と同じ式で、根を対戦開始に置いたもの
    ///   HP  … 手番側 HP − 相手 HP(公開情報の素朴な基準線)
    ///   R(k)… 手番側のターン開始時を根にして、k ターン後(実際の対戦の進み)の局面を Deep の評価関数で点にした値。
    ///         k=1 が turns=1 の葉、k=2 が turns=2 の葉 … と同じ位置。**深い葉ほど点が勝敗と合わなくなるか**を見る
    ///
    /// 当たり具合は seed の偶数で当てはめ(ロジスティック回帰)、奇数で測る。引き分けは除く。
    /// 出力: ①ターン別 ②評価値の帯ごとの勝率 ③決着まで何ターン前か別 ④葉の深さ別。
    /// </summary>
    internal static class CalibrationBench
    {
        private const string PlayerSkillId = "debug_skill001";
        private const int MaxLeafTurns = 5;

        private sealed class Position
        {
            public int Seed;
            public int Turn;
            public int Remaining;     // 決着したターン − このターン(1 以上)
            public bool MoverWon;
            public double E;
            public double Hp;
            public double[] Rel;      // R(k)。k ターン後が無ければ null
            public double[] RelHp;    // その葉の HP 差
            public double[] RelDhp;   // その葉の HP 差 − 根の HP 差(R と同じく「根との差」の基準線)
        }

        public static void Run(int baseSeed, int seeds, string playerCpu, string enemyCpu, int jobs, TextWriter output)
        {
            output.WriteLine($"---- 評価値と勝率の対応表 / {playerCpu} vs {enemyCpu} / 遭遇 {SandboxEncounter.Id} / seed {baseSeed}〜{baseSeed + seeds - 1} ----");
            var started = DateTime.UtcNow;

            var games = new List<Position>[seeds];
            var winners = new BattleResultType[seeds];
            var lengths = new int[seeds];

            Parallel.For(0, seeds, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, jobs) }, s =>
            {
                games[s] = PlayOne(baseSeed + s, playerCpu, enemyCpu, out winners[s], out lengths[s]);
            });

            int draws = winners.Count(w => w != BattleResultType.PlayerWin && w != BattleResultType.EnemyWin);
            int playerWins = winners.Count(w => w == BattleResultType.PlayerWin);
            output.WriteLine($"  対戦 {seeds} / Player 勝ち {playerWins} / Enemy 勝ち {seeds - playerWins - draws} / 引き分け {draws}(除外)"
                + $" / 決着ターン 平均 {lengths.Average():F1} 中央 {Median(lengths)}"
                + $" / 所要 {(DateTime.UtcNow - started).TotalSeconds:F0} 秒");

            var all = games.Where(g => g != null).SelectMany(g => g).ToList();
            output.WriteLine($"  局面 {all.Count}(ターンの終わり・決着していないもの)。当てはめは偶数 seed、測るのは奇数 seed");

            PrintByTurn(all, output);
            PrintBands(all, output);
            PrintByRemaining(all, output);
            PrintLeafDepth(all, output);
        }

        // ───── 1戦 ─────

        private static List<Position> PlayOne(int seed, string playerCpu, string enemyCpu,
            out BattleResultType winner, out int lastTurn)
        {
            var facade = new BattleFacadeFactory().Create(new BattleStartRequest(SandboxEncounter.Id, PlayerSkillId, (ulong)seed));
            var agents = new[] { CpuAgent.Create(playerCpu), CpuAgent.Create(enemyCpu) };
            var evaluator = new WeightedEvaluator(CpuWeights.Deep());

            var opening = new[]
            {
                CpuKnowledge.From(facade.State, BattleActor.Player),
                CpuKnowledge.From(facade.State, BattleActor.Enemy),
            };

            var movers = new List<BattleActor>();
            var begins = new List<CpuKnowledge>();          // 手番側のターン開始時
            var ends = new List<CpuKnowledge[]>();           // ターンの終わり [Player, Enemy]。決着したターンは null
            winner = BattleResultType.Draw;
            lastTurn = 0;

            for (int guard = 0; guard < 400; guard++)
            {
                var start = (TurnStartResult)facade.BeginTurn();
                var view = facade.CreateView();
                var request = start.BattleActionRequest;
                var mover = request.Actor;
                movers.Add(mover);
                begins.Add(CpuKnowledge.From(facade.State, mover));
                lastTurn = movers.Count;

                BattleFinishedResult finished = null;
                while (true)
                {
                    var agent = agents[view.CurrentActor == BattleActor.Player ? 0 : 1];
                    var acted = facade.SubmitAction(agent.Play(request, view, facade));
                    if (acted is BattleFinishedResult f) { finished = f; break; }
                    if (!(acted is ContinueTurnResult cont)) { break; }
                    request = cont.BattleActionRequest;
                    view = facade.CreateView();
                }
                if (finished == null && facade.EndTurn() is BattleFinishedResult f2) { finished = f2; }
                if (finished != null)
                {
                    winner = finished.Winner;
                    ends.Add(null);
                    break;
                }
                ends.Add(new[]
                {
                    CpuKnowledge.From(facade.State, BattleActor.Player),
                    CpuKnowledge.From(facade.State, BattleActor.Enemy),
                });
            }

            if (winner != BattleResultType.PlayerWin && winner != BattleResultType.EnemyWin) { return null; }

            var positions = new List<Position>();
            for (int t = 0; t < ends.Count; t++)
            {
                if (ends[t] == null) { continue; }
                var mover = movers[t];
                int side = mover == BattleActor.Player ? 0 : 1;
                var here = ends[t][side];

                var rel = new double[MaxLeafTurns];
                var relHp = new double[MaxLeafTurns];
                var relDhp = new double[MaxLeafTurns];
                double rootLead = begins[t].SelfHp - begins[t].OpponentHp;
                bool complete = true;
                for (int k = 1; k <= MaxLeafTurns; k++)
                {
                    int leafAt = t + k - 1;
                    if (leafAt >= ends.Count || ends[leafAt] == null) { complete = false; break; }
                    var leaf = ends[leafAt][side];
                    rel[k - 1] = Eval(evaluator, begins[t], leaf);
                    relHp[k - 1] = leaf.SelfHp - leaf.OpponentHp;
                    relDhp[k - 1] = relHp[k - 1] - rootLead;
                }

                positions.Add(new Position
                {
                    Seed = seed,
                    Turn = t + 1,
                    Remaining = lastTurn - (t + 1),
                    MoverWon = (mover == BattleActor.Player) == (winner == BattleResultType.PlayerWin),
                    E = Eval(evaluator, opening[side], here),
                    Hp = here.SelfHp - here.OpponentHp,
                    Rel = complete ? rel : null,
                    RelHp = complete ? relHp : null,
                    RelDhp = complete ? relDhp : null,
                });
            }
            return positions;
        }

        private static double Eval(WeightedEvaluator evaluator, CpuKnowledge before, CpuKnowledge after)
            => evaluator.Evaluate(new ActionOutcome(before, after, false, BattleResultType.Continue), out _);

        // ───── 表 ─────

        private static void PrintByTurn(List<Position> all, TextWriter output)
        {
            output.WriteLine();
            output.WriteLine("  ① ターン別(手番側が勝つか。AUC は 0.5 = 当てずっぽう / 1 = 完全。Brier は小さいほど良い。正答 = p>0.5 の当たり)");
            output.WriteLine("    ターン       局面  手番勝率   AUC(E)  AUC(HP)   Brier(定数)  Brier(E)  Brier(HP)  対数損失(E)  正答(E)  正答(HP)");
            foreach (var (label, rows) in Buckets(all, p => p.Turn, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 20 }))
            {
                PrintRow(label, rows, p => p.E, p => p.Hp, output);
            }
        }

        private static void PrintByRemaining(List<Position> all, TextWriter output)
        {
            output.WriteLine();
            output.WriteLine("  ③ 決着まで何ターン前か別(1 = 決着したターンの直前のターンの終わり)。AUC だけ出す:");
            output.WriteLine("    決着はほぼ勝つ側の手番で起きるので、「残り」で分けると手番側の勝ち負けが残りの偶奇でほぼ決まる(Brier・正答は意味を持たない)");
            output.WriteLine("    残り         局面  手番勝率   AUC(E)  AUC(HP)");
            foreach (var (label, rows) in Buckets(all, p => p.Remaining, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 }))
            {
                output.WriteLine($"    {label,-8} {rows.Count,7}  {100.0 * rows.Count(p => p.MoverWon) / rows.Count,6:F1}%"
                    + $"   {Auc(rows, p => p.E),6:F3}   {Auc(rows, p => p.Hp),6:F3}");
            }
        }

        private static void PrintLeafDepth(List<Position> all, TextWriter output)
        {
            var roots = all.Where(p => p.Rel != null).ToList();
            output.WriteLine();
            output.WriteLine($"  ④ 葉の深さ別(根 = 手番側のターン開始。k ターン後の実際の局面を、探索の葉と同じ「根との差」で点にする)");
            output.WriteLine($"    根は {MaxLeafTurns} ターン先まで決着しなかったものだけ({roots.Count} 局面)= どの k も同じ根の集合");
            output.WriteLine("    R と比べる基準線は ΔHP(葉の HP 差 − 根の HP 差 = 同じく根との差)。HP は葉の HP 差そのもの(根の形勢を含む)");
            output.WriteLine("    k            局面  手番勝率   AUC(R)  AUC(ΔHP)  AUC(HP)");
            for (int k = 1; k <= MaxLeafTurns; k++)
            {
                int i = k - 1;
                output.WriteLine($"    k={k,-6} {roots.Count,7}  {100.0 * roots.Count(p => p.MoverWon) / roots.Count,6:F1}%"
                    + $"   {Auc(roots, p => p.Rel[i]),6:F3}    {Auc(roots, p => p.RelDhp[i]),6:F3}   {Auc(roots, p => p.RelHp[i]),6:F3}");
            }
        }

        private static void PrintBands(List<Position> all, TextWriter output)
        {
            output.WriteLine();
            output.WriteLine("  ② 評価値 E の帯ごとの手番側の勝率(帯は全局面の十分位。序盤 = ターン1〜4 / 中盤 = 5〜9 / 終盤 = 10〜)");
            var sorted = all.Select(p => p.E).OrderBy(x => x).ToArray();
            var edges = Enumerable.Range(1, 9).Select(q => sorted[sorted.Length * q / 10]).ToArray();
            output.WriteLine("    帯            E の範囲          全体            序盤            中盤            終盤");
            for (int b = 0; b < 10; b++)
            {
                double lo = b == 0 ? double.NegativeInfinity : edges[b - 1];
                double hi = b == 9 ? double.PositiveInfinity : edges[b];
                var band = all.Where(p => p.E >= lo && p.E < hi).ToList();
                string range = $"{(b == 0 ? "" : lo.ToString("F0")),6} 〜 {(b == 9 ? "" : hi.ToString("F0")),-6}";
                output.WriteLine($"    {b + 1,2}  {range,22}  {Rate(band),14}  {Rate(band.Where(p => p.Turn <= 4)),14}"
                    + $"  {Rate(band.Where(p => p.Turn >= 5 && p.Turn <= 9)),14}  {Rate(band.Where(p => p.Turn >= 10)),14}");
            }
        }

        private static string Rate(IEnumerable<Position> rows)
        {
            var list = rows.ToList();
            if (list.Count == 0) { return "-"; }
            return $"{100.0 * list.Count(p => p.MoverWon) / list.Count,5:F1}% ({list.Count})";
        }

        private static IEnumerable<(string Label, List<Position> Rows)> Buckets(
            List<Position> all, Func<Position, int> key, int[] starts)
        {
            for (int i = 0; i < starts.Length; i++)
            {
                int lo = starts[i];
                int hi = i + 1 < starts.Length ? starts[i + 1] - 1 : int.MaxValue;
                var rows = all.Where(p => key(p) >= lo && key(p) <= hi).ToList();
                if (rows.Count == 0) { continue; }
                string label = lo == hi ? $"{lo}" : hi == int.MaxValue ? $"{lo}〜" : $"{lo}〜{hi}";
                yield return (label, rows);
            }
        }

        private static void PrintRow(string label, List<Position> rows,
            Func<Position, double> x, Func<Position, double> hp, TextWriter output)
        {
            var train = rows.Where(p => p.Seed % 2 == 0).ToList();
            var test = rows.Where(p => p.Seed % 2 != 0).ToList();
            if (train.Count < 20 || test.Count < 20)
            {
                output.WriteLine($"    {label,-8} {rows.Count,7}  (少ないので省く)");
                return;
            }

            double baseRate = train.Average(p => p.MoverWon ? 1.0 : 0.0);
            var fitE = FitLogistic(train.Select(x).ToArray(), train.Select(p => p.MoverWon).ToArray());
            var fitH = FitLogistic(train.Select(hp).ToArray(), train.Select(p => p.MoverWon).ToArray());

            double brierC = 0, brierE = 0, brierH = 0, lossE = 0;
            int hitE = 0, hitH = 0;
            foreach (var p in test)
            {
                double y = p.MoverWon ? 1 : 0;
                double pe = fitE(x(p));
                double ph = fitH(hp(p));
                brierC += (baseRate - y) * (baseRate - y);
                brierE += (pe - y) * (pe - y);
                brierH += (ph - y) * (ph - y);
                double pc = Math.Min(1 - 1e-6, Math.Max(1e-6, pe));
                lossE -= y * Math.Log(pc) + (1 - y) * Math.Log(1 - pc);
                if ((pe > 0.5) == p.MoverWon) { hitE++; }
                if ((ph > 0.5) == p.MoverWon) { hitH++; }
            }
            int n = test.Count;
            output.WriteLine($"    {label,-8} {rows.Count,7}  {100.0 * rows.Count(p => p.MoverWon) / rows.Count,6:F1}%"
                + $"   {Auc(rows, x),6:F3}   {Auc(rows, hp),6:F3}"
                + $"      {brierC / n,6:F3}     {brierE / n,6:F3}    {brierH / n,6:F3}"
                + $"       {lossE / n,6:F3}   {100.0 * hitE / n,5:F1}%   {100.0 * hitH / n,5:F1}%");
        }

        // ───── 統計 ─────

        /// <summary>Mann-Whitney の AUC(同値は半分)。</summary>
        private static double Auc(List<Position> rows, Func<Position, double> x)
        {
            var ordered = rows.Select(p => (X: x(p), Y: p.MoverWon)).OrderBy(r => r.X).ToList();
            long pos = ordered.Count(r => r.Y);
            long neg = ordered.Count - pos;
            if (pos == 0 || neg == 0) { return double.NaN; }

            double rankSum = 0;
            int i = 0;
            while (i < ordered.Count)
            {
                int j = i;
                while (j + 1 < ordered.Count && ordered[j + 1].X == ordered[i].X) { j++; }
                double rank = (i + j) / 2.0 + 1;
                for (int k = i; k <= j; k++) { if (ordered[k].Y) { rankSum += rank; } }
                i = j + 1;
            }
            return (rankSum - pos * (pos + 1) / 2.0) / ((double)pos * neg);
        }

        /// <summary>p = σ(a + b·x) をニュートン法で当てはめる(x は内部で標準化)。</summary>
        private static Func<double, double> FitLogistic(double[] x, bool[] y)
        {
            double mean = x.Average();
            double sd = Math.Sqrt(x.Select(v => (v - mean) * (v - mean)).Average());
            if (sd < 1e-9) { sd = 1; }
            var z = x.Select(v => (v - mean) / sd).ToArray();

            double a = 0, b = 0;
            for (int iter = 0; iter < 50; iter++)
            {
                double ga = 0, gb = 0, haa = 1e-6, hab = 0, hbb = 1e-6;
                for (int i = 0; i < z.Length; i++)
                {
                    double p = Sigmoid(a + b * z[i]);
                    double r = (y[i] ? 1 : 0) - p;
                    double w = p * (1 - p);
                    ga += r; gb += r * z[i];
                    haa += w; hab += w * z[i]; hbb += w * z[i] * z[i];
                }
                double det = haa * hbb - hab * hab;
                if (Math.Abs(det) < 1e-12) { break; }
                double da = (hbb * ga - hab * gb) / det;
                double db = (haa * gb - hab * ga) / det;
                a += da; b += db;
                if (Math.Abs(da) + Math.Abs(db) < 1e-9) { break; }
            }
            return v => Sigmoid(a + b * (v - mean) / sd);
        }

        private static double Sigmoid(double v) => 1.0 / (1.0 + Math.Exp(-v));

        private static double Median(int[] values)
        {
            var s = values.OrderBy(v => v).ToArray();
            return s.Length == 0 ? 0 : s[s.Length / 2];
        }
    }
}
