using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.Turn;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.CardUse;
using BattleLogic.Core.CPU;
using BattleLogic.Core.Runtime.Battle.Turn.LegalAction;

namespace BattleLogic_sandbox.Bench
{
    /// <summary>
    /// 探索の中の <c>BattleFacade.SubmitAction</c> の内訳(2026-11-12)。<c>--cpu-profile</c> の最後に回す。
    ///
    /// 動機: SubmitAction が CPU の1手の時間の 69%・確保の 73%(11-11)。どこを直せば効くかを、
    /// **Core を変えずに**数字で見る。
    ///
    /// やり方:
    /// 1. 探索が打つ直前の局面と答えを、<see cref="CpuProfile.SubmitObserver"/> で <see cref="SampleEvery"/> 回に1回抜き取る(複製して持つ)
    /// 2. 抜き取った局面ごとに、複製を2つ作る
    ///    - 片方で SubmitAction をそのまま打つ(全体)
    ///    - もう片方で <c>TurnFlow.SubmitAction</c> の中身を**同じ順で1段ずつ**呼んで、段ごとに測る
    ///      (答えの照合 → 行動の実行 → 勝敗 → 次の合法手の組み立て)
    ///      11-13 に本人が ① を入れた: 照合は BeginTurn / 前の SubmitAction が作って <c>BattleState.CurrentAction</c> に置いた合法手を使い、
    ///      SubmitAction の頭の組み立て(照合用)は無くなった。写しもそれに合わせた
    /// 3. 段の合計と全体が揃っていれば、再現が正しい
    ///
    /// Core の内部の型・private の欄は sandbox から見える(InternalsVisibleTo + リフレクション)。**Core のコードは1行も変えない。**
    /// ⚠ TurnFlow.SubmitAction の中身を写しているので、あちらが変わったらここも合わせる(段の合計と全体がずれたら合図)。
    /// </summary>
    internal static class SubmitSplitBench
    {
        private const int SampleEvery = 40;

        private enum Part { Validate, Execute, Judge, ProvideNext, Establishment, Count }

        private static readonly string[] Labels =
        {
            "答えの照合(FindSelectedAction)",
            "行動の実行(ExecuteAction)",
            "勝敗の判定(WinJudge)",
            "次の合法手の組み立て",
            "(参考)成立の判定(打つ前の手札の全部)",
        };

        public static void Run(int seed, Action<int> playOneMatch, TextWriter output)
        {
            var samples = new List<(BattleFacade Facade, BattleActionResult Action)>();
            int seen = 0;
            CpuProfile.SubmitObserver = (facade, action) =>
            {
                if (seen++ % SampleEvery == 0) { samples.Add((facade.CloneForSearch(), action)); }
            };
            CpuProfile.Enabled = true;
            try { playOneMatch(seed); }
            finally { CpuProfile.Enabled = false; CpuProfile.SubmitObserver = null; }

            var turnFlowField = typeof(BattleFacade).GetField("_turnFlow", BindingFlags.Instance | BindingFlags.NonPublic)!;
            const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
            var anyFlow = (TurnFlow)turnFlowField.GetValue(samples[0].Facade)!;
            var provider = (LegalActionProvider)typeof(TurnFlow).GetField("_legalActionProvider", F)!.GetValue(anyFlow)!;
            var turnService = (TurnService)typeof(TurnFlow).GetField("_turnService", F)!.GetValue(anyFlow)!;
            var winJudge = (WinJudge)typeof(TurnFlow).GetField("_winJudge", F)!.GetValue(anyFlow)!;
            var establishment = (EstablishmentDefault)typeof(LegalActionProvider).GetField("_establishment", F)!.GetValue(provider)!;
            var find = (Func<BattleActionResult, LegalActionProvideResult, BattleAction>)Delegate.CreateDelegate(
                typeof(Func<BattleActionResult, LegalActionProvideResult, BattleAction>), anyFlow,
                typeof(TurnFlow).GetMethod("FindSelectedAction", F)!);

            // 2周回して2周目だけ数える(1周目で JIT とキャッシュを温める)
            var ticks = new long[(int)Part.Count];
            var bytes = new long[(int)Part.Count];
            var calls = new long[(int)Part.Count];
            long wholeTicks = 0, wholeBytes = 0, cloneTicks = 0;
            int used = 0, skipped = 0, playCards = 0, skills = 0, endTurns = 0, continued = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                bool count = pass == 1;
                foreach (var (sample, action) in samples)
                {
                    long c0 = Stopwatch.GetTimestamp();
                    var whole = sample.CloneForSearch();
                    var split = sample.CloneForSearch();
                    if (count) { cloneTicks += Stopwatch.GetTimestamp() - c0; }

                    long b0 = GC.GetAllocatedBytesForCurrentThread();
                    long t0 = Stopwatch.GetTimestamp();
                    try { whole.SubmitAction(action); }
                    catch (InvalidOperationException) { if (count) { skipped++; } continue; }   // 探索は不正な答えを try で捨てている
                    long wt = Stopwatch.GetTimestamp() - t0, wb = GC.GetAllocatedBytesForCurrentThread() - b0;

                    var state = split.State;
                    var actor = state.UserState();
                    var local = new long[(int)Part.Count];
                    var localBytes = new long[(int)Part.Count];
                    var localCalls = new long[(int)Part.Count];

                    // 成立の判定だけ(Provide の中で手札の全部に対して呼ばれている分)。状態は変えない
                    Measure(Part.Establishment, local, localBytes, localCalls, () =>
                    {
                        foreach (var card in actor.HandOfCards) { establishment.IsEstablishment(state, card); }
                    });

                    var legal = state.CurrentAction;   // ① 以降: 前の組み立てを使い回す
                    BattleAction selected = null!;
                    Measure(Part.Validate, local, localBytes, localCalls, () => selected = find(action, legal));
                    Measure(Part.Execute, local, localBytes, localCalls, () => turnService.ExecuteAction(state, selected));
                    BattleResultType judge = default;
                    Measure(Part.Judge, local, localBytes, localCalls, () => judge = winJudge.Judge(state));
                    bool goesOn = judge != BattleResultType.EnemyWin && judge != BattleResultType.PlayerWin
                        && judge != BattleResultType.Draw && !(selected is EndTurnAction);
                    if (goesOn)
                    {
                        if (selected is PlayCardAction) { state.ReduceActionCount(); }
                        Measure(Part.ProvideNext, local, localBytes, localCalls, () => state.SetLegalActionResult(provider.Provide(actor, state)));
                    }

                    if (!count) { continue; }
                    used++;
                    wholeTicks += wt; wholeBytes += wb;
                    for (int i = 0; i < local.Length; i++) { ticks[i] += local[i]; bytes[i] += localBytes[i]; calls[i] += localCalls[i]; }
                    if (selected is PlayCardAction) { playCards++; } else if (selected is EndTurnAction) { endTurns++; } else { skills++; }
                    if (goesOn) { continued++; }
                }
            }

            double us(long t) => t * 1_000_000.0 / Stopwatch.Frequency;
            double wholeUs = us(wholeTicks) / used;
            output.WriteLine();
            output.WriteLine($"  SubmitAction の中の内訳(seed {seed} の1戦・探索の行動を {SampleEvery} 回に1回抜き取り {used} 回・不正な答え {skipped} 回は除外)");
            output.WriteLine($"    抜き取った行動: カード {playCards} / スキル {skills} / ターン終了 {endTurns}。ターンが続いた(次の合法手を作った) {continued}");
            output.WriteLine($"    全体(そのまま打った): 1回 {wholeUs:F1}µs / {wholeBytes / (double)used / 1024:F1}KB");
            output.WriteLine();
            output.WriteLine("    段                                  µs/回    割合    KB/回   割合");
            double sumUs = 0, sumKb = 0;
            for (int i = 0; i < (int)Part.Count; i++)
            {
                double u = us(ticks[i]) / used, kb = bytes[i] / (double)used / 1024;
                bool inner = (Part)i == Part.Establishment;   // 組み立ての内側で呼ばれる分の目安なので合計に入れない
                if (!inner) { sumUs += u; sumKb += kb; }
                output.WriteLine($"    {Labels[i],-30} {u,8:F1} {u / wholeUs * 100,6:F1}% {kb,8:F1} {kb / (wholeBytes / (double)used / 1024) * 100,5:F1}%");
            }
            output.WriteLine($"    {"段の合計(成立の判定は除く)",-28} {sumUs,8:F1} {sumUs / wholeUs * 100,6:F1}% {sumKb,8:F1}");
            output.WriteLine($"    (参考)複製2つ: 1回 {us(cloneTicks) / used:F1}µs。段の合計が全体と大きくずれたら、TurnFlow.SubmitAction の写しが古い合図");
        }

        private static void Measure(Part part, long[] ticks, long[] bytes, long[] calls, Action body)
        {
            long b0 = GC.GetAllocatedBytesForCurrentThread();
            long t0 = Stopwatch.GetTimestamp();
            body();
            ticks[(int)part] += Stopwatch.GetTimestamp() - t0;
            bytes[(int)part] += GC.GetAllocatedBytesForCurrentThread() - b0;
            calls[(int)part]++;
        }
    }
}
