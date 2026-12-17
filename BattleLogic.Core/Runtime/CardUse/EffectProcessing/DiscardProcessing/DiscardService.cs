using System;
using System.Collections.Generic;
using System.IO.Pipes;
using System.Linq;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.CardUse.EffectApplyResult;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Rule.TargetNumber;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.Runtime.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Runtime.Cards.Effects.PostEffect;

namespace BattleLogic.Core.CardUse.EffectProcessing.DiscardProcessing
{
    internal class DiscardService : IDiscardService
    {
        public DiscardApplyResult Apply(
            DiscardEffectDefinition effect,
            EffectResolutionContext context,
            DiscardAnswer answer)
        {
            var targetSelectionService = new TargetSelectionService();
            ActorState target = effect.Target switch
            {
                ActorType.Self => targetSelectionService.SelfTarget(context.BattleActor, context.BattleState),
                ActorType.Opponent => targetSelectionService.OpponentTarget(context.BattleActor, context.BattleState),
                _ => throw new NotImplementedException()
            };

            var discardCards = new List<CardInstance>();
            var beforeTargetHand = target.HandOfCards.Count;
            var battleState = context.BattleState;
            foreach (var cardId in answer.Cards)
            {
                discardCards.Add(target.DiscardHandOfCards(cardId, battleState));
            }

            //全捨て処理
            if(effect.AmountSource == DiscardAmountSource.HandCount)
            {
                discardCards = target.DiscardAllHandOfCards(battleState);
            }

            var followUps = new List<EffectDefinition> { };
            var result = new DiscardApplyResult(
                discardCards,
                new DiscardAppliedEvent(
                    battleState.CurrentTurn,
                    context.BattleActor,
                    discardCards.Count,
                    beforeTargetHand,
                    target.HandOfCards.Count),
                    followUps);

            foreach (var e in effect.PostEffects)
            {
                followUps.Add(e.Create(result, battleState));
            }

            return new DiscardApplyResult(
                discardCards,
                new DiscardAppliedEvent(
                    battleState.CurrentTurn,
                    context.BattleActor,
                    discardCards.Count,
                    beforeTargetHand,
                    target.HandOfCards.Count),
                    followUps);
        }
    }
}