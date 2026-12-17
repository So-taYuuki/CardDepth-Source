using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity.Event;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle.ForUnity.Event
{
    public class DepthEffectPlayedEvent : BattleEvent
    {
        public BattleActor Owner { get; }

        /// <summary>
        /// 焚いた深度ルールの識別子(例 "DepthCorrosion")。**表示テキストではない。**
        /// 表示は BattleView.DepthRules の Text 側。
        /// 器がルールごとに1つ出るので、税と腐食が同じターン終了に乗っても読み分けられる。
        /// </summary>
        public string RuleName { get; }

        public DepthEffectPlayedEvent(
            int turn,
            BattleActor owner,
            string ruleName,
            IReadOnlyList<BattleEvent> events)
            : base(
                  BattleEventType.DepthEffect,
                  turn,
                  events)
        {
            Owner = owner;
            RuleName = ruleName;
        }
    }
}
