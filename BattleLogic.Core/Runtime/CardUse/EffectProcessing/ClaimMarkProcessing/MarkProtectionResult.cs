using BattleLogic.Core.Cards.Effects.ActiveEffect;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BattleLogic.Core.Runtime.CardUse.EffectProcessing.ClaimMarkProcessing
{
    internal class MarkProtectionResult
    {
        public bool WasProtected { get; }
        public IReadOnlyList<ActiveEffectInstance> ActiveEffects { get; }
        public MarkProtectionResult(
            bool wasProtected,
            IEnumerable<ActiveEffectInstance> activeEffectInstances)
        {
            WasProtected = wasProtected;
            ActiveEffects = activeEffectInstances.ToList();
        }
    }
}
