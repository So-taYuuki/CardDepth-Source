using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;

namespace BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition.Damage
{
    internal class CardDamageOnlyCondition : IActiveEffectCondition
    {
        public bool IsSatisfied(in ActiveEffectConditionContext context)
        {
            var damageContext = context.Trigger as DamageActiveEffectContext;
            if (damageContext == null)
            {
                return false;
            }

            return damageContext.Source == HpChangeSource.Card;
        }
    }
}
