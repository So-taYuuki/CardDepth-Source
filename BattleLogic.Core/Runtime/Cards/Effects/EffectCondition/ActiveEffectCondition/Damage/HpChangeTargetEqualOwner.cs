using System;

namespace BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition.Damage
{
    internal class HpChangeTargetEqualOwner : IActiveEffectCondition
    {
        public bool IsSatisfied(in ActiveEffectConditionContext context)
        {
            if (context.Trigger is not DamageActiveEffectContext damage)
            {
                throw new InvalidOperationException();
            }

            return context.Owner == damage.TakenActor;
        }
    }
}