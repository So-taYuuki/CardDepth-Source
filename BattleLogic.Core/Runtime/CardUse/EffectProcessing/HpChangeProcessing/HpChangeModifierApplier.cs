using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DamageModifier;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction.DamageReaction;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition.Damage;
namespace BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing
{
    internal class HpChangeModifierApplier
    {
        private readonly IActiveEffectsProvider _activeEffectProvider;
        public HpChangeModifierApplier(IActiveEffectsProvider activeEffectProvider)
        {
            _activeEffectProvider = activeEffectProvider;
        }

        public HpChangeCalculationModifyResult ApplyActiveEffects(
            HpChangeDetail baseHpChange,
            HpChangeCalculationContext calculationContext)
        {
            var currentDamage = baseHpChange;
            var activeEffectContext = new DamageActiveEffectContext(
                calculationContext.Context.BattleState, 
                EffectTrigger.DamageCalculation, 
                calculationContext.Effect.HpChangeSource,
                calculationContext.Target.Definition.Name);
            var effects = _activeEffectProvider
                .GetApplicableEffects(calculationContext.Context.BattleState.ActiveEffectInstances, activeEffectContext);
            var consumedEffect = new List<ActiveEffectInstance>();
            var spawnedDamages = new List<DamageReactionResult>(); 

            foreach ( var effect in effects)
            {
                if(!effect.IsTriggerableCountable(calculationContext.Context.BattleState))
                {
                    continue;
                }

                // この効果自身の modifier を適用する「直前」の値で reaction を組む。
                // 先に走った低 ApplyOrder の修飾は乗り、自分の Nullify は乗らない
                var ctx = new DamageReactionContext(calculationContext.Context.BattleState,
                    effect.Owner,
                    baseHpChange,
                    currentDamage);

                foreach (var reaction in effect.ActiveEffectDefinition.Reactions.OfType<IDamageReaction>())
                {
                    spawnedDamages.AddRange(reaction.React(ctx));
                }

                foreach (var modifier in effect.ActiveEffectDefinition.Modifiers.OfType<IDamageEffectModifier>())
                {
                    var modifierResult = modifier.Modify(currentDamage);
                    currentDamage = modifierResult.AfterHpChange;

                    if (modifierResult.ShouldConsumeSource)
                    {
                        consumedEffect.Add(effect);
                    }
                }
            }
            
            return new HpChangeCalculationModifyResult(
                baseHpChange,
                currentDamage,
                consumedEffect,
                !baseHpChange.Equals(currentDamage),
                spawnedDamages);
        }
    }
}
