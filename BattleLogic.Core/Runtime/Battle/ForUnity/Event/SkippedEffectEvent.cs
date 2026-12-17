using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity.Event;

namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public class SkippedEffectEvent : BattleEvent
    {
        public BattleActor SourceActor { get; }

        public SkippedEffectEvent(
            BattleActor sourceActor,
            int turn)
            : base(BattleEventType.SkippedEffect, turn, NoEvents)
        {
            SourceActor = sourceActor;
        }
    }
}
