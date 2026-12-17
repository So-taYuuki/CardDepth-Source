using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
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
    /// 相手の CPU の1手が**どこに時間を使っているか**(2026-11-11)。
    ///
    /// 動機: WebGL はスレッドが無く、CPU の計算の間は画面が止まる。止まる時間を
    /// 「同じ手を選んだまま」縮められる所があるかを、先に内訳で見る。
    ///
    /// 回し方は Unity の `CpuThinkBench`(WebGL の思考時間の計測)と同じ:
    /// Player は合法手の先頭(simple)、Enemy が測る CPU。seed は baseSeed + i。
    /// 測るのは Enemy の `CpuAgent.Play` だけ。内訳は <see cref="CpuProfile"/>(葉の操作だけで二重に数えない)。
    /// 1戦目の前に1戦ぶん空回しする(JIT の分を外す)。
    ///
    /// 最後に、選んだ手の列の指紋(ハッシュ)を出す。**速くする変更の前後で同じ値なら、同じ手を選んでいる。**
    /// </summary>
    internal static class CpuProfileBench
    {
        private const string PlayerSkillId = "debug_skill001";

        /// <summary>Enemy の Play の間に確保したバイト数の合計(WebGL は GC が遅いので、確保の量も見る)</summary>
        private static long AllocatedBytes, MaxAllocatedBytes;

        public static void Run(int baseSeed, int matches, string cpuName, TextWriter output)
        {
            output.WriteLine($"---- CPU の1手の内訳 / Enemy = {cpuName} / Player = simple / 遭遇 {SandboxEncounter.Id} / seed {baseSeed}〜{baseSeed + matches - 1} ----");

            PlayMatch(baseSeed, cpuName, new List<double>(), out _);   // 空回し(JIT)

            CpuProfile.Reset();
            AllocatedBytes = 0; MaxAllocatedBytes = 0;
            CpuProfile.AllocatedBytes = GC.GetAllocatedBytesForCurrentThread;
            CpuProfile.Enabled = true;
            var times = new List<double>();
            ulong fingerprint = 1469598103934665603UL;
            try
            {
                for (int i = 0; i < matches; i++)
                {
                    PlayMatch(baseSeed + i, cpuName, times, out var picks);
                    foreach (var p in picks) { fingerprint = Mix(fingerprint, p); }
                }
            }
            finally { CpuProfile.Enabled = false; }

            if (times.Count == 0) { output.WriteLine("  Enemy の手が 0"); return; }
            var sorted = times.OrderBy(x => x).ToList();
            double total = times.Sum();
            output.WriteLine($"  Enemy の手 {times.Count} / 合計 {total:F0}ms / 平均 {times.Average():F1}ms / 中央 {sorted[sorted.Count / 2]:F1}ms / p90 {sorted[(int)(sorted.Count * 0.9)]:F1}ms / 最大 {sorted[sorted.Count - 1]:F1}ms");
            output.WriteLine($"  確保したメモリ: 1手あたり {AllocatedBytes / (double)times.Count / (1024 * 1024):F1}MB / 最大の1手 {MaxAllocatedBytes / (1024.0 * 1024):F0}MB");
            output.WriteLine();
            output.WriteLine("  操作          回数/手      ms/手    割合   1回あたり   確保/手   確保/回");

            double measured = 0;
            for (int op = 0; op < (int)CpuProfile.Op.Count; op++)
            {
                var o = (CpuProfile.Op)op;
                double ms = CpuProfile.Milliseconds(o);
                long calls = CpuProfile.CallCount(o);
                long bytes = CpuProfile.AllocatedBy(o);
                measured += ms;
                double per = calls > 0 ? ms * 1000.0 / calls : 0;   // µs
                output.WriteLine($"  {o,-12} {(double)calls / times.Count,9:F0} {ms / times.Count,10:F1} {ms / total * 100,6:F1}%  {per,8:F1}µs {bytes / (double)times.Count / (1024 * 1024),7:F1}MB {(calls > 0 ? bytes / (double)calls / 1024 : 0),7:F1}KB");
            }
            output.WriteLine($"  {"(探索の手間)",-10} {"",9} {(total - measured) / times.Count,10:F1} {(total - measured) / total * 100,6:F1}%");
            output.WriteLine();
            output.WriteLine($"  選んだ手の指紋: {fingerprint:X16}(速くする変更の前後で同じなら、同じ手を選んでいる)");

            // 確保の多い型(ランタイムの抜き取り。約 100KB ごとに1回、その時に確保した型を数える)
            // **1戦だけ**(抜き取りでも数が十分出る)。時間の計測とは別に回す
            using (var listener = new AllocationSampler())
            {
                PlayMatch(baseSeed, cpuName, new List<double>(), out _);
                output.WriteLine();
                output.WriteLine($"  確保の多い型(seed {baseSeed} の1戦・抜き取り {listener.Total} 回。割合は抜き取りの回数):");
                foreach (var kv in listener.ByType.OrderByDescending(kv => kv.Value).Take(15))
                {
                    output.WriteLine($"    {kv.Value * 100.0 / listener.Total,5:F1}%  {kv.Key}");
                }
            }

            // 一番重い SubmitAction の中を段ごとに(2026-11-12)。これも時間の計測とは別に回す
            SubmitSplitBench.Run(baseSeed, s => PlayMatch(s, cpuName, new List<double>(), out _), output);
        }

        /// <summary>GC の AllocationTick(約 100KB ごと)を型ごとに数える。sandbox だけで完結(Core は触らない)</summary>
        private sealed class AllocationSampler : System.Diagnostics.Tracing.EventListener
        {
            public readonly Dictionary<string, int> ByType = new Dictionary<string, int>();
            public int Total;

            protected override void OnEventSourceCreated(System.Diagnostics.Tracing.EventSource source)
            {
                if (source.Name == "Microsoft-Windows-DotNETRuntime")
                {
                    EnableEvents(source, System.Diagnostics.Tracing.EventLevel.Verbose, (System.Diagnostics.Tracing.EventKeywords)0x1);
                }
            }

            protected override void OnEventWritten(System.Diagnostics.Tracing.EventWrittenEventArgs e)
            {
                if (e.EventName == null || !e.EventName.StartsWith("GCAllocationTick")) { return; }
                if (e.PayloadNames == null || e.Payload == null) { return; }
                int at = e.PayloadNames.IndexOf("TypeName");
                string type = at >= 0 ? e.Payload[at] as string ?? "?" : "?";
                lock (ByType)
                {
                    ByType[type] = ByType.TryGetValue(type, out int n) ? n + 1 : 1;
                    Total++;
                }
            }
        }

        private static void PlayMatch(int seed, string cpuName, List<double> times, out List<string> picks)
        {
            picks = new List<string>();
            var facade = new BattleFacadeFactory().Create(
                new BattleStartRequest(SandboxEncounter.Id, PlayerSkillId, (ulong)seed));
            var player = CpuAgent.Create("simple");
            var enemy = CpuAgent.Create(cpuName);

            for (int guard = 0; guard < 400; guard++)
            {
                var start = (TurnStartResult)facade.BeginTurn();
                var view = facade.CreateView();
                var request = start.BattleActionRequest;
                while (true)
                {
                    BattleActionResult answer;
                    if (view.CurrentActor == BattleActor.Player)
                    {
                        answer = player.Play(request, view, facade);
                    }
                    else
                    {
                        long allocBefore = GC.GetAllocatedBytesForCurrentThread();
                        var sw = Stopwatch.StartNew();
                        answer = enemy.Play(request, view, facade);
                        times.Add(sw.Elapsed.TotalMilliseconds);
                        long allocated = GC.GetAllocatedBytesForCurrentThread() - allocBefore; AllocatedBytes += allocated; if (allocated > MaxAllocatedBytes) { MaxAllocatedBytes = allocated; }
                        picks.Add(Describe(answer));
                    }

                    var acted = facade.SubmitAction(answer);
                    if (!(acted is ContinueTurnResult cont)) { break; }
                    request = cont.BattleActionRequest;
                    view = facade.CreateView();
                }

                if (facade.EndTurn() is BattleFinishedResult) { return; }
            }
        }

        /// <summary>手を文字列にする(指紋用)。選んだ選択肢と、入力の答えの中身</summary>
        private static string Describe(BattleActionResult answer)
            => answer.ChoiceId + ":" + string.Join(",", answer.ChoiceAnswers.Select(a =>
                a is DiscardAnswer d ? "D" + d.RequestId + "[" + string.Join(" ", d.Cards) + "]" : a.ToString()));

        /// <summary>文字列の FNV-1a。string.GetHashCode はプロセスごとに変わるので使わない</summary>
        private static ulong Mix(ulong hash, string text)
        {
            foreach (char c in text) { hash = (hash ^ c) * 1099511628211UL; }
            return (hash ^ '|') * 1099511628211UL;
        }
    }
}
