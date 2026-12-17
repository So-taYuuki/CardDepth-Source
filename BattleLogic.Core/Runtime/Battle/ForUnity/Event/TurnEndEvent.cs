using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public sealed class TurnEndedEvent : BattleEvent
    {
        public BattleActor Actor { get; }
        public int SkillRemainingTurn { get; } 

        public TurnEndedEvent(
            int turn,
            BattleActor actor,
            IReadOnlyList<BattleEvent> events,
            int skillRemainingTurn)
            : base(BattleEventType.TurnEnded, turn, events)
        {
            Actor = actor;
            SkillRemainingTurn = skillRemainingTurn;
        }
    }
}
