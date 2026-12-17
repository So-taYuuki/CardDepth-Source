using System.Linq;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.CardUse.ValueObjects;

namespace BattleLogic.Core.Runtime.Battle.ForUnity.EffectText
{
    internal static class DealHpEffectFactBuilder
    {
        internal static EffectFact Build(DealHpValueEffectDefinition hp)
        {
            var effectKey = (hp.ChangeKind, hp.Target) switch
            {
                (HpChangeKind.Heal, ActorType.Self) => "hp.heal.self",
                (HpChangeKind.Heal, ActorType.Opponent) => "hp.heal.opponent",
                (HpChangeKind.Damage, ActorType.Self) => "hp.damage.self",
                (HpChangeKind.Damage, ActorType.Opponent) => "hp.damage.opponent",
                _ => "unknown.hp." + hp.ChangeKind + "." + hp.Target,
            };

            return new EffectFact
            {
                Key = effectKey,
                Amount = BuildAmount(hp),
                Conditions = ConditionFactBuilder.BuildAll(hp.Conditions),
            };
        }

        /// <summary>
        /// AmountSource が Definition のときだけリテラル。それ以外は解決時にしか決まらないので
        /// Value = null にする。この null がそのまま AmountFact.IsDynamic になる。
        /// </summary>
        private static AmountFact BuildAmount(DealHpValueEffectDefinition hp)
            => hp.AmountSource switch
            {
                HpChangeAmountSource.Definition => new AmountFact
                {
                    Key = "amount.literal",
                    Value = hp.DamageValue == null ? 0 : hp.DamageValue.Value,
                },
                HpChangeAmountSource.HandCount => new AmountFact { Key = "amount.handcount", Value = null },
                HpChangeAmountSource.Target => new AmountFact { Key = "amount.target", Value = null },
                HpChangeAmountSource.TargetMul5 => new AmountFact { Key = "amount.targetmul5", Value = null },
                HpChangeAmountSource.FieldStack => new AmountFact { Key = "amount.fieldstack", Value = null },
                HpChangeAmountSource.Depth => new AmountFact { Key = "amount.depth", Value = null },
                // 倍率は Factor に載せる。Value に入れると固定値として読まれる(AmountFact.Factor)
                HpChangeAmountSource.DepthTimesValue => new AmountFact
                {
                    Key = "amount.depthtimes",
                    Value = null,
                    Factor = hp.DamageValue == null ? 0 : hp.DamageValue.Value,
                },
                HpChangeAmountSource.OwnMarkCountTimesValue => new AmountFact
                {
                    Key = "amount.ownmarkstimes",
                    Value = null,
                    Factor = hp.DamageValue == null ? 0 : hp.DamageValue.Value,
                },
                _ => new AmountFact { Key = "unknown.amount." + hp.AmountSource, Value = null },
            };
    }
}
