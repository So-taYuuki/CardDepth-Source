using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using BattleLogic.Core.Battle;
using BattleLogic.Core.CPU;

namespace BattleLogic_sandbox.Runner
{
    /// <summary>
    /// CPU 同士を戦わせて勝率を出す。CPU を強くする作業のメーター。
    ///
    /// **必ず先後を入れ替えて2回戦わせる**。このゲームは先手が場に1枚積むところから始まるので、
    /// 片側だけで測ると先後の差を CPU の強さと取り違える。
    ///
    /// 1 seed = 先後入替の2戦を単位に回す(PlaySeed)。直列でも --jobs の並列でも同じ PlaySeed を通り、
    /// 集計は seed の順に1か所でやるので、**並列にしても結果は1戦も変わらない**。
    /// 並列の配り方 → ArenaWorkers
    /// </summary>
    internal static class Arena
    {
        internal sealed class Record
        {
            public int Win, Lose, Draw, Crash;
            public readonly List<int> Turns = new List<int>();
            public int Total => Win + Lose + Draw + Crash;
            public double WinRate => Total == 0 ? 0 : 100.0 * Win / Total;
        }

        /// <summary>A から見た1戦の結果。</summary>
        internal enum Outcome { Win, Lose, Draw, Crash }

        /// <summary>1 seed ぶん(A 先手 / A 後手 の2戦)の結果。子プロセスとの受け渡しもこの形。</summary>
        internal readonly struct SeedOutcome
        {
            public readonly Outcome First, Second;
            public readonly int FirstTurn, SecondTurn;

            public SeedOutcome(Outcome first, int firstTurn, Outcome second, int secondTurn)
            {
                First = first; FirstTurn = firstTurn;
                Second = second; SecondTurn = secondTurn;
            }

            private static readonly string Codes = "WLDC";   // Outcome の並びと揃える

            public string Format(int seed)
                => $"{seed} {Codes[(int)First]} {FirstTurn} {Codes[(int)Second]} {SecondTurn}";

            public static (int Seed, SeedOutcome Outcome) Parse(string line)
            {
                var p = line.Split(' ');
                if (p.Length != 5) { throw new FormatException($"--arena の結果行が読めない: \"{line}\""); }
                return (int.Parse(p[0]), new SeedOutcome(
                    Decode(p[1]), int.Parse(p[2]), Decode(p[3]), int.Parse(p[4])));
            }

            private static Outcome Decode(string code)
            {
                int i = code.Length == 1 ? Codes.IndexOf(code[0]) : -1;
                if (i < 0) { throw new FormatException($"--arena の勝敗コードが読めない: \"{code}\""); }
                return (Outcome)i;
            }
        }

        /// <param name="jobs">
        /// 1 なら今までどおりこのプロセスで順に回す。2 以上なら子プロセスを jobs 本立てて seed を配る。
        /// </param>
        public static void Run(
            string aName, string bName, int baseSeed, int matches, TextWriter output, int jobs = 1)
        {
            output.WriteLine($"===== {aName} vs {bName} / {matches * 2} 戦 (先後入替) =====");

            var sw = Stopwatch.StartNew();

            SeedOutcome[] outcomes;
            if (jobs <= 1)
            {
                outcomes = new SeedOutcome[matches];
                for (int i = 0; i < matches; i++) { outcomes[i] = PlaySeed(aName, bName, baseSeed + i); }
            }
            else
            {
                // CPU 名の誤りは子の中で落ちると読みにくいので、ここで先に弾く。
                CpuCatalog.Create(aName);
                CpuCatalog.Create(bName);
                outcomes = ArenaWorkers.Play(aName, bName, baseSeed, matches, jobs);
            }

            var a = new Record();
            foreach (var o in outcomes) { Tally(a, o.First, o.FirstTurn); }
            foreach (var o in outcomes) { Tally(a, o.Second, o.SecondTurn); }

            sw.Stop();

            output.WriteLine($"  {aName,-10} {a.Win,4}勝 {a.Lose,4}敗 {a.Draw,3}分"
                           + (a.Crash > 0 ? $" {a.Crash}落" : "")
                           + $"  勝率 {a.WinRate,5:F1}%  {Interval(a, matches)}");
            if (a.Turns.Count > 0)
            {
                var sorted = a.Turns.OrderBy(t => t).ToList();
                output.WriteLine($"  決着ターン: median {sorted[sorted.Count / 2]} "
                               + $"/ avg {a.Turns.Average():F1} / max {sorted[sorted.Count - 1]}");
            }
            // 並列のときの ms/戦 は「壁時計 ÷ 戦数」。1戦の重さではなく、回し切るまでの速さ。
            output.WriteLine($"  所要 {sw.Elapsed.TotalMilliseconds / (matches * 2),6:F1} ms/戦 "
                           + $"(計 {sw.Elapsed.TotalSeconds:F1} 秒"
                           + (jobs > 1 ? $" / 並列 {Math.Min(jobs, matches)}" : "") + ")");
            output.WriteLine();
        }

        /// <summary>
        /// 1 seed ぶんの2戦。A 先手のあと、同じ seed で A 後手(同じ初期配置の裏返し)。
        ///
        /// **CPU は1戦ごとに作り直す。**SearchCpuActionSelector などは _lastScores のような
        /// 状態を持つので、使い回すと「どの順で回したか」が結果に入り込む余地ができる。
        /// </summary>
        internal static SeedOutcome PlaySeed(string aName, string bName, int seed)
        {
            var (first, firstTurn) = PlayOne(aName, bName, seed, aIsPlayer: true);
            var (second, secondTurn) = PlayOne(bName, aName, seed, aIsPlayer: false);
            return new SeedOutcome(first, firstTurn, second, secondTurn);
        }

        private static (Outcome, int) PlayOne(
            string playerName, string enemyName, int seed, bool aIsPlayer)
        {
            var runner = new AiMatchRunner(
                CpuCatalog.Create(playerName),
                CpuCatalog.Create(enemyName),
                logDirectory: null,
                continueOnError: true);

            var result = runner.RunOne(seed);
            if (!result.IsCompleted) { return (Outcome.Crash, result.Turn); }

            bool aWon = aIsPlayer
                ? result.Result == BattleResultType.PlayerWin
                : result.Result == BattleResultType.EnemyWin;
            bool aLost = aIsPlayer
                ? result.Result == BattleResultType.EnemyWin
                : result.Result == BattleResultType.PlayerWin;

            if (aWon) { return (Outcome.Win, result.Turn); }
            if (aLost) { return (Outcome.Lose, result.Turn); }
            return (Outcome.Draw, result.Turn);
        }

        private static void Tally(Record into, Outcome outcome, int turn)
        {
            // 落ちた試合はターンを数えない(今までどおり)。
            if (outcome == Outcome.Crash) { into.Crash++; return; }

            into.Turns.Add(turn);
            if (outcome == Outcome.Win) { into.Win++; }
            else if (outcome == Outcome.Lose) { into.Lose++; }
            else { into.Draw++; }
        }

        /// <summary>
        /// 勝率の 95% 信頼区間。これが無いと「50戦で 56%」を強くなったと読んでしまう。
        ///
        /// n には**試合数ではなく seed の数**を使う。先後入替の2戦は同じ seed = 同じ初期配置なので
        /// 独立試行ではない。試合数で割ると区間が √2 倍狭く出て、差が無いものを差ありと読む。
        ///
        /// なお seed の帯そのものにも偏りがある(実測: 同じ組み合わせで seed 2026 帯は 21.5%、
        /// 777 帯は 31.0%)。**CPU を比べるときは必ず同じ seed 帯で回すこと。**
        /// </summary>
        private static string Interval(Record r, int seedCount)
        {
            int games = r.Win + r.Lose + r.Draw;
            if (games == 0 || seedCount == 0) { return ""; }
            double p = (double)r.Win / games;
            double half = 1.96 * Math.Sqrt(p * (1 - p) / seedCount) * 100.0;
            return $"(±{half:F1})";
        }

        /// <summary>カタログ全員の総当たり。</summary>
        public static void RoundRobin(int baseSeed, int matches, TextWriter output, int jobs = 1)
        {
            var names = CpuCatalog.Names;
            output.WriteLine($"===== 総当たり / 各カード {matches * 2} 戦 =====");
            output.WriteLine();

            for (int i = 0; i < names.Count; i++)
            {
                for (int j = i + 1; j < names.Count; j++)
                {
                    Run(names[i], names[j], baseSeed, matches, output, jobs);
                }
            }
        }
    }
}
