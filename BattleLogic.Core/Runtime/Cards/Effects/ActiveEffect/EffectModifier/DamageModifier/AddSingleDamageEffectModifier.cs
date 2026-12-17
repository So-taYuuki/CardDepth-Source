using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DamageModifier
{
    internal class AddSingleDamageEffectModifier : IDamageEffectModifier
    {
        private HpChangeAmount _addDamageValue;
        public HpChangeAmount AddDamageValue => _addDamageValue;
        public AddSingleDamageEffectModifier(HpChangeAmount addDamageValue)
        {
            _addDamageValue = addDamageValue;
        }

        public DamageModifierResult Modify(HpChangeDetail baseHpChange)
        {
            var finalDamage = baseHpChange.Damage.Add(AddDamageValue.Value);
            var damageModifierInfo = new AppliedDamageModifierInfo(
                sourceName: $"ActiveEffect: 次の与ダメージ+{AddDamageValue.Value}",
                modifierName: "AddSingleDamageEffectModifier",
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
