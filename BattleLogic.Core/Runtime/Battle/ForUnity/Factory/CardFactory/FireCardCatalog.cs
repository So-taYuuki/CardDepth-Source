using System.Collections.Generic;
using System.Reflection;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.Cards.Effects.ActiveEffect.ActionFilter;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeDefinition;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DamageModifier;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction.DamageReaction;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CardUse.EffectProcessing.ActiveEffectProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DepthChangeProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Cards.Effects.EffectCondition;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.Runtime.Cards.Effects.PostEffect;
using BattleLogic.Core.Runtime.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition.Damage;
using BattleLogic.Core.Runtime.Cards.Effects.EffectCondition.ActiveEffectCondition.Damage;
using BattleLogic.Core.Runtime.Cards.Effects.EffectCondition.ActiveEffectCondition;
namespace BattleLogic.Core.Battle.ForUnity.Factory.CardFactory
{
    internal class FireCardCatalog
    {
        public static IEnumerable<CardDefinition> CreateAll()
        {
            // Card1-9 : Strike (1001) 5ダメ + 深度3以上なら1ドロー
            yield return Strike(1);
            yield return Strike(1);
            yield return Strike(1);
            yield return Strike(2);
            yield return Strike(2);
            yield return Strike(2);
            yield return Strike(3);
            yield return Strike(3);
            yield return Strike(3);

            // Card10-13 : BottomStrike (1012) 山札下へ / 自分5ダメ → 2ドロー
            yield return BStrike(1);
            yield return BStrike(1);
            yield return BStrike(2);
            yield return BStrike(2);

            // Card14-22 : Out2Draw2 (1013) 2捨て2ドロー + 和で追加2
            yield return Out2Draw2(1);
            yield return Out2Draw2(1);
            yield return Out2Draw2(1);
            yield return Out2Draw2(2);
            yield return Out2Draw2(2);
            yield return Out2Draw2(2);
            yield return Out2Draw2(3);
            yield return Out2Draw2(3);
            yield return Out2Draw2(3);

            // Card23-24 : Out2Draw3 (1014) 2捨て3ドロー
            yield return Out2Draw3(4);
            yield return Out2Draw3(4);

            // Card25-27 : Parity (1008) S奇→相手5ダメ / S偶→自分5回復
            yield return DParity(1);
            yield return DParity(2);
            yield return DParity(3);

            // Card28-29 : Draw3HandCost (1015) 3ドロー → 手札枚数分の自傷
            yield return Draw3Cost(0);
            yield return Draw3Cost(0);

            // Card30-31 : DepthShift2 (1016) 深度±2 → 深度分の自傷
            yield return DeShift2(0);
            yield return DeShift2(0);

            // Card32-40 : DepthRise (1009) 4ダメ → 深度+1
            yield return DeRise(1);
            yield return DeRise(1);
            yield return DeRise(1);
            yield return DeRise(2);
            yield return DeRise(2);
            yield return DeRise(2);
            yield return DeRise(3);
            yield return DeRise(3);
            yield return DeRise(3);

            // Card41-49 : DepthSink (1010) 4ダメ → 深度-1
            yield return DeSink(1);
            yield return DeSink(1);
            yield return DeSink(1);
            yield return DeSink(2);
            yield return DeSink(2);
            yield return DeSink(2);
            yield return DeSink(3);
            yield return DeSink(3);
            yield return DeSink(3);

            // Card50-55 : DepthSetBind (0001) → IceCardCatalog 側

            // Card56-59 : Overload (1011) 9ダメ + 被ダメ2倍
            yield return Overload(3);
            yield return Overload(3);
            yield return Overload(5);
            yield return Overload(5);

            // Card60-65 : DamageShare (1002) ダメージ共有 + 自身に+5税
            yield return DShare(2);
            yield return DShare(2);
            yield return DShare(3);
            yield return DShare(3);
            yield return DShare(4);
            yield return DShare(4);

            // Card66-71 : Pay3Draw3 (1017) 自分3ダメ → 3ドロー
            yield return Pay3Draw3(1);
            yield return Pay3Draw3(1);
            yield return Pay3Draw3(2);
            yield return Pay3Draw3(2);
            yield return Pay3Draw3(3);
            yield return Pay3Draw3(3);

            // Card72-73 : HealSum (1003) 5回復 + 和で追加5回復
            yield return HSum(1);
            yield return HSum(1);

            // Card74-79 : HealMul (1004) 5回復 + 積で相手5ダメ
            yield return HMul(2);
            yield return HMul(2);
            yield return HMul(3);
            yield return HMul(3);
            yield return HMul(4);
            yield return HMul(4);

            // Card80-83 : HealSumDraw (1018) 7回復 + 和で2ドロー
            yield return HSumDraw(1);
            yield return HSumDraw(1);
            yield return HSumDraw(2);
            yield return HSumDraw(2);

            // Card84-87 : HealConvert (1005) 回復変換ウィンドウ
            yield return HConvert(1);
            yield return HConvert(1);
            yield return HConvert(2);
            yield return HConvert(2);

            // Card88-91 : Dot (1006) DoT3ターン + 相手被ダメ+2
            yield return Dot(3);
            yield return Dot(3);
            yield return Dot(4);
            yield return Dot(4);

            // Card92-95 : Reflect (1007) 反射変換
            yield return DReflect(1, 10);
            yield return DReflect(1, 10);
            yield return DReflect(4, 20);
            yield return DReflect(4, 20);

            // Card96-98 : Lock (0003) → IceCardCatalog 側

            // Card99 : OutAllDrawAll (1019) 全捨て → 捨てた枚数ドロー
            yield return OutADrawA(3);

            // Card100 : FieldCountStrike (1020) 場の枚数×1ダメ → ターゲット×5の自傷
            yield return FStrike(3);
        }

        private static CardDefinition Strike(int number)
        {
            var effect1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(5),
                ActorType.Opponent,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition>{},
                HpChangeAmountSource.Definition);
            var effect2 = new DrawEffectDefinition(
                new Draw(1),
                ActorType.Self,
                DrawSource.Card,
                new List<PostProcessEffect> { },
                new List<IEffectCondition>
                {
                    new DepthBiggerCondition(new DepthLevel(2))
                });
            return new CardDefinition(
                new CardNumber(number),
                "Strike",
                new List<EffectDefinition> { effect1, effect2 },
                CardDestination.Field);
        }
        private static CardDefinition DShare(int number)
        {
            var re1 = new DamageShareReaction(new HpChangeAmount(5));
            var acef1 = new ActiveEffectDefinition(
                new List<EffectDefinition> { },
                300,
                EffectTrigger.DamageCalculation,
                new List<IActiveEffectCondition>
                {
                    new HpChangeTargetEqualOwner()
                },
                new List<IEffectModifier> { },
                new TurnLifetimeDefinition(1, TurnType.Own),
                new List<IActiveEffectReaction> { re1 },
                new List<IActionLegalityFilter> { },
                "DamageShare");
            return new CardDefinition(
                new CardNumber(number),
                "DShare",
                new List<EffectDefinition>
                {
                    new AddActiveEffectDefinition(
                        acef1,
                        new List<IEffectCondition> { })
                },
                CardDestination.Field);
        }

        private static CardDefinition HSum(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(5),
                ActorType.Self,
                HpChangeSource.Card,
                HpChangeKind.Heal,
                new List<IEffectCondition> { },
                HpChangeAmountSource.Definition);
            var eff2 = new DealHpValueEffectDefinition(
                new HpChangeAmount(5),
                ActorType.Self,
                HpChangeSource.Card,
                HpChangeKind.Heal,
                new List<IEffectCondition>
                {
                    new AppliedSum()
                },
                HpChangeAmountSource.Definition);
            return new CardDefinition(
                new CardNumber(number),
                "HSum",
                new List<EffectDefinition> { eff1 },
                new List<EffectDefinition> { eff2 },
                CardDestination.Field);
        }
        private static CardDefinition HMul(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(5),
                ActorType.Self,
                HpChangeSource.Card,
                HpChangeKind.Heal,
                new List<IEffectCondition> { },
                HpChangeAmountSource.Definition);
            var eff2 = new DealHpValueEffectDefinition(
                new HpChangeAmount(5),
                ActorType.Opponent,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition>
                {
                    new AppliedMul()
                },
                HpChangeAmountSource.Definition);
            return new CardDefinition(
                new CardNumber(number),
                "HMul",
                new List<EffectDefinition> { eff1 },
                new List<EffectDefinition> { eff2 },
                CardDestination.Field);
        }

        private static CardDefinition HConvert(int number)
        {
            var rea = new HealConvertReaction();
            var aeff = new ActiveEffectDefinition(
                new List<EffectDefinition> { },
                450,
                EffectTrigger.DamageCalculation,
                new List<IActiveEffectCondition>
                {
                    new HpChangeTargetEqualOwner()
                },
                new List<IEffectModifier>
                {
                    new NullifyDamageModifier()
                },
                new TurnLifetimeDefinition(1, TurnType.Own),
                new List<IActiveEffectReaction> { rea },
                new List<IActionLegalityFilter> { },
                "HealConvert");
            var eff = new AddActiveEffectDefinition(
                aeff,
                new List<IEffectCondition>{});
            return new CardDefinition(
                new CardNumber(number),
                "HConvert",
                new List<EffectDefinition> { eff },
                CardDestination.Field);
        }

        private static CardDefinition Dot(int number)
        {
            var mod = new AddSingleDamageEffectModifier(new HpChangeAmount(2));
            var tri = new DealHpValueEffectDefinition(
                new HpChangeAmount(5),
                ActorType.Opponent,
                HpChangeSource.FieldEffect,
                HpChangeKind.Damage,
                new List<IEffectCondition> { },
                HpChangeAmountSource.Definition);
            var aeff1 = new ActiveEffectDefinition(
                new List<EffectDefinition> { tri },
                50,
                EffectTrigger.TurnEnd,
                new List<IActiveEffectCondition>
                {
                    new TurnOwnerIsOpponent()
                },
                new List<IEffectModifier> { },
                new TurnLifetimeDefinition(3, TurnType.Opponent),
                new List<IActiveEffectReaction> { },
                new List<IActionLegalityFilter> { },
                "DotDamage");
            var aeff2 = new ActiveEffectDefinition(
                new List<EffectDefinition> { },
                50,
                EffectTrigger.DamageCalculation,
                new List<IActiveEffectCondition>
                {
                    new HpChangeTargetEqualOpponent()
                },
                new List<IEffectModifier> { mod },
                new TurnLifetimeDefinition(3, TurnType.Opponent),
                new List<IActiveEffectReaction> { },
                new List<IActionLegalityFilter> { },
                "DamageTakenUp");
            var eff1 = new AddActiveEffectDefinition(
                aeff1, new List<IEffectCondition> { });
            var eff2 = new AddActiveEffectDefinition(
                aeff2, new List<IEffectCondition> { });
            return new CardDefinition(
                new CardNumber(number),
                "Dot",
                new List<EffectDefinition> { eff1, eff2 },
                CardDestination.Field);
        }

        private static CardDefinition DReflect(int number, int max)
        {
            var re1 = new DamageReflectReaction(max);
            var acef1 = new ActiveEffectDefinition(
                new List<EffectDefinition> { },
                400,
                EffectTrigger.DamageCalculation,
                new List<IActiveEffectCondition>
                {
                    new HpChangeTargetEqualOwner()
                },
                new List<IEffectModifier> 
                { 
                    new NullifyDamageModifier()
                },
                new TurnLifetimeDefinition(1, TurnType.Own),
                new List<IActiveEffectReaction> { re1 },
                new List<IActionLegalityFilter> { },
                "DamageReflection");
            return new CardDefinition(
                new CardNumber(number),
                "DReflect",
                new List<EffectDefinition>
                {
                    new AddActiveEffectDefinition(
                        acef1,
                        new List<IEffectCondition> { })
                },
                CardDestination.Field);
        }

        private static CardDefinition DParity(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(5),
                ActorType.Opponent,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition>
                {
                    new OddFieldTop()
                },
                HpChangeAmountSource.Definition);
            var eff2 = new DealHpValueEffectDefinition(
                new HpChangeAmount(5),
                ActorType.Self,
                HpChangeSource.Card,
                HpChangeKind.Heal,
                new List<IEffectCondition>
                {
                    new EvenFieldTop()
                },
                HpChangeAmountSource.Definition);
            return new CardDefinition(
                new CardNumber(number),
                "DParity",
                new List<EffectDefinition> { eff1, eff2 },
                CardDestination.Field);
        }

        private static CardDefinition DeRise(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(4),
                ActorType.Opponent,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition> { },
                HpChangeAmountSource.Definition);
            var eff2 = new DepthShiftEffectDefinition(
                DepthChangeSource.Card,
                new DepthShiftStep(1, DepthDirection.Dive),
                new List<IEffectCondition> { });
            return new CardDefinition(
                new CardNumber(number),
                "DeRise",
                new List<EffectDefinition>
                {
                    eff1, eff2
                },
                CardDestination.Field);
        }
        private static CardDefinition DeSink(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(4),
                ActorType.Opponent,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition> { },
                HpChangeAmountSource.Definition);
            var eff2 = new DepthShiftEffectDefinition(
                DepthChangeSource.Card,
                new DepthShiftStep(1, DepthDirection.Surface),
                new List<IEffectCondition> { });
            return new CardDefinition(
                new CardNumber(number),
                "DeSink",
                new List<EffectDefinition>
                {
                    eff1, eff2
                },
                CardDestination.Field);
        }

        private static CardDefinition Overload(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(9),
                ActorType.Opponent,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition> { },
                HpChangeAmountSource.Definition);
            var aeef2 = new ActiveEffectDefinition(
                new List<EffectDefinition> { },
                100,
                EffectTrigger.DamageCalculation,
                new List<IActiveEffectCondition>
                {
                    new HpChangeTargetEqualOwner()
                },
                new List<IEffectModifier>
                {
                    new DoubleDamageModifier()
                },
                new TurnLifetimeDefinition(1, TurnType.Own),
                new List<IActiveEffectReaction> { },
                new List<IActionLegalityFilter> { },
                "DoubleDamageModifier");
            var eff2 = new AddActiveEffectDefinition(
                aeef2,
                new List<IEffectCondition> { });
            return new CardDefinition(
                new CardNumber(number),
                "Overload",
                new List<EffectDefinition> { eff1, eff2 },
                CardDestination.Field);
        }

        private static CardDefinition BStrike(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(5),
                ActorType.Self,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition> { },
                HpChangeAmountSource.Definition);
            var eff2 = new DrawEffectDefinition(
                new Draw(2),
                ActorType.Self,
                DrawSource.Card,
                new List<PostProcessEffect> { },
                new List<IEffectCondition> { });
            return new CardDefinition(
                new CardNumber(number),
                "BStrike",
                new List<EffectDefinition> { eff1, eff2 },
                CardDestination.DeckBottom);
        }

        private static CardDefinition Out2Draw2(int number)
        {
            var eff1 = new DiscardEffectDefinition(
                ActorType.Self,
                2,
                DiscardSource.Card,
                DiscardAmountSource.Definition,
                new List<PostProcessEffect> { },
                new List<IEffectCondition> { });
            var eff2 = new DrawEffectDefinition(
                new Draw(2),
                ActorType.Self,
                DrawSource.Card,
                new List<PostProcessEffect> { },
                new List<IEffectCondition> { });
            var eff3 = new DrawEffectDefinition(
                new Draw(2),
                ActorType.Self,
                DrawSource.Card,
                new List<PostProcessEffect> { },
                new List<IEffectCondition>
                {
                    new AppliedSum()
                });
            return new CardDefinition(
                new CardNumber(number),
                "Out2Draw2",
                new List<EffectDefinition> { eff1, eff2 },
                new List<EffectDefinition> { eff3 },
                CardDestination.Field);
        }

        private static CardDefinition Out2Draw3(int number)
        {
            var eff1 = new DiscardEffectDefinition(
                ActorType.Self,
                2,
                DiscardSource.Card,
                DiscardAmountSource.Definition,
                new List<PostProcessEffect> { },
                new List<IEffectCondition> { });
            var eff2 = new DrawEffectDefinition(
                new Draw(3),
                ActorType.Self,
                DrawSource.Card,
                new List<PostProcessEffect> { },
                new List<IEffectCondition> { });
            return new CardDefinition(
                new CardNumber(number),
                "Out2Draw3",
                new List<EffectDefinition> { eff1, eff2 },
                CardDestination.Field);
        }

        private static CardDefinition Draw3Cost(int number)
        {
            var eff1 = new DrawEffectDefinition(
                new Draw(3),
                ActorType.Self,
                DrawSource.Card,
                new List<PostProcessEffect> { },
                new List<IEffectCondition> { });
            var eff2 = new DealHpValueEffectDefinition(
                new HpChangeAmount(0),
                ActorType.Self,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition> { },
                HpChangeAmountSource.HandCount);
            return new CardDefinition(
                new CardNumber(number),
                "Draw3Cost",
                new List<EffectDefinition> { eff1, eff2 },
                CardDestination.Field);
        }

        private static CardDefinition DeShift2(int number)
        {
            var eff1 = new DepthMoveChoiceEffectDefinition(
                DepthChangeSource.Card,
                2,
                new List<IEffectCondition> { });
            var eff2 = new DealHpValueEffectDefinition(
                new HpChangeAmount(0),
                ActorType.Self,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition> { },
                HpChangeAmountSource.Depth);
            return new CardDefinition(
                new CardNumber(number),
                "DeShift2",
                new List<EffectDefinition> { eff1, eff2 },
                CardDestination.Field);
        }

        private static CardDefinition Pay3Draw3(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(3),
                ActorType.Self,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition> { },
                HpChangeAmountSource.Definition);
            var eff2 = new DrawEffectDefinition(
                new Draw(3),
                ActorType.Self,
                DrawSource.Card,
                new List<PostProcessEffect>(),
                new List<IEffectCondition>());
            return new CardDefinition(
                new CardNumber(number),
                "Pay3Draw3",
                new List<EffectDefinition> { eff1, eff2 },
                CardDestination.Field);
        }

        private static CardDefinition HSumDraw(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(7),
                ActorType.Self,
                HpChangeSource.Card,
                HpChangeKind.Heal,
                new List<IEffectCondition> { },
                HpChangeAmountSource.Definition);
            var eff2 = new DrawEffectDefinition(
                new Draw(2),
                ActorType.Self,
                DrawSource.Card,
                new List<PostProcessEffect>(),
                new List<IEffectCondition>
                {
                    new AppliedSum()
                });
            return new CardDefinition(
                new CardNumber(number),
                "HSumDraw",
                new List<EffectDefinition> { eff1 },
                new List<EffectDefinition> { eff2 },
                CardDestination.Field);
        }

        private static CardDefinition OutADrawA(int number)
        {
            var eff1 = new DiscardEffectDefinition(
                ActorType.Self,
                0,
                DiscardSource.Card,
                DiscardAmountSource.HandCount,
                new List<PostProcessEffect>
                {
                    new DiscardAmountDraw(ActorType.Self)
                },
                new List<IEffectCondition>());
            return new CardDefinition(
                new CardNumber(number),
                "OutADrawA",
                new List<EffectDefinition> { eff1 },
                CardDestination.Field);
        }

        private static CardDefinition FStrike(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(number),
                ActorType.Opponent,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition>(),
                HpChangeAmountSource.FieldStack);
            var eff2 = new DealHpValueEffectDefinition(
                new HpChangeAmount(0),
                ActorType.Self,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition>(),
                HpChangeAmountSource.TargetMul5);
            return new CardDefinition(
                new CardNumber(number),
                "FStrike",
                new List<EffectDefinition> { eff1, eff2 },
                CardDestination.Field);
        }
    }
}
