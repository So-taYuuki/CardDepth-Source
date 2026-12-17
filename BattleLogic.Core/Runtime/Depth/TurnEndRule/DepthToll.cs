using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BattleLogic.Core.Runtime.Depth.TurnEndRule
{
    /// <summary>
    /// ターンエンド時に税(ターンプレイヤーにダメージ)を生成
    /// ダメージは適用される深度から数えて1ずつ増える
    /// </summary>
    internal class DepthToll : ITurnEndCreateEffect
    {
        private readonly DepthLevel _requiredDepth;
        private List<IEffectCondition> _conditions;
        public DepthLevel RequiredDepth => _requiredDepth;
        public IReadOnlyList<IEffectCondition> Conditions => _conditions;
        public DepthToll(
            DepthLevel requiredDepth,
            IEnumerable<IEffectCondition> conditions)
        {
            _requiredDepth = requiredDepth;
            _conditions = conditions.ToList();
        }

        public bool TryGetEffect(
            TurnEndDepthContext ctx, out EffectDefinition effect)
        {
            //金額は有効深度なら必ず1以上(RequiredDepth 以上でしか呼ばれない)。常に出す。
            effect = DealHpValueEffectDefinition.CreateToll(
                new HpChangeAmount(ctx.CurrentDepth.Value - (_requiredDepth.Value - 1)),
                HpChangeKind.Damage,
                ctx.Owner,
                _conditions);
            return true;
        }
    }
}
