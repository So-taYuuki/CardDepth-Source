using System;
using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.Runtime.Cards.Effects.DealClaimMark;

namespace BattleLogic.Core.Runtime.Battle.ForUnity.EffectText
{
    /// <summary>
    /// EffectDefinition を言語non依存の IR(EffectFact)へ変換する。
    ///
    /// **効果の種類で分岐する switch はこのクラスの Build 1箇所だけ。**
    /// ここから先は種類ごとの Builder に渡すだけで、CPU 用と表示用に分岐を増やさない。
    /// 種類ごとの Builder は同じ名前空間の *EffectFactBuilder に分かれている。
    ///
    /// 日本語はここには無い。テキストは EffectDescriber がテーブルを引いて組む。
    /// </summary>
    internal sealed class EffectFactBuilder
    {
        public IReadOnlyList<EffectFact> BuildCard(CardDefinition card)
        {
            if (card == null) { return Array.Empty<EffectFact>(); }

            var facts = card.BaseEffects
                .Concat(card.RiderEffects)
                .Select(Build)
                .ToList();

            //既定 filedtop は冗長なので書かない
            if(card.Destination != CardDestination.Field)
            {
                facts.Add(BuildDestination(card.Destination));
            }
            return facts;
        }

        /// <summary>種類で分岐する唯一の場所。</summary>
        public EffectFact Build(EffectDefinition effect)
        {
            switch (effect)
            {
                case DealHpValueEffectDefinition hp:
                    return DealHpEffectFactBuilder.Build(hp);

                case DrawEffectDefinition draw:
                    return CardMoveEffectFactBuilder.BuildDraw(draw);

                case DiscardEffectDefinition discard:
                    return CardMoveEffectFactBuilder.BuildDiscard(discard);

                case DepthChangeEffectDefinition depthChange:
                    return DealDepthEffectFactBuilder.BuildChange(depthChange);

                case DepthShiftEffectDefinition depthShift:
                    return DealDepthEffectFactBuilder.BuildShift(depthShift);

                case DepthMoveChoiceEffectDefinition depthChoice:
                    return DealDepthEffectFactBuilder.BuildMoveChoice(depthChoice);

                case AddActiveEffectDefinition add:
                    return ActiveEffectFactBuilder.Build(add, this);

                case TargetChangeEffectDefinition target:
                    return BuildTargetChange(target);

                case ClaimMarkEffectDefinition claimMark:
                    return DealMarkEffectFactBuilder.BuildClaim(claimMark);

                case null:
                    return new EffectFact { Key = "unknown.effect.null" };

                default:
                    return new EffectFact
                    {
                        Key = "unknown.effect." + effect.GetType().Name,
                        Conditions = ConditionFactBuilder.BuildAll(effect.Conditions),
                    };
            }
        }

        /// <summary>1メソッドしかないので専用クラスを作らずここに置く。</summary>
        private static EffectFact BuildTargetChange(TargetChangeEffectDefinition target)
            => new EffectFact
            {
                Key = "target.set",
                Amount = new AmountFact
                {
                    Key = "amount.literal",
                    Value = target.TargetNumber == null ? 0 : target.TargetNumber.Target,
                },
                Conditions = ConditionFactBuilder.BuildAll(target.Conditions),
            };

        private static EffectFact BuildDestination(CardDestination destination)
            => new EffectFact
            {
                Key = destination switch
                {
                    CardDestination.DeckBottom => "dest.deckbottom",
                    CardDestination.FieldBottom => "dest.fieldbottom",
                    _ => "unknown.dest." + destination,
                }
            };

        /// <summary>
        /// 木に現れる全キーを列挙する。キー漏れテスト用。
        /// EffectFact だけでなく Amount / Condition / Lifetime のキーも含める
        /// (テーブルを引くのはこの4種すべてなので、EffectFact だけ数えても意味がない)。
        /// </summary>
        public static IEnumerable<string> AllKeys(EffectFact fact)
        {
            if (fact == null) { yield break; }

            yield return fact.Key;

            if (fact.Amount != null) { yield return fact.Amount.Key; }
            foreach (var condition in fact.Conditions) { yield return condition.Key; }
            foreach (var lifetime in fact.Lifetime) { yield return lifetime.Key; }

            foreach (var child in fact.Children)
            {
                foreach (var key in AllKeys(child)) { yield return key; }
            }
        }
    }
}
