using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle.Turn;
using BattleLogic.Core.CardUse;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Rule.Skill.SkillUse
{
    internal class SkillUseService : ISkillUseService
    {
        private readonly IEffectResolver _effectResolver;
        public SkillUseService(
            IEffectResolver effectResolver)
        {
            _effectResolver = effectResolver;
        }

        public SkillUseResult UseSkill(BattleState state, SkillAction skillAction)
        {
            var skill = skillAction.SkillDefinition;
            var userType = skillAction.Actor;
            List<EffectResult> result = new List<EffectResult>();
            var ctx = new EffectResolutionContext(
                state,
                userType,
                new List<Formation> { },
                state.FieldCards.ReadTopNumber(),
                state.Depth,
                new List<ChoiceAnswer>());

            foreach(var effect in skill.Effects)
            {
                var effectResults = _effectResolver.ResolveAll(effect, ctx);
                foreach (var effectResult in effectResults)
                {
                    result.Add(effectResult);
                }
            }

            var skillUseEvents = new List<BattleEvent>();
            foreach (var effectEvents in result)
            {
                skillUseEvents.Add(effectEvents.Event);
            }

            return new SkillUseResult(
                true,
                result,
                new SkillPlayedEvent(
                    userType,
                    skill.SkillId.Id,
                    skill.Name,
                    state.CurrentTurn,
                    true,
                    skillUseEvents),
                skill);
        }
    }
}
