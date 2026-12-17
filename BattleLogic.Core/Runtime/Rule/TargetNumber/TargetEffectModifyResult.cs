using BattleLogic.Core.Cards.Effects.ActiveEffect;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Rule.TargetNumber
{
    internal class TargetEffectModifyResult
    {
        public TargetNumber BaseTarget { get; }
        public TargetNumber FinalTarget { get; }
        public IReadOnlyList<ActiveEffectInstance> ActiveEffects { get; }
        public bool WasChanged { get; }

        public TargetEffectModifyResult(
            TargetNumber baseTarget,
            TargetNumber finalTarget,
            IEnumerable<ActiveEffectInstance> activeEffects,
            bool wasChanged)
        {
            BaseTarget = baseTarget;
            FinalTarget = finalTarget;
            ActiveEffects = activeEffects.ToList();
            WasChanged = wasChanged;
        }
    }
}
