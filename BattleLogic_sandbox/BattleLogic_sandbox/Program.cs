using System;
using System.Collections.Generic;
using BattleLogic_sandbox.Log;
using BattleLogic_sandbox.Runner;
using BattleLogic.Core.CPU;

namespace BattleLogic_sandbox
{
    internal class Program
    {
        // 使い方:
        //   dotnet run -- [baseSeed] [戦数] [ログ出力先] [--continue-on-error]
        //     ルールの素の挙動確認。SimpleCpu が両側を打つ。従来どおり。
        //   dotnet run -- [baseSeed] [戦数] --arena <A> <B>
        //     CPU 同士を先後入替で戦わせて勝率を出す。例) --arena simple lookahead
        //   dotnet run -- [baseSeed] [戦数] --arena
        //     カタログ全員の総当たり。
        //   --arena に --jobs N を足すと、seed を子プロセス N 本に配って並列に回す(既定 1 = 今までどおり直列)。
        //     結果は直列と1戦も変わらない。変わるのは所要だけ。例) --arena pimc3 simple --jobs 16
        //     スレッドでなくプロセスなのは、作った当時 Core の static キャッシュがスレッド安全でなかったため(10-16 に直した)→ Runner/ArenaWorkers
        //   dotnet run -- [baseSeed] [戦数] --bench
        //     探索の実現可能性の計測。
        //   dotnet run -- [baseSeed] [戦数] --policy-check
        //     情報ポリシーの検証。隠された並びを変えても手が変わらないか。
        //   dotnet run -- [baseSeed] [戦数] --legal [cpu...]
        //     1ターンに何が選べるかの計測(選択肢の幅)。既定は simple と出荷CPU。
        //   dotnet run -- [baseSeed] [戦数] --turn-tree [cpu]
        //     1ターンの中で打てる手順が全部で何通りあるか(ターン内を全部読むと何通りか)。既定は deep。
        //   dotnet run -- [baseSeed] [戦数] --stats [cpu] [cpu2]
        //     深度別の集計(ターン / パス率 / 与ダメ / 税 / 成立演算)を任意の CPU で取る。
        //     既定は pimc3 同士。cpu を2つ渡すと Player / Enemy に別々に挿す。
        //   dotnet run -- [baseSeed] [戦数] --dive [cpu] [cpu2]
        //     「潜った側はそのあと得をしているか」の計測。潜行ターンと非潜行ターンで
        //     HP差の動きを比べる。既定は pimc3 同士。
        //   dotnet run -- [baseSeed] [戦数] --shape [playerCpu] [enemyCpu]
        //     1戦の形(ターン数 / 深度の推移 / 演出の長さの見積り)。既定は simple vs 出荷 CPU(Unity のステージ1と同じ相手。11-12 から pimc3)。
        //     戦数 1 ならターンごとの経過も出す。秒は見積り。
        //   dotnet run -- [baseSeed] [戦数] --clone-check
        //     局面の複製(Clone)が旧方式(Replay)と1手も違わないことの検証 + 速度比較。
        //   dotnet run -- [baseSeed] [戦数] --thread-check [playerCpu] [enemyCpu] [--threads N] [--rounds N]
        //     Core の static キャッシュを複数スレッドから同時に触ったら壊れるかの再現試験(Unity は CPU を別スレッドで回す)。
        //     既定は simple vs deep / スレッド数 = CPU のコア数 / 3 回。ExitCode は変えない(結果を読む試験)。
        //   dotnet run -- [baseSeed] [戦数] --cpu-profile [cpu]
        //     相手の CPU の1手の時間の内訳(複製・行動・展開・評価…)と、選んだ手の指紋。既定は出荷 CPU。
        //     Player は simple。速くする変更の前後で指紋が同じなら、同じ手を選んでいる。
        //     最後に SubmitAction の中の段ごとの内訳も出す(2026-11-12)。
        //   dotnet run -- [baseSeed] [seed数] --distill-data <out.csv> [先生の cpu]
        //     蒸留の実験のデータ。先生(既定 pimc5。出荷 CPU を pimc3 にした後も、強い方を先生にする)同士の対戦で、判断ごとの候補と評価項目の値(1手読み)と先生の手を書く。
        //   dotnet run -- 0 0 --distill-train <確かめに回す最初の seed> <csv...>
        //     集めたデータで1手読みの重みを学習し、先生と同じ手を選ぶ割合と、--arena に渡せる tune: の名前を出す。
        //   dotnet run -- [baseSeed] [seed数] --agree <driver> <cpu> [cpu...]
        //     同じ局面で CPU 同士が同じ手を選ぶ割合(一致率)。対戦は driver 同士で進め、判断ごとに全員に聞く。
        //     最後の AGREE 行は seed 帯を分けて回したときに足し合わせる用(2026-11-12)。
        //   dotnet run -- [baseSeed] [seed数] --calib [cpu] [cpu2] [--jobs N]
        //     評価値と勝率の対応表。自己対戦(既定 pimc3 同士)のターンの終わりごとに Deep の評価値を記録し、勝敗と突き合わせる。
        //     ターン別 / 評価値の帯別 / 決着まで何ターン前か別 / 葉の深さ別(探索の葉の点は深いほど当たらないか)。
        //     --jobs はスレッド数(既定 1)。--encounter を付ければルールの案ごとに同じ物差しで測れる(2026-11-12)。
        //   --encounter <id> はどのモードにも付けられる。既定は debug_001(今の深度4)。深度6版のエンカウントを Core に足したら、これで切り替える。
        //   --normal-priority もどのモードにも付けられる。既定では自分の優先度を「通常以下」に落とす(子プロセスも引き継ぐ。2026-11-13)。
        //   seed は baseSeed + i。落ちた試合はその seed で単発再実行できる。
        static void Main(string[] args)
        {
            // 優先度を「通常以下」に落とす(子プロセスも引き継ぐ)。他の作業を止めないため。--normal-priority で外す(2026-11-13)
            args = HostPriority.Apply(args);

            // どのモードより先に抜く(CPU 名などの位置引数に混ざらないように)。既定は debug_001。
            args = SandboxEncounter.Consume(args);

            int baseSeed = ArgInt(args, 0, 1111);
            int matches = ArgInt(args, 1, 1);
            string logDirectory = ArgString(args, 2, MatchLogFile.DefaultDirectory);
            bool continueOnError = Array.IndexOf(args, "--continue-on-error") >= 0;

            // --arena --jobs の子プロセス。stdin で seed を受け取り、1行ずつ結果を返す。人が叩くものではない。
            int workerAt = Array.IndexOf(args, ArenaWorkers.WorkerFlag);
            if (workerAt >= 0)
            {
                ArenaWorkers.Serve(args[workerAt + 1], args[workerAt + 2], Console.In, Console.Out);
                return;
            }

            // AI 調査用の計測モード。通常の集計経路には一切影響しない。
            if (Array.IndexOf(args, "--bench") >= 0)
            {
                Bench.AiFeasibilityBench.Run(baseSeed, matches);
                return;
            }

            // 相手の CPU の1手がどこに時間を使っているか(WebGL で画面が止まる時間を縮める下調べ)。
            int profileAt = Array.IndexOf(args, "--cpu-profile");
            if (profileAt >= 0)
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                string cpu = profileAt + 1 < args.Length && !args[profileAt + 1].StartsWith("--")
                    ? args[profileAt + 1]
                    : CpuAgent.ShippingName;
                Bench.CpuProfileBench.Run(baseSeed, matches, cpu, Console.Out);
                return;
            }

            // 蒸留の実験(2026-11-12): 重い探索の判断を1手読みの重みに写せるか
            int distillDataAt = Array.IndexOf(args, "--distill-data");
            if (distillDataAt >= 0)
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                string teacher = distillDataAt + 2 < args.Length && !args[distillDataAt + 2].StartsWith("--")
                    ? args[distillDataAt + 2]
                    : "pimc5";
                Bench.DistillBench.Collect(baseSeed, matches, teacher, args[distillDataAt + 1], Console.Out);
                return;
            }
            int distillTrainAt = Array.IndexOf(args, "--distill-train");
            if (distillTrainAt >= 0)
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                int testFrom = int.Parse(args[distillTrainAt + 1]);
                var paths = args.Skip(distillTrainAt + 2).TakeWhile(a => !a.StartsWith("--")).ToList();
                Bench.DistillBench.Train(paths, testFrom, Console.Out);
                return;
            }

            // 同じ局面で CPU 同士が同じ手を選ぶ割合(2026-11-12)
            int agreeAt = Array.IndexOf(args, "--agree");
            if (agreeAt >= 0)
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                var cpus = args.Skip(agreeAt + 1).TakeWhile(a => !a.StartsWith("--")).ToList();
                Bench.AgreementBench.Run(baseSeed, matches, cpus, Console.Out);
                return;
            }

            // 評価値と勝率の対応表(2026-11-12)。深く読んで得するゲームかを切り分ける物差し
            int calibAt = Array.IndexOf(args, "--calib");
            if (calibAt >= 0)
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                var calibNames = args.Skip(calibAt + 1).TakeWhile(a => !a.StartsWith("--")).ToList();
                string calibPlayer = calibNames.Count > 0 ? calibNames[0] : CpuAgent.ShippingName;
                string calibEnemy = calibNames.Count > 1 ? calibNames[1] : calibPlayer;
                Bench.CalibrationBench.Run(baseSeed, matches, calibPlayer, calibEnemy,
                    ArgAfter(args, "--jobs", 1), Console.Out);
                return;
            }

            // 局面の複製が正しいかの検証。落ちたら ExitCode 1。
            if (Array.IndexOf(args, "--clone-check") >= 0)
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                Bench.CloneEquivalenceBench.Run(baseSeed, matches, Console.Out);
                return;
            }

            // 1ターンに何が選べるかの計測。強さではなく「選択肢の幅」を見る。
            int legalAt = Array.IndexOf(args, "--legal");
            if (legalAt >= 0)
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                var cpus = new List<string>();
                for (int i = legalAt + 1; i < args.Length && !args[i].StartsWith("--"); i++)
                {
                    cpus.Add(args[i]);
                }
                // 既定は simple と出荷CPU の2本。**打ち手を変えても幅が変わらないなら構造の問題。**
                if (cpus.Count == 0) { cpus.Add("simple"); cpus.Add(CpuAgent.ShippingName); }
                Bench.LegalWidthBench.Run(baseSeed, matches, Console.Out, cpus);
                return;
            }

            // ターン内を全部読むと何通りになるか。読む価値を決める前の大きさの計測。
            int turnTreeAt = Array.IndexOf(args, "--turn-tree");
            if (turnTreeAt >= 0)
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                string cpuName = turnTreeAt + 1 < args.Length && !args[turnTreeAt + 1].StartsWith("--")
                    ? args[turnTreeAt + 1]
                    : "deep";
                Bench.TurnTreeBench.Run(baseSeed, matches, cpuName, Console.Out);
                return;
            }

            // 「どれを出すか」に演算上の意味があるか。UI で直す話かルールで直す話かの切り分け。
            int choiceAt = Array.IndexOf(args, "--choice");
            if (choiceAt >= 0)
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                string cpu = choiceAt + 1 < args.Length && !args[choiceAt + 1].StartsWith("--")
                    ? args[choiceAt + 1]
                    : CpuAgent.ShippingName;
                Bench.ChoiceImpactBench.Run(baseSeed, matches, Console.Out, cpu);
                return;
            }

            // 成立判定の写像の机上比較。Core を触らずに候補を絞るための道具。
            int mappingAt = Array.IndexOf(args, "--mapping");
            if (mappingAt >= 0)
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                string cpu = mappingAt + 1 < args.Length && !args[mappingAt + 1].StartsWith("--")
                    ? args[mappingAt + 1]
                    : CpuAgent.ShippingName;
                Bench.MappingStudy.Run(baseSeed, matches, Console.Out, cpu);
                return;
            }

            // 情報ポリシーの検証(隠された並びを変えても手が変わらないか)。落ちたら ExitCode 1。
            if (Array.IndexOf(args, "--policy-check") >= 0)
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                Bench.InfoPolicyCheck.Run(baseSeed, matches, Console.Out);
                return;
            }

            if (Array.IndexOf(args, "--text") >= 0)
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                if (Array.IndexOf(args, "--dump") >= 0) { Check.EffectTextCheck.Dump(Console.Out); }
                Environment.ExitCode = Check.EffectTextCheck.Run(Console.Out);
                return;
            }

            // Core の static キャッシュを複数スレッドから同時に触ったら壊れるかの再現試験。
            // Unity は CPU を別スレッドで回すので、その前提を確かめる。結果を見る試験で ExitCode は変えない。
            int threadCheckAt = Array.IndexOf(args, "--thread-check");
            if (threadCheckAt >= 0)
            {
                var threadNames = new List<string>();
                for (int i = threadCheckAt + 1; i < args.Length && !args[i].StartsWith("--"); i++)
                {
                    threadNames.Add(args[i]);
                }
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                Bench.ThreadSafetyCheck.Run(
                    baseSeed, matches,
                    threadNames.Count > 0 ? threadNames[0] : "simple",
                    threadNames.Count > 1 ? threadNames[1] : "deep",
                    threads: ArgAfter(args, "--threads", Environment.ProcessorCount),
                    rounds: ArgAfter(args, "--rounds", 3),
                    Console.Out);
                return;
            }

            int explainAt = Array.IndexOf(args, "--explain");
            if (explainAt >= 0)
            {
                var names = new List<string>();
                for (int i = explainAt + 1; i < args.Length && !args[i].StartsWith("--"); i++)
                {
                    names.Add(args[i]);
                }
                ExplainRunner.Run(
                    names.Count > 0 ? names[0] : "lookahead",
                    names.Count > 1 ? names[1] : null,
                    baseSeed,
                    Console.Out,
                    maxTurns: matches);
                return;
            }

            int arenaAt = Array.IndexOf(args, "--arena");
            if (arenaAt >= 0)
            {
                var sides = new List<string>();
                for (int i = arenaAt + 1; i < args.Length && !args[i].StartsWith("--"); i++)
                {
                    sides.Add(args[i]);
                }

                // 既定は 1(直列)。全コアを既定にすると、--arena を2本並べたときや
                // 別の作業中に PC を取り合う。ms/戦 の意味も変わるので、並列は明示したときだけ。
                int jobsAt = Array.IndexOf(args, "--jobs");
                int jobs = jobsAt >= 0 ? ArgInt(args, jobsAt + 1, 1) : 1;

                if (sides.Count >= 2)
                {
                    Arena.Run(sides[0], sides[1], baseSeed, matches, Console.Out, jobs);
                }
                else
                {
                    Arena.RoundRobin(baseSeed, matches, Console.Out, jobs);
                }
                return;
            }

            // 1戦が画面でどういう形になるか(ターン数・深度の推移・演出の長さの見積り)。
            // 既定は Unity の Battle シーンと同じ相手(出荷 CPU)。戦数 1 ならターンごとの経過も出す。
            int shapeAt = Array.IndexOf(args, "--shape");
            if (shapeAt >= 0)
            {
                var shapeNames = new List<string>();
                for (int i = shapeAt + 1; i < args.Length && !args[i].StartsWith("--"); i++)
                {
                    shapeNames.Add(args[i]);
                }
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                Bench.MatchShapeBench.Run(
                    baseSeed, matches,
                    shapeNames.Count > 0 ? shapeNames[0] : "simple",
                    shapeNames.Count > 1 ? shapeNames[1] : CpuAgent.ShippingName,
                    Console.Out);
                return;
            }

            // 「潜った側はそのあと得をしているか」。踏破の印(片側だけが得る通貨)を
            // 足すべきかを議論する前に、現状の非対称を測るモード。
            int diveAt = Array.IndexOf(args, "--dive");
            if (diveAt >= 0)
            {
                var diveNames = new List<string>();
                for (int i = diveAt + 1; i < args.Length && !args[i].StartsWith("--"); i++)
                {
                    diveNames.Add(args[i]);
                }
                string divePlayer = diveNames.Count > 0 ? diveNames[0] : "pimc3";
                string diveEnemy = diveNames.Count > 1 ? diveNames[1] : divePlayer;

                Console.OutputEncoding = System.Text.Encoding.UTF8;
                Bench.DiveOutcomeBench.Run(
                    baseSeed, matches, divePlayer, diveEnemy, Console.Out);
                return;
            }

            // 深度別の集計を任意の CPU で取る。既定モードは BattleRunner = simple 固定なので、
            // 出荷候補で分布を見たいときはこちら。**勝率ではなく分布を見るモード**なので
            // 先後の入替はしない(それは --arena の役割)。
            int statsAt = Array.IndexOf(args, "--stats");
            if (statsAt >= 0)
            {
                var statsNames = new List<string>();
                for (int i = statsAt + 1; i < args.Length && !args[i].StartsWith("--"); i++)
                {
                    statsNames.Add(args[i]);
                }
                string statsPlayer = statsNames.Count > 0 ? statsNames[0] : "pimc3";
                string statsEnemy = statsNames.Count > 1 ? statsNames[1] : statsPlayer;

                var statsRunner = new AiMatchRunner(
                    CpuCatalog.Create(statsPlayer),
                    CpuCatalog.Create(statsEnemy),
                    logDirectory,
                    continueOnError);

                var statsResults = new List<MatchResult>();
                for (int i = 0; i < matches; i++)
                {
                    statsResults.Add(statsRunner.RunOne(baseSeed + i));
                }

                Console.OutputEncoding = System.Text.Encoding.UTF8;
                Console.WriteLine($"===== --stats {statsPlayer} vs {statsEnemy} =====");
                MatchSummary.Print(statsResults, Console.Out);
                Console.WriteLine();
                Console.WriteLine($"明細ログ: {logDirectory}");
                return;
            }

            var runner = new BattleRunner(logDirectory, continueOnError);

            var results = new List<MatchResult>();
            for (int i = 0; i < matches; i++)
            {
                results.Add(runner.RunOne(baseSeed + i));
            }

            MatchSummary.Print(results, Console.Out);
            Console.WriteLine();
            Console.WriteLine($"明細ログ: {logDirectory}");
        }

        private static int ArgInt(string[] args, int index, int fallback)
            => index < args.Length && int.TryParse(args[index], out var value)
                ? value
                : fallback;

        /// <summary>「--flag N」の N。無ければ fallback。</summary>
        private static int ArgAfter(string[] args, string flag, int fallback)
        {
            int at = Array.IndexOf(args, flag);
            return at >= 0 ? ArgInt(args, at + 1, fallback) : fallback;
        }

        private static string ArgString(string[] args, int index, string fallback)
            => index < args.Length && !args[index].StartsWith("--")
                ? args[index]
                : fallback;
    }
}
