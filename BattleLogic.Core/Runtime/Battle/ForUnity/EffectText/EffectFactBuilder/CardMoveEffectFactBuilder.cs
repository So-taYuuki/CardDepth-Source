using System;
using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Runtime.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Runtime.Cards.Effects.PostEffect;

namespace BattleLogic.Core.Runtime.Battle.ForUnity.EffectText
{
    /// <summary>Draw / Discard と、その PostEffects。</summary>
    internal static class CardMoveEffectFactBuilder
    {
        internal static EffectFact BuildDraw(DrawEffectDefinition draw)
            => new EffectFact
            {
                Key = draw.Target switch
                {
                    ActorType.Self => "draw.self",
                    ActorType.Opponent => "draw.opponent",
                    _ => "unknown.draw." + draw.Target,
                },
                // Draw は AmountSource を持たない。枚数は常に定義値。
                Amount = new AmountFact
                {
                    Key = "amount.literal",
                    Value = draw.NumberOfCards == null ? 0 : draw.NumberOfCards.DrawValue,
                },
                Conditions = ConditionFactBuilder.BuildAll(draw.Conditions),
                Children = BuildPostEffects(draw.PostEffects),
            };

        internal static EffectFact BuildDiscard(DiscardEffectDefinition discard)
        {
            var key = (discard.Target, discard.AmountSource) switch
            {
                (ActorType.Self, DiscardAmountSource.Definition) => "discard.self",
                (ActorType.Opponent, DiscardAmountSource.Definition) => "discard.opponent",
                (ActorType.Self, DiscardAmountSource.HandCount) => "discard.self.all",
                _ => "unknown.discard." + discard.Target + "." + discard.AmountSource,
            };

            return new EffectFact
            {
                Key = key,
                Amount = key == "discard.self.all" ? null : BuildDiscardAmount(discard),
                Conditions = ConditionFactBuilder.BuildAll(discard.Conditions),
                Children = BuildPostEffects(discard.PostEffects),
            };
        }


        /// <summary>
        /// DiscardAmountSource は HpChangeAmountSource と値が被るので amount キーを共用する
        /// (TargetMul5 と FieldStack を持たないだけ)。
        /// </summary>
        private static AmountFact BuildDiscardAmount(DiscardEffectDefinition discard)
            => discard.AmountSource switch
            {
                DiscardAmountSource.Definition => new AmountFact
                {
                    Key = "amount.literal",
                    Value = discard.SelectCount,
                },
                DiscardAmountSource.HandCount => new AmountFact { Key = "amount.handcount", Value = null },
                DiscardAmountSource.Target => new AmountFact { Key = "amount.target", Value = null },
                DiscardAmountSource.Depth => new AmountFact { Key = "amount.depth", Value = null },
                _ => new AmountFact { Key = "unknown.amount." + discard.AmountSource, Value = null },
            };

        /// <summary>
        /// PostEffect は「解決の結果が出てから合成される効果」で、EffectDefinition ではない。
        /// 表示上は親の子ノードとして並べる(振る舞いを Children へ畳むのと同じ扱い)。
        /// </summary>
        private static IReadOnlyList<EffectFact> BuildPostEffects(
            IEnumerable<PostProcessEffect> postEffects)
        {
            if (postEffects == null) { return Array.Empty<EffectFact>(); }
            return postEffects.Select(BuildPostEffect).ToList();
        }

        private static EffectFact BuildPostEffect(PostProcessEffect post)
            => post switch
            {
                DiscardAmountDraw _ => new EffectFact { Key = "post.draw.discardcount" },
                null => new EffectFact { Key = "unknown.post.null" },
                _ => new EffectFact { Key = "unknown.post." + post.GetType().Name },
            };
    }
}
