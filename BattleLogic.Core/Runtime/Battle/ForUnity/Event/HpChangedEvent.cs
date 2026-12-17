using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public sealed class HpChangedEvent : BattleEvent
    {
        public BattleActor SourceActor { get; }
        public BattleActor TargetActor { get; }
        public int BaseDamage { get; }
        public int FinalDamage { get; }
        public int BeforeHp { get; }
        public int AfterHp { get; }
        public string Kind { get; }

        public HpChangedEvent(
            BattleActor sourceActor, 
            BattleActor targetActor, 
            int baseDamage, 
            int finalDamage, 
            int beforeHp, 
            int afterHp,
            string kind,
            BattleEventType battleEventType,
            int turn)
            :base (battleEventType, turn, NoEvents)
        {
            SourceActor = sourceActor;
            TargetActor = targetActor;
            BaseDamage = baseDamage;
            FinalDamage = finalDamage;
            BeforeHp = beforeHp;
            AfterHp = afterHp;
            Kind = kind;
        }
    }
}
