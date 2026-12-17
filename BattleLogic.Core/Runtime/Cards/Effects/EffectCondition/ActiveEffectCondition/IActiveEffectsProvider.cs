using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using BattleLogic.Core.Cards.Effects.ActiveEffect;
namespace BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition
{
    internal interface IActiveEffectsProvider
    {
        public IReadOnlyList<ActiveEffectInstance> GetApplicableEffects(
            IEnumerable<ActiveEffectInstance> activeEffects,
            ActiveEffectContext context);
    }
}
