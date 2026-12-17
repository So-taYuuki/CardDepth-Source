using System;
using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.Cards.Effects.ActiveEffect.ActionFilter;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeDefinition;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeInstance;
using BattleLogic.Core.Runtime.Cards.Effects.ActiveEffect.EffectLifetimeInstance;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.ActorModifier;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DamageModifier;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DestinationModifier;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.TargetModifier;
using BattleLogic.Core.Runtime.Cards.Effects.ActiveEffect.EffectModifier.MarkModifier;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction.DamageReaction;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition.Damage;
using BattleLogic.Core.Runtime.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.Runtime.Cards.Effects.EffectCondition.ActiveEffectCondition.Damage;
using LifetimeDefinition =
    BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeDefinition.EffectLifetimeDefinition;

namespace BattleLogic.Core.Runtime.Battle.ForUnity.EffectText
{
    /// <summary>
    /// AddActiveEffectDefinition を1ノードにする。
    ///
    /// ActiveEffectDefinition には意味の置き場が4つある
    /// (TriggeredEffects / Modifiers / Reactions / Filters)。
    /// TriggeredEffects だけ見ると DamageShare / Lock / Reflect / HealConvert が
    /// 全部「空のノード」になってしまうので、4つとも EffectFact にして Children へ畳む。
    /// 種類は Key の接頭辞(mod. / react. / filter.)が持つので、IR の型では分けない。
    /// </summary>
    internal static class ActiveEffectFactBuilder
    {
        internal static EffectFact Build(
            AddActiveEffectDefinition add,
            EffectFactBuilder builder)
        {
            var definition = add?.ActiveEffectDefinition;
            if (definition == null)
            {
                return new EffectFact { Key = "unknown.aeff.null" };
            }

            // 付与そのものの条件(IEffectCondition)と、発火の条件(IActiveEffectCondition)を
            // 1本の Conditions にまとめる。キーの接頭辞が cond. / aeff.cond. で割れているので、
            // テーブル側で「〜なら」と「〜のとき」を言い分けられる。
            var conditions = new List<ConditionFact>();
            conditions.AddRange(ConditionFactBuilder.BuildAll(add.Conditions));
            conditions.AddRange(BuildActiveConditions(definition));

            return Compose(definition, builder, "aeff.grant", conditions);
        }

        /// <summary>
        /// **既に場に出ている継続効果**を1ノードにする。付与する側のカード効果ではなく、
        /// <see cref="ActiveEffectDefinition"/> だけから組む(`BattleView.ActiveEffects` 用)。
        ///
        /// <para>
        /// 付与の条件は載せない。**「〜なら付与する」は済んだ話**で、
        /// いま場にあるものの説明には要らない。発火の条件(IActiveEffectCondition)は残す。
        /// </para>
        /// <para>
        /// 寿命も文には出さない(`aeff.active` のテンプレートが `{lifetime}` を持たない)。
        /// 残りは <see cref="BuildRemaining"/> が実体側から別に組む。
        /// </para>
        /// </summary>
        internal static EffectFact BuildApplied(
            ActiveEffectDefinition definition,
            EffectFactBuilder builder)
        {
            if (definition == null)
            {
                return new EffectFact { Key = "unknown.aeff.null" };
            }

            return Compose(definition, builder, "aeff.active", BuildActiveConditions(definition));
        }

        private static List<ConditionFact> BuildActiveConditions(ActiveEffectDefinition definition)
        {
            var conditions = new List<ConditionFact>();
            foreach (var condition in definition.Conditions)
            {
                conditions.Add(BuildActiveCondition(condition));
            }
            return conditions;
        }

        private static EffectFact Compose(
            ActiveEffectDefinition definition,
            EffectFactBuilder builder,
            string key,
            List<ConditionFact> conditions)
        {
            var children = new List<EffectFact>();
            // 順番に意味がある。HealConvert / Reflect は Modifier(無効化)が先で Reaction(変換)が後。
            foreach (var triggered in definition.TriggeredEffects)
            {
                children.Add(builder.Build(triggered));
            }
            foreach (var modifier in definition.Modifiers)
            {
                children.Add(BuildModifier(modifier));
            }
            foreach (var reaction in definition.Reactions)
            {
                children.Add(BuildReaction(reaction));
            }
            foreach (var filter in definition.Filters)
            {
                children.Add(BuildFilter(filter));
            }

            return new EffectFact
            {
                Key = key,
                Conditions = conditions,
                Lifetime = new[] { BuildLifetime(definition.EffectLifetime) },
                Children = children,
            };
        }

        private static EffectFact BuildModifier(IEffectModifier modifier)
            => modifier switch
            {
                AddSingleDamageEffectModifier add => new EffectFact
                {
                    Key = "mod.damage.add",
                    Amount = Literal(add.AddDamageValue == null ? 0 : add.AddDamageValue.Value),
                },
                MaxDamageModifier max => new EffectFact
                {
                    Key = "mod.damage.cap",
                    Amount = Literal(max.MaxDamage == null ? 0 : max.MaxDamage.Value),
                },
                DoubleDamageModifier _ => new EffectFact { Key = "mod.damage.double" },
                NullifyDamageModifier _ => new EffectFact { Key = "mod.damage.nullify" },
                DamageTargetReverseModifier _ => new EffectFact { Key = "mod.target.reverse" },
                FixDeckBottom _ => new EffectFact { Key = "mod.destination.deckbottom" },
                ClaimOnlyMarkProtection _ => new EffectFact { Key = "mod.mark.protect.claim" },
                TargetReplacementModifier replace => new EffectFact
                {
                    Key = "mod.target.replace",
                    Amount = Literal(replace.ReplacementValue == null ? 0 : replace.ReplacementValue.Target),
                },
                null => new EffectFact { Key = "unknown.mod.null" },
                _ => new EffectFact { Key = "unknown.mod." + modifier.GetType().Name },
            };

        private static EffectFact BuildReaction(IActiveEffectReaction reaction)
            => reaction switch
            {
                DamageShareReaction share => new EffectFact
                {
                    Key = "react.damage.share",
                    Amount = Literal(share.Tax == null ? 0 : share.Tax.Value),
                },
                DamageReflectReaction reflect => new EffectFact
                {
                    Key = "react.damage.reflect",
                    Amount = Literal(reflect.Max),
                },
                HealConvertReaction _ => new EffectFact { Key = "react.damage.healconvert" },
                null => new EffectFact { Key = "unknown.react.null" },
                _ => new EffectFact { Key = "unknown.react." + reaction.GetType().Name },
            };

        private static EffectFact BuildFilter(IActionLegalityFilter filter)
            => filter switch
            {
                LockToNumberFilter lockFilter => new EffectFact
                {
                    Key = "filter.locknumber",
                    Amount = Literal(lockFilter.LockToNumber),
                },
                null => new EffectFact { Key = "unknown.filter.null" },
                _ => new EffectFact { Key = "unknown.filter." + filter.GetType().Name },
            };

        private static ConditionFact BuildActiveCondition(IActiveEffectCondition condition)
            => condition switch
            {
                DepthEqualsCondition depth => new ConditionFact
                {
                    Key = "aeff.cond.depth.equals",
                    Value = depth.RequiredDepth == null ? null : (int?)depth.RequiredDepth.Value,
                },
                CardDamageOnlyCondition _ => new ConditionFact { Key = "aeff.cond.damage.cardonly" },
                HpChangeTargetEqualOwner _ => new ConditionFact { Key = "aeff.cond.target.owner" },
                HpChangeTargetEqualOpponent _ => new ConditionFact { Key = "aeff.cond.target.opponent" },
                TurnOwnerIsOpponent _ => new ConditionFact { Key = "aeff.cond.turn.opponent" },
                null => new ConditionFact { Key = "unknown.aeff.cond.null" },
                _ => new ConditionFact { Key = "unknown.aeff.cond." + condition.GetType().Name },
            };

        /// <summary>
        /// 寿命は Definition 側にしか無い2種(ターン / 適用回数)を見る。
        /// UntilEndOfTurn は Instance 側にしか存在しないのでここには出てこない。
        /// </summary>
        private static LifetimeFact BuildLifetime(LifetimeDefinition lifetime)
            => lifetime switch
            {
                TurnLifetimeDefinition turn => new LifetimeFact
                {
                    Key = turn.Type switch
                    {
                        TurnType.Own => "life.turn.own",
                        TurnType.Opponent => "life.turn.opponent",
                        TurnType.Every => "life.turn.every",
                        _ => "unknown.life.turn." + turn.Type,
                    },
                    Value = turn.Count,
                },
                ApplyCountLifetimeDefinition apply => new LifetimeFact
                {
                    Key = "life.applycount",
                    Value = apply.Count,
                },
                null => new LifetimeFact { Key = "unknown.life.null" },
                _ => new LifetimeFact { Key = "unknown.life." + lifetime.GetType().Name },
            };

        /// <summary>
        /// **実体側**の寿命から「残り」を組む。<see cref="BuildLifetime"/> は Definition 側を見るので、
        /// 「あと何ターンか」はそちらでは出せない(定義は初期値しか持っていない)。
        ///
        /// <para>
        /// ⚠ <b>単位は型が持っている。</b>`RemainingLifetime` の数字だけでは
        /// ターンなのか回数なのか決まらないので、文にするのはここでしかできない。
        /// **寿命の型を足したらここにも足すこと。**忘れると `unknown.life.remaining.*` が出て、
        /// `--text` の⑥が検出する。
        /// </para>
        /// </summary>
        internal static LifetimeFact BuildRemaining(ActiveEffectLifetime lifetime)
            => lifetime switch
            {
                OwnTurnLifetime own => new LifetimeFact
                {
                    Key = "life.remaining.turn.own",
                    Value = own.Remaining(),
                },
                OpponentTurnLifetime opponent => new LifetimeFact
                {
                    Key = "life.remaining.turn.opponent",
                    Value = opponent.Remaining(),
                },
                EveryTurnLifetime every => new LifetimeFact
                {
                    Key = "life.remaining.turn.every",
                    Value = every.Remaining(),
                },
                ApplyCountLifetime apply => new LifetimeFact
                {
                    Key = "life.remaining.applycount",
                    Value = apply.Remaining(),
                },
                // 数字を出しても意味が無い(このターン限り)ので {value} を持たせない。
                UntilEndOfTurnLifetime _ => new LifetimeFact
                {
                    Key = "life.remaining.untilendofturn",
                },
                null => new LifetimeFact { Key = "unknown.life.remaining.null" },
                _ => new LifetimeFact
                {
                    Key = "unknown.life.remaining." + lifetime.GetType().Name,
                },
            };

        private static AmountFact Literal(int value)
            => new AmountFact { Key = "amount.literal", Value = value };
    }
}
