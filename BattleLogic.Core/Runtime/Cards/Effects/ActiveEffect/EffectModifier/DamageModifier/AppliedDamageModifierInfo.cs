using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DamageModifier
{
    internal class AppliedDamageModifierInfo
    {
        public string SourceName { get; }
        public string ModifierName { get; }
        public HpChangeAmount BeforeDamage { get; }
        public HpChangeAmount AfterDamage { get; }

        public AppliedDamageModifierInfo(
            string sourceName,
            string modifierName,
            HpChangeAmount beforeDamage,
            HpChangeAmount afterDamage)
        {
            SourceName = sourceName;
            ModifierName = modifierName;
            BeforeDamage = beforeDamage;
            AfterDamage = afterDamage;
        }
    }
}
