using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.TargetModifier;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.Rule.TargetNumber
{
    internal class TargetEffectModifierApplier
    {
        private readonly IActiveEffectsProvider _activeEffectsProvider;
        public TargetEffectModifierApplier(
            IActiveEffectsProvider activeEffectsProvider)
        {
            _activeEffectsProvider = activeEffectsProvider;
        }
        public TargetEffectModifyResult ApplyActiveEffects(
            TargetNumber baseTargetNumber,
            BattleState battleState)
        {
            var currentTargetNumber = baseTargetNumber;
            var activeEffectContext = new DefaultActiveEffectContext(
                battleState, EffectTrigger.TargetResolution);
            var effects = _activeEffectsProvider
                .GetApplicableEffects(battleState.ActiveEffectInstances, activeEffectContext);
            var consumedEffect = new List<ActiveEffectInstance>();
            var effectsSnapShots = effects.ToList();

            foreach ( var effect in effectsSnapShots)
            {
                foreach(var modifier in effect.ActiveEffectDefinition.Modifiers.OfType<ITargetEffectModifier>())
                {
                    var modifierResult = modifier.Modify(currentTargetNumber);
                    currentTargetNumber = modifierResult.AfterTargetNumber;

                    if (modifierResult.ShouldConsumeSource)
                    {
                        consumedEffect.Add(effect);
                    }
                }
                effect.NotifyApplied();
            }

            //残り適用回数が0のものを削除
            battleState.UpdateActiveEffect();

            return new TargetEffectModifyResult(
                baseTargetNumber,
                currentTargetNumber, 
                consumedEffect,
                !baseTargetNumber.Equals(currentTargetNumber));
        }
    }
}
