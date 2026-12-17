using System.Collections.Generic;
using BattleLogic.Core.CardUse.ValueObjects;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DamageModifier
{
    internal class MaxDamageModifier : IDamageEffectModifier
    {        
        private readonly HpChangeAmount _maxDamage;
        public HpChangeAmount MaxDamage => _maxDamage;
        public MaxDamageModifier(HpChangeAmount maxDamage)
        {
            _maxDamage = maxDamage;
        }
        public DamageModifierResult Modify(HpChangeDetail baseHpChange)
        {
            var finalDamage = _maxDamage;
            var damageModifierInfo = new AppliedDamageModifierInfo(
                sourceName: $"ActiveEffect: 最大{_maxDamage.Value}まで",
                modifierName: "MaxDamageModifier",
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
