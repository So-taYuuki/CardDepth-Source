using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction.DamageReaction;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Runtime.Cards.Effects.DealHp;

namespace BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing
{
    internal class HpChangeCalculator : IHpChangeCalculator
    {
        private readonly DepthRuleService _depthRule;
        private readonly HpChangeModifierApplier _damageModifierApplier;
        public HpChangeCalculator(DepthRuleService depthRule, HpChangeModifierApplier damageModifierApplier)
        {
            _depthRule = depthRule;
            _damageModifierApplier = damageModifierApplier;
        }

        public HpChangeCalculationResult Calculate(
            HpChangeCalculationContext calculationContext,
            HpChangeAmount damage)
        {
            var currentDamage = new HpChangeDetail(
                damage,
                calculationContext.Effect.ChangeKind);
            var processing = calculationContext.Effect.ChangeProcessing;

            // Raw は何も乗らない平坦値。深度もカードも通さず即確定
            if (processing == HpChangeProcessingKind.Raw)
            {
                return new HpChangeCalculationResult(
                    currentDamage, currentDamage, currentDamage, currentDamage,
                    new List<DamageReactionResult>());   // spawn 無し
            }
            
            var depthGenerateDamage = _depthRule.ApplyDamageModifier(currentDamage, calculationContext);
            currentDamage = depthGenerateDamage;

            var effectGenerateDamage = _damageModifierApplier.ApplyActiveEffects(currentDamage, calculationContext);
            currentDamage = effectGenerateDamage.FinalHpChange;
            
            var spawned = processing == HpChangeProcessingKind.Full
                ? effectGenerateDamage.SpawnedDamage
                : new List<DamageReactionResult>();

            return new HpChangeCalculationResult(
                new HpChangeDetail(damage, calculationContext.Effect.ChangeKind),
                currentDamage,
                depthGenerateDamage,
                effectGenerateDamage.FinalHpChange,
                spawned);
        }
    }
} 
