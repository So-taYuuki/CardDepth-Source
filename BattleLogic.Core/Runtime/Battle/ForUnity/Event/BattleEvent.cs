using BattleLogic.Core.Battle.ForUnity.Event;
using System;
using System.Collections.Generic;

namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public abstract class BattleEvent
    {
        /// <summary>
        /// 子を持たないイベント(葉)が渡すもの。**確保が走らない**(シングルトンが返る)。
        /// 引数は必須のままにしてある = 新しいイベントを書くときに
        /// 「子を持つか」を必ず1回考えることになる。
        /// </summary>
        protected static readonly IReadOnlyList<BattleEvent> NoEvents
            = Array.Empty<BattleEvent>();

        public BattleEventType EventType { get; }
        public int Turn { get; }

        /// <summary>この出来事の内側で起きたこと。葉なら空。</summary>
        public IReadOnlyList<BattleEvent> Events { get; }

        protected BattleEvent(
            BattleEventType eventType, 
            int turn,
            IReadOnlyList<BattleEvent> events)
        {
            EventType = eventType;
            Turn = turn;
            // null を素通しすると、歩く側で原因から遠い場所で落ちる。
            Events = events ?? NoEvents;
        }
    }
}
