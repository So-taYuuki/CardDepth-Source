using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;

namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public sealed class TurnStartedEvent : BattleEvent
    {
        public BattleActor Actor { get; }

        public TurnStartedEvent(
            int turn,
            BattleActor actor,
            IEnumerable<BattleEvent> battleEvents)
            : base(BattleEventType.TurnStarted, turn, battleEvents.ToList())
        {
            Actor = actor;
        }
    }
}
