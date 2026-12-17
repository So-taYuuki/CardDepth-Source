using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity
{
    public abstract class BattleFlowResult
    {
        public IReadOnlyList<BattleEvent> Events { get; }
        protected BattleFlowResult(IReadOnlyList<BattleEvent> events)
        {
            Events = events;
        }

        public sealed class ContinueAfterActionResolved : BattleFlowResult
        {
            public ContinueAfterActionResolved(
                IReadOnlyList<BattleEvent> events)
                :base(events)
            {
            }
        }

        public sealed class TurnEndedResult : BattleFlowResult
        {
            public TurnEndedResult(IReadOnlyList<BattleEvent> events)
                : base(events)
            {
            }
        }

        public sealed class BattleFinishedResult : BattleFlowResult
        {
            public BattleResultType Winner { get; }

            public BattleFinishedResult(
                IReadOnlyList<BattleEvent> events,
                BattleResultType winner)
                : base(events)
            {
                Winner = winner;
            }
        }

        public sealed class TurnStartResult : BattleFlowResult
        {
            public BattleActionRequest BattleActionRequest { get; }
            public TurnStartResult(
                BattleActionRequest battleActionRequest,
                IReadOnlyList<BattleEvent> battleEvents)
                :base(battleEvents)
            {
                BattleActionRequest = battleActionRequest;
            }
        }

        public sealed class ContinueTurnResult : BattleFlowResult
        {
            public BattleActionRequest BattleActionRequest { get; }
            public ContinueTurnResult(
                BattleActionRequest battleActionRequest,
                IReadOnlyList<BattleEvent> battleEvents)
                : base(battleEvents)
            {
                BattleActionRequest = battleActionRequest;
            }
        }
    }
}
