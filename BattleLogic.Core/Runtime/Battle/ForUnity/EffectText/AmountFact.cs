using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle.ForUnity.EffectText
{
    internal sealed class AmountFact
    {
        public string Key { get; init; }
        public int? Value { get; init; }

        /// <summary>
        /// 動的な量に掛かる倍率(「深度×3」の 3)。テンプレートの {factor} に入る。
        /// **Value とは別にしてある。**Value を持つと IsDynamic が false になり、
        /// CPU の CardPotentialEstimator が倍率を固定ダメージとして足してしまうため。
        /// </summary>
        public int? Factor { get; init; }

        public bool IsDynamic => Value == null;
    }
}
