using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public sealed class ActiveEffectAppliedEvent : BattleEvent
    {
        public BattleActor Owner { get; }
        public string EffectName { get; }

        public ActiveEffectAppliedEvent(
            int turn,
            BattleActor owner,
            string effectName,
            IReadOnlyList<BattleEvent> events)
            : base(
                  BattleEventType.ActiveEffectApplied, 
                  turn,
                  events)
        {
            Owner = owner;
            EffectName = effectName;
        }
    }
}
