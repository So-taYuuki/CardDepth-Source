using System;
using System.Collections.Generic;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.Turn.RequestAnswer;

namespace BattleLogic_sandbox.Runner
{
    /// <summary>
    /// 1ターンぶんの行動を投げ切って EndTurn まで進める。
    ///
    /// 1ターンに複数回行動できるようになったので、BeginTurn → SubmitAction → EndTurn の
    /// 3点セットが成立しなくなった。**ターンの切れ目を知っているのは結果の型だけ**なので、
    /// ContinueTurnResult の間は同じターンの続きとして投げ続ける。
    ///
    /// 判断点ごとに観測したいベンチは <paramref name="onActed"/> ではなく
    /// <paramref name="pick"/> の中で見ること(pick は行動する**前**に呼ばれる)。
    /// </summary>
    internal static class TurnLoop
    {
        /// <param name="request">BeginTurn が返した最初のリクエスト。</param>
        /// <param name="pick">そのリクエストに対する答えを返す。</param>
        /// <param name="onActed">1行動ぶんの結果。イベントを集計したいとき用。</param>
        /// <returns>EndTurn の結果。</returns>
        public static BattleFlowResult Play(
            BattleFacade facade,
            BattleActionRequest request,
            Func<BattleActionRequest, BattleActionResult> pick,
            Action<BattleFlowResult>? onActed = null)
        {
            while (true)
            {
                var acted = facade.SubmitAction(pick(request));
                onActed?.Invoke(acted);

                if (acted is not BattleFlowResult.ContinueTurnResult cont) { break; }
                request = cont.BattleActionRequest;
            }

            return facade.EndTurn();
        }

        /// <summary>
        /// 残りの行動を使わずにターンを閉じる。1手だけ打って結果を見たいとき用。
        /// ターン終了は合法手に必ず入っているので、通常は1回投げれば閉じる。
        /// </summary>
        public static BattleFlowResult Stop(BattleFacade facade, BattleFlowResult acted)
        {
            while (acted is BattleFlowResult.ContinueTurnResult cont)
            {
                var stop = EndTurnAnswer(cont.BattleActionRequest);
                if (stop == null) { break; }
                acted = facade.SubmitAction(stop);
            }

            return facade.EndTurn();
        }

        private static BattleActionResult? EndTurnAnswer(BattleActionRequest request)
        {
            foreach (var choice in request.BattleActionRequests)
            {
                if (choice is EndTurnActionChoice)
                {
                    return new BattleActionResult(
                        choice.ChoiceId, new List<ChoiceAnswer>());
                }
            }
            return null;
        }
    }
}
