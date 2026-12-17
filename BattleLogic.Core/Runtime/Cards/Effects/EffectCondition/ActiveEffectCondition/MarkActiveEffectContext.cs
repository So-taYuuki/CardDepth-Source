using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.Runtime.Cards.Effects.ActiveEffect.EffectModifier.MarkModifier;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Cards.Effects.EffectCondition.ActiveEffectCondition
{
    internal class MarkActiveEffectContext : ActiveEffectContext
    {
        public IMarkTake MarkTake { get; }
        public MarkActiveEffectContext(
            BattleState battleState,
            EffectTrigger effectTrigger,
            IMarkTake markTake)
            : base(battleState, effectTrigger)
        {
            MarkTake = markTake;
        }
    }
}
