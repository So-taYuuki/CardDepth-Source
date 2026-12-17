using System.Collections.Generic;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using BattleLogic.Core.Depth;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DamageModifier
{
    internal class DoubleDamageModifier : IDamageEffectModifier
    {
        public DamageModifierResult Modify(HpChangeDetail baseHpChange)
        {
            var finalDamage = baseHpChange.Damage.Multiply(2);
            var damageModifierInfo = new AppliedDamageModifierInfo(
                sourceName: $"ActiveEffect: 次の与ダメージ*2",
                modifierName: "DoubleDamageModifier",
                baseHpChange.Damage,
                finalDamage);
            bool shouldConsume = true;

            return new DamageModifierResult(
                baseHpChange,
                new HpChangeDetail(finalDamage, baseHpChange.Kind),
                new List<AppliedDamageModifierInfo> { damageModifierInfo },
                shouldConsume);
        }
    }
}
