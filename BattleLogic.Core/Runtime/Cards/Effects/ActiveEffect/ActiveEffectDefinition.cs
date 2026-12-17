using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier;
using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Cards.Effects.ActiveEffect.ActionFilter;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction;
using BattleLogic.Core.Cards.Effects.EffectCondition;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.Cards.Effects.ActiveEffect
{


    internal class ActiveEffectDefinition
    {
        private readonly List<EffectDefinition> _triggeredActiveEffects;
        private readonly int _applyOrder;
        private readonly EffectTrigger _trigger;
        private readonly List<IEffectModifier> _modifiers;
        private readonly EffectLifetimeDefinition.EffectLifetimeDefinition _effectLifetime;
        private readonly List<IActiveEffectCondition> _conditions;
        private readonly List<IActiveEffectReaction> _reactions;
        private readonly List<IActionLegalityFilter> _filters;
        
        public IReadOnlyList<EffectDefinition> TriggeredEffects => _triggeredActiveEffects;
        public int ApplyOrder => _applyOrder;
        public EffectTrigger Trigger => _trigger;
        public IReadOnlyList<IEffectModifier> Modifiers => _modifiers;
        public EffectLifetimeDefinition.EffectLifetimeDefinition EffectLifetime => _effectLifetime;
        public IReadOnlyList<IActiveEffectCondition> Conditions => _conditions;
        public IReadOnlyList<IActiveEffectReaction> Reactions => _reactions;
        public IReadOnlyList<IActionLegalityFilter> Filters => _filters;
        public string name { get; }

        public ActiveEffectDefinition(
            IEnumerable<EffectDefinition> activeEffects,
            int applyOrder,
            EffectTrigger trigger,
            IEnumerable<IActiveEffectCondition> conditions,
            IEnumerable<IEffectModifier> modifiers,
            EffectLifetimeDefinition.EffectLifetimeDefinition effectLifetime,
            IEnumerable<IActiveEffectReaction> reactions,
            IEnumerable<IActionLegalityFilter> filters,
            string name)
        {
            _triggeredActiveEffects = activeEffects.ToList();
            _applyOrder = applyOrder;
            _trigger = trigger;
            _modifiers = modifiers.ToList();
            _effectLifetime = effectLifetime;
            this.name = name;
            _conditions = conditions.ToList();
            _reactions = reactions.ToList();
            _filters = filters.ToList();
        }
    }
}
