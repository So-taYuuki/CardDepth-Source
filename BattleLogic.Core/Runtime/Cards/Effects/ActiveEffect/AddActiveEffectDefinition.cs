using BattleLogic.Core.CardUse.EffectProcessing.ActiveEffectProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Cards.Effects.EffectCondition;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect
{
    internal class AddActiveEffectDefinition : EffectDefinition
    {
        public ActiveEffectDefinition ActiveEffectDefinition { get; }
        public AddActiveEffectDefinition(
            ActiveEffectDefinition activeEffectDefinition,
            IEnumerable<IEffectCondition> conditions) 
            : base(conditions)
        {
            ActiveEffectDefinition = activeEffectDefinition;
        }
    }
}
