using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.CardUse.EffectApplyResult;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Rule.TargetNumber;
using BattleLogic.Core.Runtime.Cards.Effects;
using System;
using System.Collections.Generic;
using System.Linq;
namespace BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing
{
    internal class DrawService : IDrawService
    {
        private readonly IDrawCalculator _drawCalculator;

        public DrawService(IDrawCalculator drawCalculator)
        {
            _drawCalculator = drawCalculator;
        }

        public DrawApplyResult Apply(
            DrawEffectDefinition effect, 
            EncounterDefinition encounterDefinition,
            EffectResolutionContext context)
        {
            var targetSelectionService = new TargetSelectionService();
            ActorState target = effect.Target switch
            {
                ActorType.Self => targetSelectionService.SelfTarget(context.BattleActor, context.BattleState),
                ActorType.Opponent => targetSelectionService.OpponentTarget(context.BattleActor, context.BattleState),
                _ => throw new NotImplementedException()
            };

            var Context = new DrawCalculationContext(
                context,
                effect,
                target);

            DrawCalculationResult calculationResult = _drawCalculator.Calculate(
                Context);

            var drawnCards = new List<CardInstance>();
            var overFlowedCards = new List<CardInstance>();
            var beforeTargetHand = target.HandOfCards.Count;
            var battleState = context.BattleState;
            
            //ドロー実処理
            for (int i = 0; i < calculationResult.FinalDrawCount.DrawValue; i++)
            {
                //山札0処理
                if(battleState.DeckState.Count == 0)
                {
                    //場のカードを山札に回復
                    var recoverCards = battleState.FieldCards.ReturnDeck();
                    if(recoverCards.Count > 0)
                    {
                        battleState.DeckState.RefillAndShuffle(recoverCards, battleState.BattleContext);
                    }
                    //処理後も山札が0の場合の例外処理
                    if(battleState.DeckState.Count == 0)
                    {
                        break;
                    }   
                }

                CardInstance AddCard = battleState.DeckState.DrawTop();

                //手札上限処理
                if(target.HandOfCards.Count >= encounterDefinition.HandLimit.Value) 
                {
                    battleState.FieldCards.AddBottomFiledCards(AddCard);
                    overFlowedCards.Add(AddCard);
                }
                else
                {
                    target.AddHandOfCards(AddCard);
                }

                drawnCards.Add(AddCard);
            }

            var followUps = new List<EffectDefinition>();
            var result = new DrawApplyResult(
                Context, 
                drawnCards, 
                overFlowedCards,
                calculationResult,
                new DrawAppliedEvent(
                    battleState.CurrentTurn,
                    context.BattleActor,
                    drawnCards.Count,
                    overFlowedCards.Count,
                    beforeTargetHand,
                    target.HandOfCards.Count),
                followUps);

            foreach (var e in effect.PostEffects)
            {
                followUps.Add(e.Create(result, battleState));
            }

            return new DrawApplyResult(
                Context,
                drawnCards,
                overFlowedCards,
                calculationResult,
                new DrawAppliedEvent(
                    battleState.CurrentTurn,
                    context.BattleActor,
                    drawnCards.Count,
                    overFlowedCards.Count,
                    beforeTargetHand,
                    target.HandOfCards.Count),
                followUps);
        }
    }
}
