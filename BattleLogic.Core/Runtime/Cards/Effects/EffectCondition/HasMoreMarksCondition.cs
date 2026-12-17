using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.CardUse.EffectProcessing;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Cards.Effects.EffectCondition
{
    internal class HasMoreMarksCondition : IEffectCondition
    {
        public bool IsSatisfied(EffectResolutionContext ctx)
        {
            return ctx.BattleState.GetMarkDifferenceFromOwner() > 0 ?
                true : false;
        }
    }
}
