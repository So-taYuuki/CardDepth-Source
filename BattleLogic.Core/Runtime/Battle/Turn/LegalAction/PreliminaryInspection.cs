using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Runtime.Cards.Effects.CardMoveEffect;
using System;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle.Turn.LegalAction
{
    internal class PreliminaryInspection
    {
        public PreliminaryInspectionResult Inspection(CardInstance card ,BattleState state)
        {
            foreach(var effect in card.CardDefinition.BaseEffects)
            {
                if(effect is DiscardEffectDefinition discardEffect 
                    && discardEffect.AmountSource == DiscardAmountSource.Definition)
                {
                    var isDis = new IsDiscard();
                    var discardResult = isDis.Judge(discardEffect, state);
                    if(!discardResult.IsJudge)
                    {
                        return discardResult;
                    }
                }
            }
            return new InspectionAllClean(true);
        }
    }
}
