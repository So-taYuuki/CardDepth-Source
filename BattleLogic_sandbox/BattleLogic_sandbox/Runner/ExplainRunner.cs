using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.CPU;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;

namespace BattleLogic_sandbox.Runner
{
    /// <summary>
    /// 1戦を回して、CPU が各ターンに何を何点で比べたかを出す。
    /// 「強くならない」ときに最初に見る場所。勝率だけ見ていても原因は分からない。
    ///
    /// 同時に「重みを変えたら本当に手が変わるのか」も数える(分岐した判断点の数)。
    /// ここが 0 なら、重みをいくらいじっても勝率は動かない。
    /// </summary>
    internal static class ExplainRunner
    {
        private static string EncounterId => SandboxEncounter.Id;
        private const string PlayerSkillId = "debug_skill001";

        public static void Run(
            string cpuName, string? compareName, int seed, TextWriter output, int maxTurns)
        {
            var startRequest = new BattleStartRequest(EncounterId, PlayerSkillId, (ulong)seed);
            var facade = new BattleFacadeFactory().Create(startRequest);

            var main = CpuCatalog.Create(cpuName, explain: true);
            var other = compareName == null ? null : CpuCatalog.Create(compareName, explain: true);
            var opponent = new SimpleCpuActionSelector();

            var history = new List<BattleActionResult>();
            var rebuilder = new ClonePositionRebuilder(facade);

            output.WriteLine($"===== seed={seed} / Player={cpuName} vs Enemy=simple =====");
            if (other != null)
            {
                output.WriteLine($"      ({compareName} と手が割れた回数も数える)");
            }
            output.WriteLine();

            int diverged = 0, compared = 0;

            while (true)
            {
                var start = (TurnStartResult)facade.BeginTurn();
                var view = facade.CreateView();
                var me = view.CurrentActor;

                var request = start.BattleActionRequest;
                while (true)
                {
                    var ctx = new CpuTurnContext(request, view, me, rebuilder);

                    BattleActionResult answer;
                    if (me == BattleActor.Player)
                    {
                        answer = main.Play(ctx);

                        if (view.Turn <= maxTurns)
                        {
                            Dump(output, view, main, answer);
                        }

                        if (other != null)
                        {
                            var alt = other.Play(ctx);
                            compared++;
                            if (!Same(alt, answer)) { diverged++; }
                        }
                    }
                    else
                    {
                        answer = opponent.Play(ctx);
                    }

                    history.Add(answer);
                    var acted = facade.SubmitAction(answer);

                    if (acted is not ContinueTurnResult cont) { break; }
                    request = cont.BattleActionRequest;
                    view = facade.CreateView();
                }

                var end = facade.EndTurn();
                if (end is BattleFinishedResult finished)
                {
                    var last = facade.CreateView();
                    output.WriteLine($"--- 決着: {finished.Winner} / {view.Turn}ターン "
                                   + $"/ PlayerHp {last.PlayerHp} EnemyHp {last.EnemyHp}");
                    if (other != null)
                    {
                        output.WriteLine($"--- {cpuName} と {compareName} で手が割れたのは "
                                       + $"{diverged} / {compared} 判断点 "
                                       + $"({(compared == 0 ? 0 : 100.0 * diverged / compared):F1}%)");
                    }
                    return;
                }
            }
        }

        private static void Dump(
            TextWriter output, BattleView view,
            ICpuActionSelector cpu, BattleActionResult chosen)
        {
            if (!(cpu is LookaheadCpuActionSelector look)) { return; }
            var scores = look.LastScores;
            if (scores.Count == 0) { return; }

            output.WriteLine($"[T{view.Turn}] 深度{view.Depth} 目標{view.CurrentTarget} "
                           + $"場{view.FieldTopNumber} 自HP{view.PlayerHp} 敵HP{view.EnemyHp} "
                           + $"手札{view.PlayerHand.Count}枚 / 候補{scores.Count}件");

            foreach (var s in scores.OrderByDescending(s => s.Value).Take(5))
            {
                bool isChosen = Same(s.Action, chosen);
                var reasons = s.RatedReason.Reasons.Count == 0
                    ? "(理由なし)"
                    : string.Join(", ", s.RatedReason.Reasons);
                output.WriteLine($"   {(isChosen ? "→" : " ")} choice{s.Action.ChoiceId,-3} "
                               + $"{s.Value,7} : {reasons}");
            }
            output.WriteLine();
        }

        private static bool Same(BattleActionResult a, BattleActionResult b)
        {
            if (a.ChoiceId != b.ChoiceId) { return false; }
            if (a.ChoiceAnswers.Count != b.ChoiceAnswers.Count) { return false; }
            for (int i = 0; i < a.ChoiceAnswers.Count; i++)
            {
                if (!Equals(a.ChoiceAnswers[i], b.ChoiceAnswers[i])) { return false; }
            }
            return true;
        }
    }
}
