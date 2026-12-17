using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;

using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
namespace BattleLogic.Core.Cards.Effects.ActiveEffect.ActionFilter
{
    internal class ActionLegalityFilterApplier
    {
        private readonly IActiveEffectsProvider _activeEffectsProvider;
        public ActionLegalityFilterApplier(IActiveEffectsProvider activeEffectsProvider)
        {
            _activeEffectsProvider = activeEffectsProvider;
        }

        public IReadOnlyList<IActionLegalityFilter> GatherFor(BattleState battle, BattleActor actor)
        {
            var ctx = new ActorActiveEffectContext(battle, EffectTrigger.LegalityCheck, actor);
            return _activeEffectsProvider
                .GetApplicableEffects(battle.ActiveEffectInstances, ctx)
                .SelectMany(e => e.ActiveEffectDefinition.Filters)
                .ToList();
        }
    }
}
