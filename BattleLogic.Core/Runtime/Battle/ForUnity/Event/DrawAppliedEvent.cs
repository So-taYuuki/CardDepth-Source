using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public sealed class DrawAppliedEvent : BattleEvent
    {
        public BattleActor Actor { get; }

        public int DrawCount { get; }
        public int OverFlowDraw {  get; }
        public int HandCountBefore { get; }
        public int HandCountAfter { get; }

        public DrawAppliedEvent(
            int turn,
            BattleActor actor,
            int drawCount,
            int overFlowDraw,
            int handCountBefore,
            int handCountAfter)
            : base(BattleEventType.DrawApplied, turn, NoEvents)
        {
            Actor = actor;
            DrawCount = drawCount;
            OverFlowDraw = overFlowDraw;
            HandCountBefore = handCountBefore;
            HandCountAfter = handCountAfter;
        }
    }
}
