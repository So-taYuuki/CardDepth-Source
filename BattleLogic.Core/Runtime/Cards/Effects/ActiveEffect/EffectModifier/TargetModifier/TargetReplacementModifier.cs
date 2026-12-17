using BattleLogic.Core.Rule.TargetNumber;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.TargetModifier
{
    internal class TargetReplacementModifier　: ITargetEffectModifier
    {
        private readonly TargetNumber _replacementValue;
        public TargetNumber ReplacementValue => _replacementValue;
        public TargetReplacementModifier(TargetNumber replacementValue)
        {
            _replacementValue = replacementValue;
        }

        public TargetModifierResult Modify(TargetNumber baseTarget)
        {
            var afterTarget = baseTarget.ChangeNumber(_replacementValue.Target);
            var targetModifierInfo = new AppliedTargetModifierInfo(
                sourceName: $"ターゲットを{ReplacementValue.Target}に変更",
                modifierName: $"TargetReplacementModifier",
                baseTarget,
                afterTarget);
            var shouldConsumeSource = true;

            return new TargetModifierResult(
                baseTarget,
                afterTarget,
                new List<AppliedTargetModifierInfo> { targetModifierInfo },
                shouldConsumeSource);
        }
    }
}
