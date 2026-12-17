using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public sealed class BattleFinishedEvent : BattleEvent
    {
        public BattleResultType ResultStatus { get; }

        public BattleFinishedEvent(
            int turn,
            BattleResultType resultStatus)
            : base(BattleEventType.BattleFinished, turn, NoEvents)
        {
            ResultStatus = resultStatus;
        }
    }
}
