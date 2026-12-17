using System.Collections.Generic;
using BattleLogic.Core.CardUse.ValueObjects;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DamageModifier
{
    internal class NullifyDamageModifier : IDamageEffectModifier
    {
        public DamageModifierResult Modify(HpChangeDetail baseHpChange)
        {
            var finalDamage = new HpChangeAmount(0);
            var damageModifierInfo = new AppliedDamageModifierInfo(
                "ActiveEffect: ダメージを0にする",
                "NullifyDamageModifier",
                baseHpChange.Damage,
                finalDamage);
            return new DamageModifierResult(
                baseHpChange,
                new HpChangeDetail(finalDamage, baseHpChange.Kind),
                new List<AppliedDamageModifierInfo> { damageModifierInfo },
                true);
        }
    }
}
