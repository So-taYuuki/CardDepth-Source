using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Cards.Effects.ActiveEffect.EffectModifier.MarkModifier
{
    internal class ClaimOnlyMarkProtection : IMarkProtectionModifier
    {
        public bool Protects(IMarkTake take) => take is ClaimMarkTake;
    }
}
