using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DamageModifier
{
    internal class DamageModifierResult
    {
        public HpChangeDetail BeforeHpChange { get; }
        public HpChangeDetail AfterHpChange { get; }
        public IReadOnlyList<AppliedDamageModifierInfo> AppliedDamageModifiers { get; }
        public bool  ShouldConsumeSource { get; }

        public DamageModifierResult(
            HpChangeDetail beforeHpChange, 
            HpChangeDetail afterHpChange, 
            IEnumerable<AppliedDamageModifierInfo> appliedDamageModifiers, 
            bool shouldConsumeSource)
        {
            BeforeHpChange = beforeHpChange;
            AfterHpChange = afterHpChange;
            AppliedDamageModifiers = appliedDamageModifiers.ToList();
            ShouldConsumeSource = shouldConsumeSource;
        }
    }
}
