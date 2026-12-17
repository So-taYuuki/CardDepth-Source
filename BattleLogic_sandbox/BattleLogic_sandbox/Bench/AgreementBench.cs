using System;
using System.Collections.Generic;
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
    /// **同じ局面で、複数の CPU が同じ手を選ぶ割合**(一致率。2026-11-12)。
    ///
    /// 動機: 今のルールで pimc3 と pimc5 の勝率に差が見えない。勝率は「強さの差」しか見ないので、
    /// 「ほぼ同じ手を選んでいる」のか「違う手を選ぶが結果が同じくらい」なのかが分からない。
    ///
    /// 回し方: 対戦は先頭の CPU(driver)同士で進める。判断のたびに、並べた全部の CPU に
    /// 同じ request / view / facade を渡して手を聞き、2つずつ一致を数える。
    /// 候補が1つの判断は数えない。決定化の並びは局面から決まる(<c>Determinizer.SearchRandom</c>)ので、
    /// samples が同じなら同じ並びの上で比べている(samples 16 は 8 の並びを含む)。
    ///
    /// 出力の最後の `AGREE` 行は、seed 帯を分けて別プロセスで回したときに足し合わせるためのもの。
    /// </summary>
    internal static class AgreementBench
    {
        private const string PlayerSkillId = "debug_skill001";

        public static void Run(int baseSeed, int seeds, IReadOnlyList<string> cpus, TextWriter output)
        {
            if (cpus.Count < 2) { throw new ArgumentException("--agree には CPU を2つ以上渡す(先頭が対戦を進める)"); }
            int n = cpus.Count;
            output.WriteLine($"---- 一致率 / driver = {cpus[0]} 同士 / 遭遇 {SandboxEncounter.Id} / seed {baseSeed}〜{baseSeed + seeds - 1} ----");
            output.WriteLine("  並べた CPU: " + string.Join(" / ", cpus.Select((c, i) => $"[{i}] {c}")));

            var expander = new ActionExpander();
            // 区分: 0 = 全部 / 1 = ターンの1手目 / 2 = 2手目以降
            var same = new long[3, n, n];
            var total = new long[3];
            int single = 0;

            for (int s = 0; s < seeds; s++)
            {
                int seed = baseSeed + s;
                var facade = new BattleFacadeFactory().Create(new BattleStartRequest(SandboxEncounter.Id, PlayerSkillId, (ulong)seed));
                // 判断ごとに状態を持ち越さないよう、Player 用と Enemy 用を別々に作る(driver と同じ扱い)
                var agents = new[] { cpus.Select(CpuAgent.Create).ToArray(), cpus.Select(CpuAgent.Create).ToArray() };

                for (int guard = 0; guard < 400; guard++)
                {
                    var start = (TurnStartResult)facade.BeginTurn();
                    var view = facade.CreateView();
                    var request = start.BattleActionRequest;
                    int inTurn = 0;
                    bool finished = false;
                    while (true)
                    {
                        var side = agents[view.CurrentActor == BattleActor.Player ? 0 : 1];
                        var answers = new BattleActionResult[n];
                        for (int i = 0; i < n; i++) { answers[i] = side[i].Play(request, view, facade); }

                        if (expander.Expand(request.BattleActionRequests).Count < 2) { single++; }
                        else
                        {
                            var keys = answers.Select(Describe).ToArray();
                            int kind = inTurn == 0 ? 1 : 2;
                            total[0]++; total[kind]++;
                            for (int i = 0; i < n; i++)
                                for (int j = 0; j < n; j++)
                                    if (keys[i] == keys[j]) { same[0, i, j]++; same[kind, i, j]++; }
                        }
                        inTurn++;

                        var acted = facade.SubmitAction(answers[0]);
                        if (acted is BattleFinishedResult) { finished = true; break; }
                        if (!(acted is ContinueTurnResult cont)) { break; }
                        request = cont.BattleActionRequest;
                        view = facade.CreateView();
                    }
                    if (finished || facade.EndTurn() is BattleFinishedResult) { break; }
                }
                output.WriteLine($"  seed {seed} 済み(数えた判断 {total[0]})");
            }

            string[] kinds = { "全部", "ターンの1手目", "2手目以降" };
            for (int k = 0; k < 3; k++)
            {
                output.WriteLine();
                output.WriteLine($"  {kinds[k]}: 判断 {total[k]}" + (k == 0 ? $"(候補1つで外した {single})" : ""));
                for (int i = 0; i < n; i++)
                {
                    var cells = Enumerable.Range(0, n).Select(j => total[k] == 0 ? "   -  " : $"{100.0 * same[k, i, j] / total[k],5:F1}%");
                    output.WriteLine($"    [{i}] {string.Join("  ", cells)}  {cpus[i]}");
                }
            }

            // 足し合わせ用(kind, i, j, 一致数 / 判断数)
            var parts = new List<string>();
            for (int k = 0; k < 3; k++)
            {
                parts.Add($"T{k}={total[k]}");
                for (int i = 0; i < n; i++)
                    for (int j = i + 1; j < n; j++)
                        parts.Add($"S{k}_{i}_{j}={same[k, i, j]}");
            }
            output.WriteLine();
            output.WriteLine("AGREE " + string.Join(" ", parts));
        }

        /// <summary>手の同一性。捨てるカードは順序を問わない(集合で比べる)。</summary>
        private static string Describe(BattleActionResult answer)
            => answer.ChoiceId + ":" + string.Join(",", answer.ChoiceAnswers.Select(a =>
                a is DiscardAnswer d
                    ? "D" + d.RequestId + "[" + string.Join(" ", d.Cards.Select(c => c.ToString()).OrderBy(x => x, StringComparer.Ordinal)) + "]"
                    : a.ToString()));
    }
}
