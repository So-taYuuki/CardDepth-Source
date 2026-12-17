using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Cards.Effects.EffectCondition;

namespace BattleLogic.Core.Cards.Effects
{
    internal abstract class EffectDefinition 
    {
        public IReadOnlyList<IEffectCondition> Conditions { get; }

        public EffectDefinition(IEnumerable<IEffectCondition> conditions)
        {
            Conditions = conditions.ToList();
        }

    }
}
