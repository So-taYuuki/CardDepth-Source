using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public sealed class DepthChangedEvent : BattleEvent
    {
        public BattleActor Actor { get; }

        public int PreviousDepth { get; }
        public int NewDepth { get; }

        public DepthChangedEvent(
            int turn,
            BattleActor actor,
            int previousDepth,
            int newDepth)
            : base(BattleEventType.DepthChanged, turn, NoEvents)
        {
            Actor = actor;
            PreviousDepth = previousDepth;
            NewDepth = newDepth;
        }
    }
}
