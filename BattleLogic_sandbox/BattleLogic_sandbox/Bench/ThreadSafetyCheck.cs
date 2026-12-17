using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.Cards;
using BattleLogic.Core.CPU;
using BattleLogic.Core.Runtime.Battle.ForUnity;
using BattleLogic.Core.Runtime.Battle.ForUnity.EffectText;
using BattleLogic_sandbox.Runner;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;

namespace BattleLogic_sandbox.Bench
{
    /// <summary>
    /// **Core の static キャッシュを2本のスレッドから同時に触ったら壊れるか**の再現試験。
    ///
    /// Unity は CPU を別スレッドで回している(BattleDriver.StartCpu)。その理由に
    /// 「共有の static は読むだけ」とあるが、CardViewFactory.FactCache / TextCache と
    /// CardPotentialEstimator.Cache は素の Dictionary で、書き込みが入る(→ Runner/ArenaWorkers)。
    ///
    /// 確かめるのは3つ:
    ///   1. 書き込みは本当に入るか。どこで入るか(試合ごと / CPU の1手の中)
    ///   2. 2本以上のスレッドが同時に試合を回したら、落ちる / 黙って違う手になるか
    ///      (温まったキャッシュ = 普段の状態 / 空のキャッシュ = 起動直後の状態)
    ///   3. 終わった後のキャッシュの中身が正しいか(効果テキストを作り直して突き合わせる)
    ///
    /// ⚠ ここは .NET 9 の Dictionary。Unity(Mono / IL2CPP)の Dictionary とは壊れ方が違いうる。
    /// 「.NET で壊れる」は「Unity でも危ない」の根拠になるが、「.NET で壊れない」は安全の根拠にならない。
    /// ⚠ Unity で実際に重なるかは BattleDriver の呼び順で決まる(この試験の外)。ここは「重なったら」を見る。
    /// </summary>
    internal static class ThreadSafetyCheck
    {
        private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;

        public static void Run(
            int baseSeed, int matches, string playerCpu, string enemyCpu, int threads, int rounds, TextWriter output)
        {
            output.WriteLine($"---- static キャッシュの同時アクセス試験 / {playerCpu} vs {enemyCpu} / {matches} 戦 × {rounds} 回 / {threads} スレッド ----");
            output.WriteLine();

            MeasureWrites(baseSeed, enemyCpu, output);
            output.WriteLine();

            // 基準: 1本のスレッドで順に回した結果
            var reference = new string[matches];
            var watch = Stopwatch.StartNew();
            for (int i = 0; i < matches; i++) { reference[i] = PlayDigest(playerCpu, enemyCpu, baseSeed + i); }
            watch.Stop();
            output.WriteLine($"基準(1スレッド・順に) {matches} 戦 {watch.Elapsed.TotalSeconds:F1} 秒");
            int referenceCrashes = reference.Count(r => r.StartsWith("落ちた"));
            if (referenceCrashes > 0)
            {
                output.WriteLine($"  ⚠ 基準の時点で {referenceCrashes} 戦が落ちている。同時に回す前の問題");
            }
            output.WriteLine();

            int totalBroken = 0;
            totalBroken += Concurrent("温まったキャッシュ(普段の状態)", clearFirst: false,
                baseSeed, matches, playerCpu, enemyCpu, threads, rounds, reference, output);
            totalBroken += Concurrent("空のキャッシュ(起動直後の状態)", clearFirst: true,
                baseSeed, matches, playerCpu, enemyCpu, threads, rounds, reference, output);

            output.WriteLine();
            output.WriteLine(totalBroken == 0
                ? "結果: 同時に回しても、落ちた試合・手が変わった試合・壊れたキャッシュは 0(.NET 9 の上で。Unity での安全の根拠にはならない)"
                : $"結果: 同時に回すと壊れる({totalBroken} 件)。2本のスレッドが同時に Core を触る並びは避ける必要がある");
        }

        // ---- 1. 書き込みはどこで入るか ----

        private static void MeasureWrites(int seed, string enemyCpu, TextWriter output)
        {
            output.WriteLine("1. 書き込みはどこで入るか(キャッシュの件数の増え方)");

            // 温める(定義100枚ぶんが入る)
            PlayDigest("simple", enemyCpu, seed);
            var warm = Counts();
            output.WriteLine($"  温めた後          {Format(warm)}");

            // 新しい試合を作って最初の View を取る(Unity の画面のスレッドがやること)
            var facade = new BattleFacadeFactory().Create(
                new BattleStartRequest(SandboxEncounter.Id, "debug_skill001", (ulong)(seed + 1)));
            var start = (TurnStartResult)facade.BeginTurn();
            var view = facade.CreateView();
            var afterView = Counts();
            output.WriteLine($"  新しい試合の View {Format(afterView)}  ← 増分 {Diff(warm, afterView)}");

            // 相手の手番まで simple で進める
            var simple = CpuCatalog.Create("simple");
            var rebuilder = new ClonePositionRebuilder(facade);
            var request = start.BattleActionRequest;
            int guard = 0;
            while (view.CurrentActor != BattleActor.Enemy && guard++ < 10)
            {
                TurnLoop.Play(facade, request, r => simple.Play(new CpuTurnContext(r, facade.CreateView(), BattleActor.Player, rebuilder)));
                start = (TurnStartResult)facade.BeginTurn();
                request = start.BattleActionRequest;
                view = facade.CreateView();
            }
            var beforeThink = Counts();

            // 相手の CPU の1手(Unity では別スレッドで回るところ)
            var enemy = CpuCatalog.Create(enemyCpu);
            enemy.Play(new CpuTurnContext(request, view, BattleActor.Enemy, rebuilder));
            var afterThink = Counts();
            output.WriteLine($"  相手の CPU の1手  {Format(afterThink)}  ← 増分 {Diff(beforeThink, afterThink)}");

            // もう1戦まるごと
            PlayDigest("simple", enemyCpu, seed + 2);
            var afterGame = Counts();
            output.WriteLine($"  もう1戦まるごと   {Format(afterGame)}  ← 増分 {Diff(afterThink, afterGame)}");
        }

        // ---- 2. 同時に回す ----

        private static int Concurrent(
            string label, bool clearFirst,
            int baseSeed, int matches, string playerCpu, string enemyCpu, int threads, int rounds,
            string[] reference, TextWriter output)
        {
            output.WriteLine($"2. 同時に回す: {label}");
            int crashed = 0, diverged = 0, badCache = 0;
            var samples = new List<string>();

            for (int round = 0; round < rounds; round++)
            {
                if (clearFirst) { ClearCaches(); }

                var results = new string[matches];
                var watch = Stopwatch.StartNew();
                Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = threads },
                    i => results[i] = PlayDigest(playerCpu, enemyCpu, baseSeed + i));
                watch.Stop();

                int roundCrashed = 0, roundDiverged = 0;
                for (int i = 0; i < matches; i++)
                {
                    if (results[i] == reference[i]) { continue; }
                    if (results[i].StartsWith("落ちた")) { roundCrashed++; } else { roundDiverged++; }
                    if (samples.Count < 5) { samples.Add($"seed {baseSeed + i}: {Shorten(results[i])}"); }
                }

                var cacheProblems = AuditTextCache();
                int roundBad = cacheProblems.Count;
                foreach (var p in cacheProblems.Take(Math.Max(0, 5 - samples.Count))) { samples.Add(p); }

                output.WriteLine($"  {round + 1} 回目  落ちた {roundCrashed} / 手が変わった {roundDiverged} / 壊れたキャッシュ {roundBad}  ({watch.Elapsed.TotalSeconds:F1} 秒)");
                crashed += roundCrashed;
                diverged += roundDiverged;
                badCache += roundBad;
            }

            output.WriteLine($"  計    落ちた {crashed} / 手が変わった {diverged} / 壊れたキャッシュ {badCache}");
            foreach (var s in samples) { output.WriteLine($"    例: {s}"); }
            output.WriteLine();
            return crashed + diverged + badCache;
        }

        /// <summary>1戦を回して「決着 / ターン / 手の列」を1本の文字列にする。落ちたら「落ちた: …」。</summary>
        private static string PlayDigest(string playerCpu, string enemyCpu, int seed)
        {
            try
            {
                var runner = new AiMatchRunner(
                    CpuCatalog.Create(playerCpu), CpuCatalog.Create(enemyCpu),
                    logDirectory: null, continueOnError: true);
                var result = runner.RunOne(seed);
                if (!result.IsCompleted) { return $"落ちた: {result.Failure}"; }
                return $"{result.Result} T{result.Turn} " +
                       string.Join(" ", runner.LastHistory.Select(CloneEquivalenceBench.Digest));
            }
            catch (Exception e)
            {
                return $"落ちた: {e.GetType().Name}: {e.Message}";
            }
        }

        private static string Shorten(string s) => s.Length <= 140 ? s : s.Substring(0, 140) + "…";

        // ---- 3. キャッシュの中身 ----

        /// <summary>TextCache の全項目を、効果テキストを作り直して突き合わせる。食い違いを返す。</summary>
        private static List<string> AuditTextCache()
        {
            var problems = new List<string>();
            var builder = new EffectFactBuilder();
            try
            {
                var textCache = (IDictionary)Field(typeof(CardViewFactory), "TextCache");
                foreach (DictionaryEntry bySource in textCache)
                {
                    var source = (IEffectTextSource)bySource.Key;
                    var describer = new EffectDescriber(source);
                    foreach (DictionaryEntry entry in (IDictionary)bySource.Value!)
                    {
                        if (entry.Key == null) { problems.Add("キャッシュに null のキーがある"); continue; }
                        var definition = (CardDefinition)entry.Key;
                        string expected = describer.DescribeCard(builder.BuildCard(definition));
                        if (!Equals(entry.Value, expected))
                        {
                            problems.Add($"{definition.CardName} のテキストが違う");
                        }
                    }
                }
            }
            catch (Exception e)
            {
                problems.Add($"キャッシュを読めない: {e.GetType().Name}: {e.Message}");
            }
            return problems;
        }

        // ---- キャッシュに触る(private static をリフレクションで) ----

        private static object Field(Type type, string name)
            => type.GetField(name, StaticPrivate)?.GetValue(null)
               ?? throw new InvalidOperationException($"{type.Name}.{name} が見つからない(名前が変わった?)");

        private static void ClearCaches()
        {
            ((IDictionary)Field(typeof(CardViewFactory), "FactCache")).Clear();
            ((IDictionary)Field(typeof(CardViewFactory), "TextCache")).Clear();
            ((IDictionary)Field(typeof(CardPotentialEstimator), "Cache")).Clear();
        }

        private static (int Facts, int Texts, int Potentials) Counts()
        {
            var texts = (IDictionary)Field(typeof(CardViewFactory), "TextCache");
            int textCount = 0;
            foreach (DictionaryEntry e in texts) { textCount += ((IDictionary)e.Value!).Count; }
            return (
                ((IDictionary)Field(typeof(CardViewFactory), "FactCache")).Count,
                textCount,
                ((IDictionary)Field(typeof(CardPotentialEstimator), "Cache")).Count);
        }

        private static string Format((int Facts, int Texts, int Potentials) c)
            => $"IR {c.Facts,4} / テキスト {c.Texts,4} / 見積り {c.Potentials,4}";

        private static string Diff((int Facts, int Texts, int Potentials) a, (int Facts, int Texts, int Potentials) b)
            => $"IR +{b.Facts - a.Facts} / テキスト +{b.Texts - a.Texts} / 見積り +{b.Potentials - a.Potentials}";
    }
}
