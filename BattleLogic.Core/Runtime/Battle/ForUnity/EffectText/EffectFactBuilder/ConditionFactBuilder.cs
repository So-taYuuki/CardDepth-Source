using System;
using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.Runtime.Cards.Effects.EffectCondition;

namespace BattleLogic.Core.Runtime.Battle.ForUnity.EffectText
{
    /// <summary>
    /// IEffectCondition(効果そのものの発動条件)を ConditionFact にする。
    /// ActiveEffect 側の条件(IActiveEffectCondition)は ActiveEffectFactBuilder が持つ。
    /// キーの接頭辞が cond. と aeff.cond. で割れているので、テーブル側で言い回しを分けられる。
    /// </summary>
    internal static class ConditionFactBuilder
    {
        internal static IReadOnlyList<ConditionFact> BuildAll(
            IEnumerable<IEffectCondition> conditions)
        {
            if (conditions == null) { return Array.Empty<ConditionFact>(); }
            return conditions.Select(Build).ToList();
        }

        internal static ConditionFact Build(IEffectCondition condition)
            => condition switch
            {
                // 保持値をそのまま出す。IsSatisfied が > 判定なので +1 して「3以上」にしない。
                // Builder で計算すると、> を >= に変えた日に表示だけが嘘になる。
                DepthBiggerCondition depth => new ConditionFact
                {
                    Key = "cond.depth.bigger",
                    Value = depth.RequiredDepth == null ? null : (int?)depth.RequiredDepth.Value,
                },
                // 印まわり。今のところ深度ルールからしか渡ってこないが、
                // 条件は効果側と共通の口なので、カードに載っても同じ言い回しで出る。
                HasBreakThroughCondition mark => new ConditionFact
                {
                    Key = "cond.breakthrough.has",
                    Value = mark.RequiredDepth == null ? null : (int?)mark.RequiredDepth.Value,
                },
                NotHasBreakThroughCondition mark => new ConditionFact
                {
                    Key = "cond.breakthrough.not",
                    Value = mark.RequiredDepth == null ? null : (int?)mark.RequiredDepth.Value,
                },
                HasMoreMarksCondition _ => new ConditionFact { Key = "cond.marks.more" },
                OddFieldTop _ => new ConditionFact { Key = "cond.fieldtop.odd" },
                EvenFieldTop _ => new ConditionFact { Key = "cond.fieldtop.even" },
                AppliedSum _ => new ConditionFact { Key = "cond.applied.sum" },
                AppliedSub _ => new ConditionFact { Key = "cond.applied.sub" },
                AppliedMul _ => new ConditionFact { Key = "cond.applied.mul" },
                null => new ConditionFact { Key = "unknown.cond.null" },
                _ => new ConditionFact { Key = "unknown.cond." + condition.GetType().Name },
            };
    }
}
