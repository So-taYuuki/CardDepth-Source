using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition.Damage;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Cards.Effects.EffectCondition.ActiveEffectCondition.Damage
{
    internal class HpChangeTargetEqualOpponent : IActiveEffectCondition
    {
        public bool IsSatisfied(in ActiveEffectConditionContext context)
        {
            if(context.Trigger is not DamageActiveEffectContext damage)
            {
                throw new InvalidOperationException();
            }

            var targetByOwner = context.Owner switch
            {
                BattleActor.Player => BattleActor.Enemy,
                BattleActor.Enemy => BattleActor.Player,
                _ => context.Owner
            };
            return targetByOwner == damage.TakenActor;
        }
    }
}
