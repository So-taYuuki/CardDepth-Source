using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.EffectProcessing;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Cards.Effects.PostEffect
{
    internal interface PostProcessEffect
    {
        EffectDefinition Create(
            EffectResult effectResult, BattleState battle);
    }
}
