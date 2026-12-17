using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition
{
    internal class DefaultActiveEffectContext : ActiveEffectContext
    {
        public DefaultActiveEffectContext(
            BattleState battleState,
            EffectTrigger effectTrigger)
            : base(battleState, effectTrigger)
        {
        }
    }
}
