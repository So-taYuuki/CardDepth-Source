using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public sealed class ActiveEffectAddedEvent : BattleEvent
    {
        public BattleActor Owner { get; }
        public string EffectName { get; }

        public ActiveEffectAddedEvent(
            int turn,
            BattleActor owner,
            string effectName)
            : base(
                  BattleEventType.ActiveEffectAdded, 
                  turn,
                  NoEvents)
        {
            Owner = owner;
            EffectName = effectName;
        }
    }
}
