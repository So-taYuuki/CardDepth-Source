using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using BattleLogic.Core.Cards.Effects.ActiveEffect;
namespace BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition
{
    internal class ActiveEffectsProvider : IActiveEffectsProvider
    {
        public IReadOnlyList<ActiveEffectInstance> GetApplicableEffects(
            IEnumerable<ActiveEffectInstance> activeEffects,
            ActiveEffectContext context)
        {
            return activeEffects
                .Where(activeEffect => IsApplicable(activeEffect, context))
                .OrderBy(activeEffect => activeEffect.ActiveEffectDefinition.ApplyOrder)
                .ToList();
        }
        private bool IsApplicable(
            ActiveEffectInstance instance,
            ActiveEffectContext context)
        {
            var def = instance.ActiveEffectDefinition;
            return def.Trigger == context.Trigger
                   && !instance.EffectLifetime.IsExpired
                   && def.Conditions.All(condition =>
                       condition.IsSatisfied(new ActiveEffectConditionContext(instance.Owner, context)));
        }
    }
}
