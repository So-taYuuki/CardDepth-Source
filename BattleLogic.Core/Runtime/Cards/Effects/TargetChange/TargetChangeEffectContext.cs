using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects.TargetChange
{
    internal class TargetChangeEffectContext
    {
        public BattleState BattleState { get; }
        public TargetChangeEffectDefinition TargetChangeEffectDefinition { get; }

        public TargetChangeEffectContext(
            BattleState battleState,
            TargetChangeEffectDefinition targetChangeEffectDefinition)
        {
            BattleState = battleState;
            TargetChangeEffectDefinition = targetChangeEffectDefinition;
        }
    }
}
