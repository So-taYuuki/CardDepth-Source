using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.Turn;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects.PlayerChoice;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// 合法手の先頭を返すだけの CPU。**ベースラインとして残す**(強さの比較対象が要る)。
    /// 既存の呼び出し口(BattleRunner / BattleFacadeFactory)のために
    /// Play(request, view) のシグネチャは変えない。ICpuActionSelector は上に足しただけ。
    /// </summary>
    internal class SimpleCpuActionSelector : ICpuActionSelector
    {
        public string Name => "simple";

        public BattleActionResult Play(CpuTurnContext context)
            => Play(context.Request, context.View);

        public BattleActionResult Play(
            BattleActionRequest request,
            BattleView battleView)
        {
            var choiceAnswer = new List<ChoiceAnswer> { };
            var firstAction = request.BattleActionRequests.First();

            var hand = firstAction.Actor switch
            {
                BattleActor.Player => battleView.PlayerHand,
                BattleActor.Enemy => battleView.EnemyHand,
                _ => throw new NotImplementedException()
            }; 

            if(firstAction is PlayCardActionChoice playCardAction)
            {
                foreach (var r in playCardAction.Requests)
                {
                    if(r is DiscardRequest discardRequest)
                    {
                        var discardCards = 
                            discardRequest.Candidates.Take(discardRequest.Count);
                        choiceAnswer.Add(
                            new DiscardAnswer(
                                r.Id,
                                discardCards.ToList()));
                    }
                    if(r is DepthDirectionRequest)
                    {
                        choiceAnswer.Add(
                            new DepthDirectionAnswer(
                                r.Id,
                                DepthDirection.Dive));
                    }
                }
            }

            return new BattleActionResult(
                firstAction.ChoiceId,
                choiceAnswer );
        }
    }
}
