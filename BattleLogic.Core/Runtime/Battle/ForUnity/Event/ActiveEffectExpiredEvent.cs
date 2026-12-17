using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public sealed class ActiveEffectExpiredEvent : BattleEvent
    {
        public BattleActor Owner { get; }
        public string EffectName { get; }
        public string Reason { get; }

        public ActiveEffectExpiredEvent(
            int turn,
            BattleActor owner,
            string effectName,
            string reason)
            : base(BattleEventType.ActiveEffectExpired, turn, NoEvents)
        {
            Owner = owner;
            EffectName = effectName;
            Reason = reason;
        }
    }
}
