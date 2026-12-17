using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.CPU;
using BattleLogic_sandbox.Log;
using BattleLogic_sandbox.Runner;

namespace BattleLogic_sandbox.Bench
{
    /// <summary>
    /// **「深く潜った側は、そのあと得をしているのか」を測る。**
    ///
    /// 動機: 深度は両者共有なので、潜って開いたリターン(火力2倍・ドロー・目標変更)は
    /// **相手にも同じだけ配られる**。一方でコスト(深度税・目標が狭まる)は場に等しく掛かる。
    /// 「潜った側だけが得をする通貨」を足すべきかを議論する前に、
    /// **今すでに潜った側が得をしているのか**を数字にする。まだ誰も測っていない。
    ///
    /// 測り方は<b>HP差の動き</b>。「与ダメ」ではなく差にするのは、
    /// 深度税・自傷・回復まで含めて<b>潜行の正味の損得</b>を1つの数にしたいため。
    /// <c>HpChangedEvent.AfterHp - BeforeHp</c> を使うので、
    /// 溢れた回復や HP0 への上書きも実際に入った分だけが乗る。
    ///
    /// ★ **比較対象(非潜行ターン)を必ず並べて読むこと。**
    /// 手番側は自分のターンにダメージを出すので、潜行ターンの HP差は放っておいても正になる。
    /// 「潜ったから得をした」と言えるのは<b>非潜行ターンより高いとき</b>だけ。
    ///
    /// ⚠ 先後は入れ替えない(<c>--stats</c> と同じ立場)。分布を見るモードで、勝率の正本は
    /// <c>--arena</c>。ここで出す勝率は<b>「先に潜った側」の偏りを見るための補助</b>で、
    /// 先手の有利がそのまま乗る。だから Player / Enemy の潜行回数を必ず併記している。
    /// </summary>
    internal static class DiveOutcomeBench
    {
        /// <summary>
        /// 窓の長さ(ターン数)。2 = 潜ったターン + 相手の返し = 1往復。
        /// 伸ばして並べるのは、**リターンが遅れて来るのか**を見るため。
        /// 潜行は目先で損をして後で取り返す形が想定なので、1往復だけでは判定できない。
        /// </summary>
        private static readonly int[] Windows = { 2, 4, 6, 8 };

        public static void Run(
            int baseSeed,
            int matches,
            string playerCpu,
            string enemyCpu,
            TextWriter output)
        {
            var runner = new AiMatchRunner(
                CpuCatalog.Create(playerCpu), CpuCatalog.Create(enemyCpu));

            var traces = new List<MatchTrace>();
            for (int i = 0; i < matches; i++)
            {
                var trace = new MatchTrace();
                runner.Observe(trace.Consume);
                var result = runner.RunOne(baseSeed + i);
                trace.Seed = result.Seed;
                trace.Result = result.Result;
                trace.Completed = result.IsCompleted;
                trace.MaxDepth = result.Stats.MaxDepth;
                traces.Add(trace);
            }
            runner.Observe(null);

            var completed = traces.Where(t => t.Completed).ToList();

            output.WriteLine(
                $"===== --dive {playerCpu} vs {enemyCpu} / " +
                $"seed {baseSeed}..{baseSeed + matches - 1} / {completed.Count}戦 =====");
            output.WriteLine();

            PrintBaseline(completed, output);
            output.WriteLine();
            PrintDiveCounts(completed, output);
            output.WriteLine();
            PrintMarkContest(completed, output);
            output.WriteLine();
            PrintSwing(completed, output);
            output.WriteLine();
            PrintSwingSpread(completed, output);
            output.WriteLine();
            PrintFirstDiverWinRate(completed, output);
            output.WriteLine();
            PrintDiveMajorityWinRate(completed, output);
        }

        // ---------------------------------------------------------------- 集計

        /// <summary>
        /// **下の勝率を読むための物差し。**先後を入れ替えないモードなので、
        /// 「先に潜った側の勝率」には先手の有利がそのまま乗る。ここに素の Player 勝率を
        /// 出しておかないと、+5pt が潜行のぶんなのか手番のぶんなのか分からない。
        /// </summary>
        private static void PrintBaseline(IReadOnlyList<MatchTrace> traces, TextWriter output)
        {
            int player = traces.Count(t => t.Result == BattleResultType.PlayerWin);
            int enemy = traces.Count(t => t.Result == BattleResultType.EnemyWin);
            int other = traces.Count - player - enemy;
            output.WriteLine("[この帯の素の勝敗] 先後は入れ替えていない。下の勝率はここと比べる");
            output.WriteLine(
                $"  Player {player} ({100.0 * player / traces.Count:F1}%) / " +
                $"Enemy {enemy} ({100.0 * enemy / traces.Count:F1}%) / " +
                $"決着以外 {other}");
        }

        private static void PrintDiveCounts(IReadOnlyList<MatchTrace> traces, TextWriter output)
        {
            var dives = traces.SelectMany(t => t.Dives).ToList();
            int player = dives.Count(d => d.Diver == BattleActor.Player);
            int enemy = dives.Count(d => d.Diver == BattleActor.Enemy);
            double turns = traces.Sum(t => t.Turns.Count);

            output.WriteLine("[潜行回数] 深度が上がったイベントの数");
            output.WriteLine(
                $"  計 {dives.Count}  (Player {player} / Enemy {enemy})  " +
                $"= {dives.Count / (double)traces.Count:F2} 回/戦  " +
                $"= 全ターンの {100.0 * dives.Count / turns:F1}%");
            output.Write("  遷移別: ");
            output.WriteLine(string.Join(" / ", dives
                .GroupBy(d => (d.From, d.To))
                .OrderBy(g => g.Key.From).ThenBy(g => g.Key.To)
                .Select(g => $"{g.Key.From}→{g.Key.To} {g.Count()}")));

            int stale = traces.Sum(t => t.StalePreviousDepth);
            if (stale > 0)
            {
                output.WriteLine(
                    $"  ⚠ DepthChangedEvent.PreviousDepth が直前深度と違った回数: {stale}");
            }
        }

        /// <summary>
        /// **踏破の印は奪い合われているのか、先に取った側が持ち続けるレースなのか。**
        ///
        /// 印は「深度税を払わされる側を決める通貨」なので、片側が握りっぱなしなら
        /// 「先に深度3へ行った側が一方的に有利」の一本道になる。交代が起きているかを数える。
        ///
        /// ⚠ 所有はイベント列から**再現**している(BattleState を二重に追わない、という
        /// このベンチの方針どおり)。再現の規則は <c>DepthAscendService</c> と同じ
        /// 「beforeDepth+1 .. applyDepth を潜った側で塗る」= **通過ぶんも塗る**。
        /// <b>あちらを変えたらここも変えること。</b><c>Dive.FirstReach</c> と同じ二重化。
        ///
        /// ⚠ 最終保持者の勝率は<b>因果ではない</b>。勝っている側は深く潜る余裕があるので、
        /// 逆向きの因果が混ざる。強さの正本は <c>--arena</c>。
        /// </summary>
        private static void PrintMarkContest(IReadOnlyList<MatchTrace> traces, TextWriter output)
        {
            output.WriteLine("[踏破の印の奪い合い] イベント列から再現(通過ぶんも塗る)");

            int maxDepth = traces.Count == 0 ? 1 : traces.Max(t => t.MaxDepth);
            var firstTake = new int[maxDepth + 1];
            var transfer = new int[maxDepth + 1];
            foreach (var trace in traces)
            {
                var owner = new BattleActor?[maxDepth + 1];
                foreach (var dive in trace.Dives)
                {
                    for (int d = dive.From + 1; d <= dive.To && d <= maxDepth; d++)
                    {
                        if (owner[d] == null) { firstTake[d]++; }
                        else if (owner[d] != dive.Diver) { transfer[d]++; }
                        owner[d] = dive.Diver;
                    }
                }
            }

            output.WriteLine("  深度   初取得    交代   交代/戦");
            for (int d = 2; d <= maxDepth; d++)
            {
                output.WriteLine(
                    $"    {d}   {firstTake[d],6}  {transfer[d],6}   " +
                    $"{transfer[d] / (double)traces.Count,6:F2}");
            }

            // 深度3の印だけ深掘りする。今の深度ルール(税 / 倍化)が鍵にしているのがここなので。
            output.WriteLine();
            output.WriteLine("  深度3の印(いまの税と倍化が見ている印):");

            int reached = 0, contested = 0, keptByFirst = 0;
            int win = 0, lose = 0, other = 0;
            var holdByFirst = new Sample();

            foreach (var trace in traces)
            {
                BattleActor? first = null;
                BattleActor? current = null;
                int transfers = 0;
                int takenAtTurn = 0;
                int turnsHeldByFirst = 0;

                foreach (var dive in trace.Dives)
                {
                    if (dive.From + 1 > 3 || dive.To < 3) { continue; }

                    if (current == null) { first = dive.Diver; }
                    else
                    {
                        if (current == first) { turnsHeldByFirst += dive.TurnIndex - takenAtTurn; }
                        if (current != dive.Diver) { transfers++; }
                    }
                    current = dive.Diver;
                    takenAtTurn = dive.TurnIndex;
                }

                if (first == null) { continue; }
                if (current == first) { turnsHeldByFirst += trace.Turns.Count - takenAtTurn; }

                reached++;
                if (transfers > 0) { contested++; }
                if (current == first) { keptByFirst++; }
                if (trace.Turns.Count > 0)
                {
                    holdByFirst.Add(100.0 * turnsHeldByFirst / trace.Turns.Count);
                }

                bool playerWon = trace.Result == BattleResultType.PlayerWin;
                bool enemyWon = trace.Result == BattleResultType.EnemyWin;
                bool holderWon = current == BattleActor.Player ? playerWon : enemyWon;
                bool holderLost = current == BattleActor.Player ? enemyWon : playerWon;
                if (holderWon) { win++; }
                else if (holderLost) { lose++; }
                else { other++; }
            }

            if (reached == 0)
            {
                output.WriteLine("    深度3に到達した試合が無い");
                return;
            }

            output.WriteLine($"    印が付いた試合           {reached} / {traces.Count}");
            output.WriteLine(
                $"    一度でも交代した試合       {contested}  " +
                $"({100.0 * contested / reached:F1}%)");
            output.WriteLine(
                $"    先取者が最後まで保持       {keptByFirst}  " +
                $"({100.0 * keptByFirst / reached:F1}%)");
            output.WriteLine(
                $"    先取者の保持ターン割合     {holdByFirst.Mean:F1}% (全ターンに対して)");
            output.WriteLine($"    最終保持者の勝敗 ⚠因果ではない  {Format(win, lose, other)}");
        }

        /// <summary>
        /// **行動数を揃えて潜行と非潜行を比べる。**
        ///
        /// 1ターンに複数回行動できるようになってから、上の素の比較は
        /// 「潜ったか」と「何回動いたか」を一緒に拾ってしまう。潜行札
        /// (<c>DepthRise</c>)はダメージ付きなので、潜行ターンは行動数が多いほうへ
        /// 偏りやすい。**行動数ごとに割って、同じ本数を出したターン同士で比べる。**
        ///
        /// ここで差が消えるなら、上の +4 は潜行ではなく手数を測っていたということ。
        /// 差が残るなら、それが潜行そのものの取り分。
        /// </summary>
        private static void PrintSwingByActions(
            IReadOnlyList<MatchTrace> traces, TextWriter output)
        {
            var diveActions = new Sample();
            var plainActions = new Sample();
            var byActions = new Dictionary<int, (Sample Dive, Sample Plain)>();

            foreach (var trace in traces)
            {
                var diveTurns = new HashSet<int>(trace.Dives.Select(d => d.TurnIndex));
                for (int i = 0; i < trace.Turns.Count; i++)
                {
                    bool isDive = diveTurns.Contains(i);
                    int actions = trace.Turns[i].Actions;

                    (isDive ? diveActions : plainActions).Add(actions);

                    if (!byActions.TryGetValue(actions, out var pair))
                    {
                        pair = (new Sample(), new Sample());
                        byActions[actions] = pair;
                    }
                    (isDive ? pair.Dive : pair.Plain)
                        .Add(Swing(trace, i, trace.Turns[i].Actor, 2));
                }
            }

            output.WriteLine();
            output.WriteLine("  ⚠ 1ターンに複数回行動するので、まず行動数が揃っているかを見る:");
            output.WriteLine(
                $"    潜行ターンの行動数   {diveActions.Mean,5:F2} (n={diveActions.Count})");
            output.WriteLine(
                $"    非潜行ターンの行動数 {plainActions.Mean,5:F2} (n={plainActions.Count})");

            output.WriteLine();
            output.WriteLine("  行動数を揃えた比較(1往復)。**素の差がここで消えるなら手数を見ていただけ**:");
            output.WriteLine("    行動数   潜行ターン      非潜行ターン     差        n(潜 / 非潜)");

            foreach (var entry in byActions.OrderBy(x => x.Key))
            {
                var (dive, plain) = entry.Value;
                if (dive.Count == 0 || plain.Count == 0)
                {
                    output.WriteLine(
                        $"    {entry.Key,4}     "
                        + $"{(dive.Count > 0 ? dive.Mean.ToString("+0.00;-0.00") : "-"),-15} "
                        + $"{(plain.Count > 0 ? plain.Mean.ToString("+0.00;-0.00") : "-"),-16} "
                        + $"{"-",-8}  {dive.Count} / {plain.Count}   ⚠片側のみ");
                    continue;
                }

                output.WriteLine(
                    $"    {entry.Key,4}     {dive.Mean,+6:F2}          "
                    + $"{plain.Mean,+6:F2}           "
                    + $"{dive.Mean - plain.Mean,+6:F2}    "
                    + $"{dive.Count} / {plain.Count}");
            }
        }

        private static void PrintSwing(IReadOnlyList<MatchTrace> traces, TextWriter output)
        {
            output.WriteLine("[潜った直後の HP差の動き] 手番側から見た正味。正 = その側が有利になった");
            output.WriteLine("  窓     潜行ターン          非潜行ターン        差");

            foreach (int window in Windows)
            {
                var dive = new Sample();
                var plain = new Sample();

                foreach (var trace in traces)
                {
                    var diveTurns = new HashSet<int>(trace.Dives.Select(d => d.TurnIndex));
                    for (int i = 0; i < trace.Turns.Count; i++)
                    {
                        var target = diveTurns.Contains(i) ? dive : plain;
                        target.Add(Swing(trace, i, trace.Turns[i].Actor, window));
                    }
                }

                string label = $"{window / 2}往復";
                output.WriteLine(
                    $"  {label,-6} {dive.Mean,+6:F2} (n={dive.Count,4})   " +
                    $"{plain.Mean,+6:F2} (n={plain.Count,5})   " +
                    $"{dive.Mean - plain.Mean,+6:F2}");
            }

            PrintSwingByActions(traces, output);

            output.WriteLine();
            output.WriteLine("  初到達ボーナス(2ドロー)の有無で割る(1往復・潜った側の視点):");
            foreach (var group in traces
                .SelectMany(t => t.Dives.Select(x => (Trace: t, Dive: x)))
                .GroupBy(x => x.Dive.FirstReach)
                .OrderByDescending(g => g.Key))
            {
                var sample = new Sample();
                foreach (var x in group) { sample.Add(Swing(x.Trace, x.Dive.TurnIndex, x.Dive.Diver, 2)); }
                output.WriteLine(
                    $"    {(group.Key ? "初到達" : "再到達")}  {sample.Mean,+6:F2}  (n={sample.Count})");
            }

            output.WriteLine();
            // 行動数の列を必ず添える。**この表は素の値**なので、手数の偏りが乗っている。
            // 全体の平均(上で出している)から離れている遷移は、深度ではなく手数を見ている疑い。
            output.WriteLine("  遷移別(潜った側の視点)。⚠ 素の値。**行動数の列と一緒に読む**:");
            output.WriteLine("    遷移    1往復   2往復   4往復      n   行動数");
            foreach (var group in traces
                .SelectMany(t => t.Dives.Select(d => (Trace: t, Dive: d)))
                .GroupBy(x => (x.Dive.From, x.Dive.To))
                .OrderBy(g => g.Key.From).ThenBy(g => g.Key.To))
            {
                var rows = new[] { 2, 4, 8 }.Select(w =>
                {
                    var sample = new Sample();
                    foreach (var x in group)
                    {
                        sample.Add(Swing(x.Trace, x.Dive.TurnIndex, x.Dive.Diver, w));
                    }
                    return sample;
                }).ToList();

                var actions = new Sample();
                foreach (var x in group)
                {
                    actions.Add(x.Trace.Turns[x.Dive.TurnIndex].Actions);
                }

                output.WriteLine(
                    $"    {group.Key.From}→{group.Key.To}  " +
                    string.Join("  ", rows.Select(r => $"{r.Mean,+6:F2}")) +
                    $"   {rows[0].Count,4}    {actions.Mean,4:F2}");
            }
        }

        /// <summary>
        /// turnIndex から window ターンぶんの HP差の動きを、perspective 側から見た値で返す。
        /// 試合の終わりで足りない場合は<b>あるぶんだけ</b>で打ち切る(決着した潜行を
        /// 落とすと、致命打になった潜行だけが消えて逆向きに偏るため)。
        /// </summary>
        private static double Swing(
            MatchTrace trace, int turnIndex, BattleActor perspective, int window)
        {
            int mine = 0;
            int theirs = 0;
            for (int i = turnIndex; i < turnIndex + window && i < trace.Turns.Count; i++)
            {
                mine += perspective == BattleActor.Player
                    ? trace.Turns[i].PlayerHpDelta
                    : trace.Turns[i].EnemyHpDelta;
                theirs += perspective == BattleActor.Player
                    ? trace.Turns[i].EnemyHpDelta
                    : trace.Turns[i].PlayerHpDelta;
            }
            return mine - theirs;
        }

        /// <summary>
        /// **「ちょっと損な平均」の裏に上振れがあるか。**
        ///
        /// 平均だけでは「ちょっと損だが使いこなせば大きく得」と「ただ一律に少し損」を
        /// 区別できない。狙いがハイリスクハイリターンなら、潜行は非潜行より
        /// <b>裾が広い</b>(標準偏差が大きい / 上位が大きく伸びる)はず。
        /// 平均が同じで裾だけ広ければ、それが「使いこなす余地」の正体になる。
        /// </summary>
        private static void PrintSwingSpread(IReadOnlyList<MatchTrace> traces, TextWriter output)
        {
            output.WriteLine("[潜行の当たり外れ] HP差の分布。裾が広い = 使いこなす余地がある");

            foreach (int window in new[] { 2, 8 })
            {
                var dive = new Sample();
                var plain = new Sample();
                foreach (var trace in traces)
                {
                    var diveTurns = new HashSet<int>(trace.Dives.Select(d => d.TurnIndex));
                    for (int i = 0; i < trace.Turns.Count; i++)
                    {
                        var target = diveTurns.Contains(i) ? dive : plain;
                        target.Add(Swing(trace, i, trace.Turns[i].Actor, window));
                    }
                }

                output.WriteLine($"  {window / 2}往復");
                output.WriteLine(
                    "    区分       下位25%    中央   上位25%  上位10%平均    平均   標準偏差");
                WriteSpread(output, "潜行", dive);
                WriteSpread(output, "非潜行", plain);
            }
        }

        private static void WriteSpread(TextWriter output, string label, Sample sample)
        {
            output.WriteLine(
                $"    {label,-8} {sample.Quantile(0.25),7:F1} {sample.Quantile(0.50),7:F1} " +
                $"{sample.Quantile(0.75),8:F1} {sample.TopMean(0.10),10:F1} " +
                $"{sample.Mean,8:F2} {sample.StdDev,9:F2}");
        }

        private static void PrintFirstDiverWinRate(
            IReadOnlyList<MatchTrace> traces, TextWriter output)
        {
            output.WriteLine("[その遷移を先に取った側の勝率] ⚠ 先手の有利がそのまま乗る");
            foreach (var key in new[] { (1, 2), (2, 3), (3, 4) })
            {
                int win = 0, lose = 0, other = 0;
                foreach (var trace in traces)
                {
                    var first = trace.Dives
                        .FirstOrDefault(d => d.From == key.Item1 && d.To == key.Item2);
                    if (first == null) { continue; }
                    Tally(trace.Result, first.Diver, ref win, ref lose, ref other);
                }
                output.WriteLine($"    {key.Item1}→{key.Item2}  {Format(win, lose, other)}");
            }
        }

        private static void PrintDiveMajorityWinRate(
            IReadOnlyList<MatchTrace> traces, TextWriter output)
        {
            int win = 0, lose = 0, other = 0, tie = 0;
            foreach (var trace in traces)
            {
                int player = trace.Dives.Count(d => d.Diver == BattleActor.Player);
                int enemy = trace.Dives.Count(d => d.Diver == BattleActor.Enemy);
                if (player == enemy) { tie++; continue; }
                var more = player > enemy ? BattleActor.Player : BattleActor.Enemy;
                Tally(trace.Result, more, ref win, ref lose, ref other);
            }
            output.WriteLine("[潜行回数が多かった側の勝率]");
            output.WriteLine($"    {Format(win, lose, other)}   (同数で除外 {tie}戦)");
        }

        private static void Tally(
            BattleResultType result, BattleActor actor, ref int win, ref int lose, ref int other)
        {
            bool playerWon = result == BattleResultType.PlayerWin;
            bool enemyWon = result == BattleResultType.EnemyWin;
            if (!playerWon && !enemyWon) { other++; return; }
            bool actorWon = actor == BattleActor.Player ? playerWon : enemyWon;
            if (actorWon) { win++; } else { lose++; }
        }

        private static string Format(int win, int lose, int other)
        {
            int total = win + lose + other;
            if (total == 0) { return "該当なし"; }
            return $"{win,3}勝 {lose,3}敗 / 決着以外 {other,3}  " +
                   $"= {100.0 * win / total,5:F1}%  (n={total})";
        }

        /// <summary>
        /// 平均だけでなく<b>裾</b>まで見られるように値を保持する。
        /// 「ちょっと損な平均の裏に大きな上振れがあるか」は分位でしか区別できないため。
        /// </summary>
        private sealed class Sample
        {
            private readonly List<double> _values = new List<double>();
            private double _sum;
            private double[]? _sorted;

            public int Count { get; private set; }
            public void Add(double value)
            {
                _values.Add(value);
                _sum += value;
                Count++;
                _sorted = null;
            }
            public double Mean => Count == 0 ? 0 : _sum / Count;

            public double StdDev
            {
                get
                {
                    if (Count < 2) { return 0; }
                    double mean = Mean;
                    double sq = 0;
                    foreach (var v in _values) { sq += (v - mean) * (v - mean); }
                    return Math.Sqrt(sq / (Count - 1));
                }
            }

            /// <summary>下位からの割合 q (0..1) の位置の値。線形補間はせず近い方を取る。</summary>
            public double Quantile(double q)
            {
                if (Count == 0) { return 0; }
                if (_sorted == null)
                {
                    _sorted = _values.ToArray();
                    Array.Sort(_sorted);
                }
                int index = (int)Math.Round(q * (Count - 1));
                if (index < 0) { index = 0; }
                if (index >= Count) { index = Count - 1; }
                return _sorted[index];
            }

            /// <summary>上位 q の平均。「使いこなせたときの取り分」を見るための値。</summary>
            public double TopMean(double q)
            {
                if (Count == 0) { return 0; }
                if (_sorted == null)
                {
                    _sorted = _values.ToArray();
                    Array.Sort(_sorted);
                }
                int take = Math.Max(1, (int)Math.Round(Count * q));
                double sum = 0;
                for (int i = Count - take; i < Count; i++) { sum += _sorted[i]; }
                return sum / take;
            }
        }

        // ------------------------------------------------------------ 収集

        private sealed class TurnRecord
        {
            public BattleActor Actor;
            public int PlayerHpDelta;
            public int EnemyHpDelta;

            /// <summary>
            /// そのターンに打った行動の数(カード + スキル。ターン終了は数えない)。
            ///
            /// **1ターンに複数回行動できるようになってから要る。**潜行ターンは
            /// 「潜行札を出したターン」なので、他に何枚出したかで HP差が動く。
            /// これを見ないと「潜ったから得をした」と「たくさん出したから得をした」が
            /// 区別できない。
            /// </summary>
            public int Actions;
        }

        private sealed class Dive
        {
            public int TurnIndex;
            public BattleActor Diver;
            public int From;
            public int To;

            /// <summary>
            /// その深度への<b>戦闘中はじめての到達</b>か。true なら初到達ボーナス(2ドロー)が
            /// 付いている。DepthReachState.TryMarkFirstReached と同じ条件を
            /// イベント列側で再現している(上昇時・着地深度のみ・先着片側)。
            /// </summary>
            public bool FirstReach;
        }

        /// <summary>
        /// 1戦ぶんの「ターンごとの HP の動き」と「潜行の位置」。
        /// <b>状態を二重に追わない</b>方針どおり BattleState は見ず、イベント列だけから作る。
        /// </summary>
        private sealed class MatchTrace
        {
            public readonly List<TurnRecord> Turns = new List<TurnRecord>();
            public readonly List<Dive> Dives = new List<Dive>();
            public int Seed;
            public BattleResultType Result;
            public bool Completed;

            /// <summary>エンカウントの最大深度(印の表の行数)。</summary>
            public int MaxDepth;

            /// <summary>DepthChangedEvent.PreviousDepth が実際の直前深度と違った回数。</summary>
            public int StalePreviousDepth;

            /// <summary>イベント列だけから追う現在の深度。初期値は InitialDepth = 1。</summary>
            private int _depth = 1;

            // 到達済みの深度。長さを決め打たないよう集合で持つ(以前は bool[5] で、深度5で落ちた)。
            private readonly HashSet<int> _reached = new HashSet<int>();

            public void Consume(IReadOnlyList<BattleEvent> events)
            {
                foreach (var (battleEvent, _) in BattleEventTree.Flatten(events))
                {
                    switch (battleEvent)
                    {
                        case TurnStartedEvent e:
                            Turns.Add(new TurnRecord { Actor = e.Actor });
                            break;

                        // 行動数。ターン終了(EndTurnAction)はイベントを出さないので入らない。
                        case CardPlayedEvent _:
                        case SkillPlayedEvent _:
                            if (Turns.Count > 0) { Turns[Turns.Count - 1].Actions++; }
                            break;

                        // 深度が上がったものだけ。下降と、最大深度での空振り
                        // (DepthAscendService が最大深度でクランプするので NewDepth == 現在深度)は
                        // ここに来ない。
                        //
                        // ⚠ 判定に e.PreviousDepth を使わない。あれは DepthAtUse
                        // (効果解決の文脈を作った時点の深度)で、直前の深度とは限らない。
                        // MatchStats と同じく NewDepth から自分で深度を追い、そちらを正とする。
                        // ずれた回数は StalePreviousDepth に出す。
                        case DepthChangedEvent e:
                            if (e.PreviousDepth != _depth) { StalePreviousDepth++; }
                            if (e.NewDepth > _depth && Turns.Count > 0)
                            {
                                Dives.Add(new Dive
                                {
                                    TurnIndex = Turns.Count - 1,
                                    Diver = e.Actor,
                                    From = _depth,
                                    To = e.NewDepth,
                                    FirstReach = _reached.Add(e.NewDepth),
                                });
                            }
                            _depth = e.NewDepth;
                            break;

                        // 実際に動いた分だけを取る。Kind は見ない
                        // (回復も自傷も税も、差の動きとしては同じ軸に乗る)。
                        case HpChangedEvent e:
                            if (Turns.Count == 0) { break; }
                            var current = Turns[Turns.Count - 1];
                            int delta = e.AfterHp - e.BeforeHp;
                            if (e.TargetActor == BattleActor.Player)
                            {
                                current.PlayerHpDelta += delta;
                            }
                            else if (e.TargetActor == BattleActor.Enemy)
                            {
                                current.EnemyHpDelta += delta;
                            }
                            break;
                    }
                }
            }
        }
    }
}
