using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.CardUse.EffectApplyResult;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.CardUse.EffectProcessing.ActiveEffectProcessing
{
    internal interface IAddActiveEffectService
    {
        public AddActiveEffectResult Apply(
            ActiveEffectDefinition activeEffectDefinition,
            EffectResolutionContext context);
    }
}
