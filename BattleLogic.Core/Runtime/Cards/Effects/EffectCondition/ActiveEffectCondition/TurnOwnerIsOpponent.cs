using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Cards.Effects.EffectCondition.ActiveEffectCondition
{
    internal class TurnOwnerIsOpponent : IActiveEffectCondition
    {
        public bool IsSatisfied(in ActiveEffectConditionContext context)
        {
            return context.Trigger.BattleState.User != context.Owner;
        }
    }
}
