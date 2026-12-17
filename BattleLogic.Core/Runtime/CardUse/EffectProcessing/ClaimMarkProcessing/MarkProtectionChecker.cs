using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Runtime.Cards.Effects.ActiveEffect.EffectModifier.MarkModifier;
using BattleLogic.Core.Runtime.Cards.Effects.EffectCondition.ActiveEffectCondition;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BattleLogic.Core.Runtime.CardUse.EffectProcessing.ClaimMarkProcessing
{
    internal class MarkProtectionChecker
    {
        private readonly IActiveEffectsProvider _activeEffectsProvider;
        public MarkProtectionChecker(IActiveEffectsProvider activeEffectsProvider)
        {
            _activeEffectsProvider = activeEffectsProvider;
        }

        public MarkProtectionResult IsProtected(
            BattleState battle, IMarkTake markTake)
        {
            var activeEffectContext = new MarkActiveEffectContext(
                battle,
                EffectTrigger.MarkTake,
                markTake);
            var effects = _activeEffectsProvider
                .GetApplicableEffects(battle.ActiveEffectInstances, activeEffectContext);
            var consumedEffects = new List<ActiveEffectInstance>();

            bool isProtected = false;
            foreach(var e in effects)
            {
                if (!e.IsTriggerableCountable(battle))
                {
                    continue;
                }
                if (e.Owner != markTake.Owner)
                {
                    continue;
                }
                foreach(var protect in e.ActiveEffectDefinition.Modifiers.OfType<IMarkProtectionModifier>())
                {
                    isProtected = protect.Protects(markTake);
                    if (isProtected) { break; }
                }
                if (isProtected) { break; }
            }
            return new MarkProtectionResult(
                isProtected,
                consumedEffects);
        }
    }
}
