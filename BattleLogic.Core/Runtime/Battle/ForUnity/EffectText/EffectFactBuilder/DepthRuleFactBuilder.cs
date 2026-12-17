using BattleLogic.Core.Depth;
using BattleLogic.Core.Depth.DamageRule;
using BattleLogic.Core.Depth.DrawRule;
using BattleLogic.Core.Depth.TargetRule;
using BattleLogic.Core.Runtime.Depth.AditionalWinRule;
using BattleLogic.Core.Runtime.Depth.DamageRule;
using BattleLogic.Core.Runtime.Depth.RiderRule;
using BattleLogic.Core.Runtime.Depth.TurnEndRule;

namespace BattleLogic.Core.Runtime.Battle.ForUnity.EffectText
{
    /// <summary>
    /// IDepthRule を EffectFact にする。**ルール側に表示の都合を持たせないため**、
    /// 型 switch はここ1箇所に置く(ConditionFactBuilder と同じ形)。
    ///
    /// 条件は効果側と共通の ConditionFactBuilder を通す。
    /// **ルールを足したらここにも足すこと。**忘れると unknown.depthrule.* が出て、
    /// `--text` の⑤が検出する。
    /// </summary>
    internal static class DepthRuleFactBuilder
    {
        internal static EffectFact Build(IDepthRule rule)
            => rule switch
            {
                // 値はルールの保持値をそのまま出す。ここで計算すると、
                // ルールを変えた日に表示だけが嘘になる(ConditionFactBuilder と同じ判断)。
                ChangeSpecificTarget target => new EffectFact
                {
                    Key = "depth.rule.target.set",
                    Amount = new AmountFact
                    {
                        Key = "amount.literal",
                        Value = target.ApplyTarget?.Target,
                    },
                },

                // 金額は「印の差」で局面ごとに変わるので、literal ではなく動的なキーを置く。
                DepthCorrosion corrosion => new EffectFact
                {
                    Key = "depth.rule.corrosion",
                    Amount = new AmountFact { Key = "amount.markdifference" },
                    Conditions = ConditionFactBuilder.BuildAll(corrosion.Conditions),
                },

                // 金額は深度から決まる(深度 − (必要深度 − 1))ので同上。
                DepthToll toll => new EffectFact
                {
                    Key = "depth.rule.toll",
                    Amount = new AmountFact { Key = "amount.depthtoll" },
                    Conditions = ConditionFactBuilder.BuildAll(toll.Conditions),
                },

                TripleDamageModify triple => new EffectFact
                {
                    Key = "depth.rule.damage.triple",
                    Conditions = ConditionFactBuilder.BuildAll(triple.Conditions),
                },

                DoubleDamageModify twice => new EffectFact
                {
                    Key = "depth.rule.damage.double",
                    Conditions = ConditionFactBuilder.BuildAll(twice.Conditions),
                },

                DoubleDrawModify _ => new EffectFact { Key = "depth.rule.draw.double" },

                FormationModify _ => new EffectFact { Key = "depth.rule.formation.all" },

                CountFormationModify _ => new EffectFact { Key = "depth.rule.rider.count" },

                AddDominitionWin dominion => new EffectFact
                {
                    Key = "depth.rule.win.dominion",
                    Amount = new AmountFact
                    {
                        Key = "amount.dominion",
                        Value = dominion.MarkDepth.Value,
                        Factor = dominion.RequiredMarkCount,
                    },
                },

                null => new EffectFact { Key = "unknown.depthrule.null" },
                _ => new EffectFact { Key = "unknown.depthrule." + rule.GetType().Name },
            };
    }
}
