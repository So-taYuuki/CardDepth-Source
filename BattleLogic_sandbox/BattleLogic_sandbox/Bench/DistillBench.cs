using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.CPU;
using BattleLogic_sandbox.Runner;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;

namespace BattleLogic_sandbox.Bench
{
    /// <summary>
    /// 蒸留の小さな実験(2026-11-12)。**重い探索(pimc5)の判断を、1手読みの線形の評価に写せるか**を見る。
    ///
    /// 動機: WebGL はスレッドが無く、pimc5 の1手(平均 0.67 秒・最大 3.0 秒)の間は画面が止まる。
    /// 1手読み(deep / tune:)なら1手は数ミリ秒。重みを「pimc5 が選ぶ手を選ぶように」学習で決め直したら、
    /// どこまで pimc5 に近づくか。網(MLP)へ進む前の、一番安い確かめ。
    ///
    /// 特徴量 = 今の評価関数(<see cref="WeightedEvaluator"/>)の項目そのもの。
    /// **重みを1つだけ 1・他を 0 にして評価した値**をその項目の値とする(評価関数は重みについて線形なので)。
    /// これなら評価の式を写さずに済み、材料は CpuKnowledge だけ = 情報ポリシーもそのまま守られる。
    /// 線形であることは「Deep の重みで足し合わせた値 = Deep で評価した値」で毎回確かめる。
    ///
    /// 候補の打ち方は deep(<c>LookaheadCpuActionSelector.Probe</c>)と同じ: 1手打ち、残りは読まずにターンを閉じる。
    /// </summary>
    internal static class DistillBench
    {
        private const string PlayerSkillId = "debug_skill001";

        /// <summary>学習する重み。WinUrgency は探索だけが使う / DepthBreakThrough(土台)は深度別と重なる / 勝ち負けは別扱い</summary>
        private static readonly string[] Excluded = { "WinUrgency", "DepthBreakThrough", "Win", "Lose" };

        private static string[] FeatureNames() => typeof(CpuWeights)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(int) && p.CanWrite && !Excluded.Contains(p.Name))
            .Select(p => p.Name)
            .ToArray();

        private static CpuWeights Unit(string name)
        {
            var w = new CpuWeights();
            foreach (var p in typeof(CpuWeights).GetProperties())
            {
                if (p.PropertyType == typeof(int) && p.CanWrite) { p.SetValue(w, 0); }
            }
            if (name != null) { typeof(CpuWeights).GetProperty(name)!.SetValue(w, 1); }
            return w;
        }

        // ================= データを集める =================

        public static void Collect(int baseSeed, int seeds, string teacherName, string path, TextWriter output)
        {
            var names = FeatureNames();
            var unit = names.Select(n => new WeightedEvaluator(Unit(n))).ToArray();
            var win = new WeightedEvaluator(WithOnly("Win"));
            var lose = new WeightedEvaluator(WithOnly("Lose"));
            var deep = new WeightedEvaluator(CpuWeights.Deep());
            var deepWeights = names.Select(n => (int)typeof(CpuWeights).GetProperty(n)!.GetValue(CpuWeights.Deep())!).ToArray();
            var expander = new ActionExpander();

            int decisions = 0, written = 0, single = 0, unmatched = 0, finishing = 0, linearMismatch = 0;
            using var file = new StreamWriter(path, false, new UTF8Encoding(false));
            file.WriteLine("seed,decision,cand,teacher,deep," + string.Join(",", names));

            for (int s = 0; s < seeds; s++)
            {
                int seed = baseSeed + s;
                var facade = new BattleFacadeFactory().Create(new BattleStartRequest(SandboxEncounter.Id, PlayerSkillId, (ulong)seed));
                var player = CpuAgent.Create(teacherName);
                var enemy = CpuAgent.Create(teacherName);
                int decisionInSeed = 0;

                for (int guard = 0; guard < 400; guard++)
                {
                    var start = (TurnStartResult)facade.BeginTurn();
                    var view = facade.CreateView();
                    var request = start.BattleActionRequest;
                    bool done = false;
                    while (true)
                    {
                        var me = view.CurrentActor;
                        var answer = (me == BattleActor.Player ? player : enemy).Play(request, view, facade);
                        decisions++;

                        var candidates = expander.Expand(request.BattleActionRequests);
                        if (candidates.Count < 2) { single++; }
                        else
                        {
                            var before = CpuKnowledge.From(view, me);
                            var rows = new List<(int[] F, int Deep, bool Teacher, bool Ends)>();
                            string picked = Describe(answer);
                            bool ok = true;
                            foreach (var candidate in candidates)
                            {
                                var outcome = Probe(facade, before, candidate, me);
                                if (outcome == null) { if (Describe(candidate) == picked) { ok = false; } continue; }
                                var f = unit.Select(e => e.Evaluate(outcome, out _)).ToArray();
                                int deepScore = deep.Evaluate(outcome, out _);
                                bool ends = win.Evaluate(outcome, out _) != 0 || lose.Evaluate(outcome, out _) != 0;
                                if (!ends)
                                {
                                    long sum = 0;
                                    for (int i = 0; i < f.Length; i++) { sum += (long)f[i] * deepWeights[i]; }
                                    if (sum != deepScore) { linearMismatch++; }
                                }
                                rows.Add((f, deepScore, Describe(candidate) == picked, ends));
                            }

                            if (!ok || !rows.Any(r => r.Teacher)) { unmatched++; }
                            else if (rows.Any(r => r.Ends)) { finishing++; }   // 決着が絡む判断は勝ち負けの重みで決まるので外す
                            else
                            {
                                int deepPick = 0;
                                for (int i = 1; i < rows.Count; i++) { if (rows[i].Deep > rows[deepPick].Deep) { deepPick = i; } }
                                for (int i = 0; i < rows.Count; i++)
                                {
                                    file.WriteLine($"{seed},{decisionInSeed},{i},{(rows[i].Teacher ? 1 : 0)},{(i == deepPick ? 1 : 0)},{string.Join(",", rows[i].F)}");
                                }
                                written++;
                            }
                        }
                        decisionInSeed++;

                        var acted = facade.SubmitAction(answer);
                        if (!(acted is ContinueTurnResult cont)) { break; }
                        request = cont.BattleActionRequest;
                        view = facade.CreateView();
                    }
                    if (facade.EndTurn() is BattleFinishedResult) { done = true; }
                    if (done) { break; }
                }
                output.WriteLine($"  seed {seed} 済み(判断 {decisions} / 書いた {written})");
            }

            output.WriteLine($"---- 集めた: 判断 {decisions} / 書いた {written} / 候補1つ {single} / 決着が絡む {finishing} / 先生の手が候補に無い {unmatched} ----");
            output.WriteLine($"  線形の確かめ(Deep の重みで足した値 ≠ Deep で評価した値): {linearMismatch} 件(0 であること)");
        }

        private static CpuWeights WithOnly(string name) => Unit(name);

        /// <summary>deep と同じ打ち方: 1手打ち、残りは読まずにターンを閉じ、閉じた後を評価する。</summary>
        private static ActionOutcome? Probe(BattleFacade facade, CpuKnowledge before, BattleActionResult candidate, BattleActor me)
        {
            try
            {
                var probe = facade.CloneForSearch();
                var acted = probe.SubmitAction(candidate);
                while (acted is ContinueTurnResult cont)
                {
                    var stop = cont.BattleActionRequest.BattleActionRequests.FirstOrDefault(c => c is EndTurnActionChoice);
                    if (stop == null) { break; }
                    acted = probe.SubmitAction(new BattleActionResult(stop.ChoiceId, new List<ChoiceAnswer>()));
                }
                var end = probe.EndTurn();
                var after = CpuKnowledge.From(probe.CreateView(), me);
                bool finished = end is BattleFinishedResult;
                var result = finished ? ((BattleFinishedResult)end).Winner : BattleResultType.Continue;
                return new ActionOutcome(before, after, finished, result);
            }
            catch (InvalidOperationException) { return null; }
        }

        private static string Describe(BattleActionResult answer)
            => answer.ChoiceId + ":" + string.Join(",", answer.ChoiceAnswers.Select(a =>
                a is DiscardAnswer d ? "D" + d.RequestId + "[" + string.Join(" ", d.Cards) + "]" : a.ToString()));

        // ================= 学習する =================

        private sealed class Decision
        {
            public int Seed;
            public List<double[]> X = new List<double[]>();
            public int Teacher;
            public int Deep;
        }

        public static void Train(IEnumerable<string> paths, int testFrom, TextWriter output)
        {
            string[]? names = null;
            var all = new List<Decision>();
            foreach (var path in paths)
            {
                using var reader = new StreamReader(path, Encoding.UTF8);
                var header = reader.ReadLine()!.Split(',');
                var fileNames = header.Skip(5).ToArray();
                if (names == null) { names = fileNames; }
                else if (!names.SequenceEqual(fileNames)) { throw new InvalidOperationException($"特徴量の並びが違う: {path}"); }

                Decision? current = null; string? key = null;
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    var c = line.Split(',');
                    string k = c[0] + "/" + c[1];
                    if (k != key) { current = new Decision { Seed = int.Parse(c[0]) }; all.Add(current); key = k; }
                    int idx = current!.X.Count;
                    current.X.Add(c.Skip(5).Select(v => double.Parse(v, CultureInfo.InvariantCulture)).ToArray());
                    if (c[3] == "1") { current.Teacher = idx; }
                    if (c[4] == "1") { current.Deep = idx; }
                }
            }
            if (names == null || all.Count == 0) { output.WriteLine("データが無い"); return; }

            var train = all.Where(d => d.Seed < testFrom).ToList();
            var test = all.Where(d => d.Seed >= testFrom).ToList();
            int dim = names.Length;
            output.WriteLine($"---- 蒸留(線形)/ 判断 学習 {train.Count}(seed < {testFrom})/ 確かめ {test.Count}(seed ≥ {testFrom})/ 特徴量 {dim} ----");

            // 標準化(判断の中の softmax は平均のずれに左右されないので、割るだけでよい)
            var std = new double[dim];
            var rowsAll = train.SelectMany(d => d.X).ToList();
            for (int j = 0; j < dim; j++)
            {
                double mean = rowsAll.Average(r => r[j]);
                double v = rowsAll.Average(r => (r[j] - mean) * (r[j] - mean));
                std[j] = v > 1e-12 ? Math.Sqrt(v) : 0;   // 動かない項目は学習しない
            }

            // 判断ごとの softmax(候補の中で先生の手を当てる)+ L2。Adam で全体を回す
            var w = new double[dim];
            var m = new double[dim]; var s2 = new double[dim];
            const double lr = 0.05, l2 = 1e-3, b1 = 0.9, b2 = 0.999, eps = 1e-8;
            for (int step = 1; step <= 3000; step++)
            {
                var grad = new double[dim];
                foreach (var d in train)
                {
                    var z = d.X.Select(x => Dot(w, x, std)).ToArray();
                    double max = z.Max();
                    var e = z.Select(v => Math.Exp(v - max)).ToArray();
                    double sum = e.Sum();
                    for (int i = 0; i < d.X.Count; i++)
                    {
                        double p = e[i] / sum - (i == d.Teacher ? 1 : 0);
                        for (int j = 0; j < dim; j++) { if (std[j] > 0) { grad[j] += p * d.X[i][j] / std[j]; } }
                    }
                }
                for (int j = 0; j < dim; j++)
                {
                    double g = grad[j] / train.Count + l2 * w[j];
                    m[j] = b1 * m[j] + (1 - b1) * g;
                    s2[j] = b2 * s2[j] + (1 - b2) * g * g;
                    w[j] -= lr * (m[j] / (1 - Math.Pow(b1, step))) / (Math.Sqrt(s2[j] / (1 - Math.Pow(b2, step))) + eps);
                }
            }

            // 元の尺度に戻し、tune: に渡せる整数にする(最大の絶対値を 1000 に)
            var raw = new double[dim];
            for (int j = 0; j < dim; j++) { raw[j] = std[j] > 0 ? w[j] / std[j] : 0; }
            double scale = 1000.0 / Math.Max(1e-12, raw.Max(Math.Abs));
            var ints = raw.Select(v => (int)Math.Round(v * scale)).ToArray();
            var deepW = names.Select(n => (int)typeof(CpuWeights).GetProperty(n)!.GetValue(CpuWeights.Deep())!).ToArray();

            output.WriteLine();
            output.WriteLine($"  {"項目",-24} {"Deep",8} {"学習",8}");
            for (int j = 0; j < dim; j++) { output.WriteLine($"  {names[j],-24} {deepW[j],8} {ints[j],8}{(std[j] > 0 ? "" : "  (動かない)")}"); }

            output.WriteLine();
            output.WriteLine("  先生(pimc5)と同じ手を選んだ割合");
            Report(output, "学習(整数にした後)", train, test, d => ArgMax(d, x => x.Select((v, j) => v * ints[j]).Sum()));
            Report(output, "学習(実数)", train, test, d => ArgMax(d, x => Dot(w, x, std)));
            Report(output, "deep", train, test, d => d.Deep);
            output.WriteLine($"  {"でたらめ(1/候補数)",-20} 学習 {train.Average(d => 1.0 / d.X.Count) * 100,5:F1}% / 確かめ {test.Average(d => 1.0 / d.X.Count) * 100,5:F1}%");
            output.WriteLine($"  候補の数: 平均 {all.Average(d => d.X.Count):F1} / 中央 {all.Select(d => d.X.Count).OrderBy(x => x).ElementAt(all.Count / 2)}");

            output.WriteLine();
            output.WriteLine("  --arena に渡す名前:");
            output.WriteLine("  tune:" + string.Join(",", names.Select((n, j) => $"{n}={ints[j]}")));
        }

        private static void Report(TextWriter output, string label, List<Decision> train, List<Decision> test, Func<Decision, int> pick)
        {
            double Rate(List<Decision> set) => set.Count == 0 ? 0 : set.Count(d => pick(d) == d.Teacher) * 100.0 / set.Count;
            output.WriteLine($"  {label,-20} 学習 {Rate(train),5:F1}% / 確かめ {Rate(test),5:F1}%");
        }

        /// <summary>同点は先に出た候補(deep と同じ決め方)</summary>
        private static int ArgMax(Decision d, Func<double[], double> score)
        {
            int best = 0; double bestScore = score(d.X[0]);
            for (int i = 1; i < d.X.Count; i++) { double v = score(d.X[i]); if (v > bestScore) { best = i; bestScore = v; } }
            return best;
        }

        private static double Dot(double[] w, double[] x, double[] std)
        {
            double z = 0;
            for (int j = 0; j < w.Length; j++) { if (std[j] > 0) { z += w[j] * x[j] / std[j]; } }
            return z;
        }
    }
}
