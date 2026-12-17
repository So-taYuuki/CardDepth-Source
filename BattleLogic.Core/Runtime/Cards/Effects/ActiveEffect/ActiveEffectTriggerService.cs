using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using BattleLogic.Core.CardUse.EffectProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.CardUse;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect
{
    internal class ActiveEffectTriggerService
    {
        private readonly IEffectResolver _effectResolver;
        public ActiveEffectTriggerService(IEffectResolver effectResolver)
        {
            _effectResolver = effectResolver;
        }

        public ActiveEffectUseResult UseActiveEffect(BattleState battleState, DefaultActiveEffectContext ctx)
        {
            var allEffectResults = new List<EffectResult>();
            var activeEffectsEvents = new List<ActiveEffectAppliedEvent>(); 
            var filedTopNumber = battleState.FieldCards.ReadTopNumber();
            var depthAtUse = battleState.Depth;
            var provider = new ActiveEffectsProvider();
            var appEffects = provider.GetApplicableEffects(battleState.ActiveEffectInstances, ctx);
            
            foreach(var effectInstance in appEffects)
            {
                // 前の効果で決着していたら、残りの継続効果は流さない(C1(b))
                if (battleState.HasDefeatedActor) { break; }

                if (!effectInstance.IsTriggerableCountable(battleState))
                {
                    continue;
                }
                var result = new List<EffectResult>();

                var resolutionContext = new EffectResolutionContext(
                    battleState,
                    effectInstance.Owner,
                    new List<Formation>{},
                    filedTopNumber,
                    depthAtUse,
                    new List<ChoiceAnswer>());
                foreach(var effectDefinition in effectInstance.ActiveEffectDefinition.TriggeredEffects)
                {
                    // 1つの継続効果が複数の効果を持つときも、0 になった所で止める
                    if (battleState.HasDefeatedActor) { break; }

                    var effectResults = _effectResolver.ResolveAll(
                        effectDefinition,
                        resolutionContext);
                    foreach (var effectResult in effectResults)
                    {
                        result.Add(effectResult);
                        allEffectResults.Add(effectResult);
                    }
                }
                activeEffectsEvents.Add(new ActiveEffectAppliedEvent(
                    battleState.CurrentTurn,
                    effectInstance.Owner,
                    effectInstance.ActiveEffectDefinition.name,
                    result.Select(e => e.Event).ToList()));
            }

            return new ActiveEffectUseResult(allEffectResults, activeEffectsEvents);
        }
    }
}
