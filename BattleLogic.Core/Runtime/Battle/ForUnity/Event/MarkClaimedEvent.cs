using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity.Event;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle.ForUnity.Event
{
    public class MarkClaimedEvent : BattleEvent
    {
        public BattleActor Actor { get; }
        public BattleActor? PreviousOwner { get; }
        public int Depth { get; }
        public bool IsClaimed { get; }
        public bool IsProtected { get; }
        public MarkClaimedEvent(
            int turn,
            BattleActor actor,
            BattleActor? previousOwner,
            int depth,
            bool isClaimed,
            bool isProtected)
            :base(BattleEventType.MarkClaimed, turn, NoEvents)
        {
            Actor = actor;
            PreviousOwner = previousOwner;
            Depth = depth;
            IsClaimed = isClaimed;
            IsProtected = isProtected;
        }
    }
}
