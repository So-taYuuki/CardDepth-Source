using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Cards.Effects.ActiveEffect.EffectModifier.MarkModifier
{
    internal interface IMarkProtectionModifier : IEffectModifier
    {
        bool Protects(IMarkTake take);
    }
}
