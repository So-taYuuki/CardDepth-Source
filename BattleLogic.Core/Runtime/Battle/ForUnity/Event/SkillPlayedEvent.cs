using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Rule.Skill;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public class SkillPlayedEvent : BattleEvent
    {
        public BattleActor Actor { get; }
        public int SkillId { get; }
        public string SkillName { get; }
        public bool IsPlaying { get; }

        public SkillPlayedEvent(
            BattleActor actor,
            int skillId,
            string skillName,
            int turn,
            bool isPlaying,
            IReadOnlyList<BattleEvent> events)
            :base(BattleEventType.SkillPlayed, turn, events)
        {
            Actor = actor;
            SkillId = skillId;
            SkillName = skillName;
            IsPlaying = isPlaying;
        }
    }
}
