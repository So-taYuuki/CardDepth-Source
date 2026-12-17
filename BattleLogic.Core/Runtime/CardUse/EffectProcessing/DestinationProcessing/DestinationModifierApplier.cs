using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DestinationModifier;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.Cards.Effects.TargetChange;
using System.Collections.Generic;
using System.Linq;
namespace BattleLogic.Core.CardUse.EffectProcessing.DestinationProcessing
{
    internal class DestinationModifierApplier
    {
        private readonly IActiveEffectsProvider _activeEffectsProvider;

        public DestinationModifierApplier(IActiveEffectsProvider activeEffectsProvider)
        {
            _activeEffectsProvider = activeEffectsProvider;
        }

        public DestinationCalculationModifyResult ApplyActiveEffects(
            CardDestination baseDestination,
            EffectResolutionContext context)
        {
            var currentPlace = baseDestination;
            var activeEffectContext = new DestinationActiveEffectContext(
                context.BattleState,
                EffectTrigger.DestinationResolution);
            var activeEffects = _activeEffectsProvider
                .GetApplicableEffects(context.BattleState.ActiveEffectInstances,
                    activeEffectContext);
            var consumedEffects = new List<ActiveEffectInstance>();

            foreach (var effect in activeEffects)
            {
                if(!effect.IsTriggerableCountable(context.BattleState)){continue;}

                foreach (var modifier in effect.ActiveEffectDefinition.Modifiers.OfType<IDestinationModifier>())
                {
                    var modifierResult = modifier.Modify(currentPlace);
                    currentPlace = modifierResult.FinalPlace;
                    if (modifierResult.ShouldConsumeSource)
                    {
                        consumedEffects.Add(effect);
                    }
                }
                effect.NotifyApplied();
            }

            //残り適用回数が0のものを削除
            context.BattleState.UpdateActiveEffect();

            return new DestinationCalculationModifyResult(
                baseDestination,
                currentPlace,
                consumedEffects,
                !baseDestination.Equals(currentPlace));
        }
    }
}
