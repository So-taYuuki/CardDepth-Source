using BattleLogic.Core.Rule.TargetNumber;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.TargetModifier
{
    internal class TargetModifierResult
    {
        public TargetNumber BaseTargetNumber { get; }
        public TargetNumber AfterTargetNumber { get; }
        public IReadOnlyList<AppliedTargetModifierInfo> AppliedTargetModifiers { get; }
        public bool ShouldConsumeSource { get; }

        public TargetModifierResult(
            TargetNumber baseTargetNumber,
            TargetNumber afterTargetNumber,
            IEnumerable<AppliedTargetModifierInfo> appliedTargetModifiers,
            bool shouldConsumeSource)
        {
            BaseTargetNumber = baseTargetNumber;
            AfterTargetNumber = afterTargetNumber;
            AppliedTargetModifiers = appliedTargetModifiers.ToList();
            ShouldConsumeSource = shouldConsumeSource;
        }
    }
}
