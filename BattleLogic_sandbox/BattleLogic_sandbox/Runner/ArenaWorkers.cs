using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;

namespace BattleLogic_sandbox.Runner
{
    /// <summary>
    /// --arena の seed を**子プロセス**に配って並列に回す。--jobs N のときだけ使われる。
    ///
    /// スレッドではなくプロセスにしたのは、作った当時(10-16)Core に**スレッド安全でない static キャッシュ**があったから:
    ///   CardViewFactory.FactCache / TextCache、CardPotentialEstimator.Cache(どれも素の Dictionary だった)。
    /// 場の初期カード("Hello World!")の CardDefinition が試合ごとに new されるので、
    /// これらには**毎試合書き込みが入る**。先に温めて読み取り専用にする手が使えない。
    /// 同時に書くと Dictionary が壊れ、落ちるか、黙って違う値を返す(= 勝率が静かに狂う)。--thread-check で実測した。
    /// ※ 同じ日のうちに3つとも ConcurrentDictionary に直した(--thread-check で 0 / 0)。
    ///   スレッドに切り替えてもよくなったが、static ごと分かれるプロセスの方が試合同士の独立が強いので、そのままにしてある。
    ///
    /// 配り方は「空いた子に次の seed を1つ渡す」。試合の長さがばらつくので、
    /// 最初に帯を切って渡すより偏りが出ない。どの子がどの seed を回しても結果は同じ
    /// (CPU も facade も試合ごとに作り直すので、試合をまたぐ状態が無い)。
    ///
    /// 親と子の間は1行1 seed の素のテキスト:
    ///   親 → 子: "1111"
    ///   子 → 親: "1111 W 23 L 31"(A 先手の勝敗とターン、A 後手の勝敗とターン)
    /// </summary>
    internal static class ArenaWorkers
    {
        public const string WorkerFlag = "--arena-worker";

        /// <summary>親側。seed を配って、seed の順に並んだ結果を返す。</summary>
        public static Arena.SeedOutcome[] Play(
            string aName, string bName, int baseSeed, int matches, int jobs)
        {
            var outcomes = new Arena.SeedOutcome[matches];
            int next = -1;
            var errors = new List<Exception>();

            var threads = new List<Thread>();
            for (int w = 0; w < Math.Min(jobs, matches); w++)
            {
                var thread = new Thread(() =>
                {
                    try { Drive(aName, bName, baseSeed, matches, outcomes, ref next); }
                    catch (Exception ex) { lock (errors) { errors.Add(ex); } }
                });
                thread.Start();
                threads.Add(thread);
            }
            // Join が書き込みの見え方も保証するので、outcomes に lock は要らない
            // (各要素を書くのは、その seed を取ったスレッド1本だけ)。
            foreach (var thread in threads) { thread.Join(); }

            if (errors.Count > 0) { throw new AggregateException(errors); }
            return outcomes;
        }

        /// <summary>子1つぶん。空いたら次の seed を取りに行く。</summary>
        private static void Drive(
            string aName, string bName, int baseSeed, int matches,
            Arena.SeedOutcome[] outcomes, ref int next)
        {
            using var process = StartWorker(aName, bName);
            try
            {
                while (true)
                {
                    int i = Interlocked.Increment(ref next);
                    if (i >= matches) { break; }

                    int seed = baseSeed + i;
                    process.StandardInput.WriteLine(seed);
                    process.StandardInput.Flush();

                    string? line = process.StandardOutput.ReadLine();
                    if (line == null)
                    {
                        throw new InvalidOperationException(
                            $"--arena の子プロセスが seed {seed} の途中で終了した");
                    }
                    var (gotSeed, outcome) = Arena.SeedOutcome.Parse(line);
                    if (gotSeed != seed)
                    {
                        throw new InvalidOperationException(
                            $"--arena の子プロセスの返事が食い違った: 送った seed {seed} / 返った行 \"{line}\"");
                    }
                    outcomes[i] = outcome;
                }
            }
            finally
            {
                process.StandardInput.Close();   // 子は EOF で抜ける
                process.WaitForExit();
            }
        }

        private static Process StartWorker(string aName, string bName)
        {
            // dotnet run でも exe 直叩きでも、今動いているものと同じビルドを子にする。
            string? self = Environment.ProcessPath;
            string dll = Assembly.GetExecutingAssembly().Location;
            bool viaHost = self == null
                || Path.GetFileNameWithoutExtension(self)
                       .Equals("dotnet", StringComparison.OrdinalIgnoreCase);

            var info = new ProcessStartInfo(viaHost ? "dotnet" : self!)
            {
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                // stderr は親のコンソールにそのまま流す(子が落ちたときの理由が見える)。
            };
            if (viaHost) { info.ArgumentList.Add(dll); }
            info.ArgumentList.Add(WorkerFlag);
            info.ArgumentList.Add(aName);
            info.ArgumentList.Add(bName);
            foreach (var arg in SandboxEncounter.ArgsForChild()) { info.ArgumentList.Add(arg); }

            return Process.Start(info)
                ?? throw new InvalidOperationException("--arena の子プロセスを起動できなかった");
        }

        /// <summary>
        /// 子側。stdin から seed を1行ずつ受け取り、先後入替の2戦を回して1行返す。EOF で終わる。
        /// </summary>
        public static void Serve(string aName, string bName, TextReader input, TextWriter output)
        {
            string? line;
            while ((line = input.ReadLine()) != null)
            {
                if (line.Length == 0) { continue; }
                int seed = int.Parse(line);
                var outcome = Arena.PlaySeed(aName, bName, seed);
                output.WriteLine(outcome.Format(seed));
                output.Flush();
            }
        }
    }
}
