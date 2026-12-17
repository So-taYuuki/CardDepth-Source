using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition
{
    internal abstract class ActiveEffectContext
    {
        public BattleState BattleState { get; }
        public EffectTrigger Trigger { get; }

        protected ActiveEffectContext(
            BattleState battleState, EffectTrigger trigger)
        {
            BattleState = battleState;
            Trigger = trigger;
        }
    }
}
