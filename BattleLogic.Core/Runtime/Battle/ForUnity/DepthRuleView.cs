using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity
{
    /// <summary>
    /// 深度ルール1件の見え方。**どの深度で何が起きるか**を UI に出すためのもの。
    ///
    /// Text は解決済み(CardView.EffectText / ActiveEffectStatusView.DisplayName と同じ扱い)。
    /// ルール自身は表示を知らず、キーを決めるのは DepthRuleFactBuilder。
    /// </summary>
    public sealed class DepthRuleView
    {
        /// <summary>この深度以上で効く。</summary>
        public int RequiredDepth { get; }

        /// <summary>解決済みの説明文。引けないキーは "[[key]]" のまま出る。</summary>
        public string Text { get; }
        public DepthRuleView(
            int requiredDepth, string text) 
        { 
            RequiredDepth = requiredDepth;
            Text = text;
        }
    }
}
