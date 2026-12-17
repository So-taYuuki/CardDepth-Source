namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public class DiscardAppliedEvent : BattleEvent
    {
        public BattleActor Actor { get; }
        public int DiscardCount { get; }
        public int HandCountBefore { get; }
        public int HandCountAfter { get; }

        public DiscardAppliedEvent(
            int turn,
            BattleActor actor,
            int discardCount,
            int handCountBefore,
            int handCountAfter)
        : base(BattleEventType.DiscardApplied, turn, NoEvents)
        {
            Actor = actor;
            DiscardCount = discardCount;
            HandCountBefore = handCountBefore;
            HandCountAfter = handCountAfter;
        }
    }
}