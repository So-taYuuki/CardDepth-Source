using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Cards;
using BattleLogic.Core.CardUse;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Rule.Skill;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BattleLogic.Core.Runtime.Rule.Skill.SkillUse
{
    internal class SkillUseResult
    {
        private bool _isSuccess;
        private List<EffectResult> _effectResults;
        public IReadOnlyList<EffectResult> EffectResults => _effectResults;
        public bool IsSuccess => _isSuccess;

        public SkillPlayedEvent SkillEvent { get; }
        public SkillDefinition SkillDefinition { get; }

        public SkillUseResult(
            bool success,
            IEnumerable<EffectResult> effectDetails,
            SkillPlayedEvent skillEvent,
            SkillDefinition skillDefinition)
        {
            _isSuccess = success;
            _effectResults = effectDetails.ToList();
            SkillEvent = skillEvent;
            SkillDefinition = skillDefinition;
        }
    }
}
