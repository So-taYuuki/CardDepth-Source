using BattleLogic.Core.Battle.ForUnity.Event;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public sealed class TargetResolvedEvent : BattleEvent
    {
        public int PreviousTarget { get; }
        public int BaseTarget { get; }
        public int FinalTarget { get; }

        public TargetResolvedEvent(
            int turn,
            int previousTarget,
            int baseTarget,
            int finalTarget)
            : base(BattleEventType.TargetResolved, turn, NoEvents)
        {
            PreviousTarget = previousTarget;
            BaseTarget = baseTarget;
            FinalTarget = finalTarget;
        }
    }
}
