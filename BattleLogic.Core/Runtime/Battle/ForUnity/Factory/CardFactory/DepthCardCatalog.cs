using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.Cards.Effects.ActiveEffect.ActionFilter;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeDefinition;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.CardUse.EffectProcessing.DepthChangeProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Runtime.Cards.Effects.ActiveEffect.EffectModifier.MarkModifier;
using BattleLogic.Core.Runtime.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Runtime.Cards.Effects.DealClaimMark;
using BattleLogic.Core.Runtime.Cards.Effects.PostEffect;
using BattleLogic.Core.Runtime.CardUse.EffectProcessing.ClaimMarkProcessing;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
namespace BattleLogic.Core.Battle.ForUnity.Factory.CardFactory
{
    internal class DepthCardCatalog
    {
        public static IEnumerable<CardDefinition> CreateAll()
        {
            // 主力 (52枚)
            // Strike (打撃): 16枚 (1〜4 を各4枚)
            yield return Strike(1);
            yield return Strike(1);
            yield return Strike(1);
            yield return Strike(1);
            yield return Strike(2);
            yield return Strike(2);
            yield return Strike(2);
            yield return Strike(2);
            yield return Strike(3);
            yield return Strike(3);
            yield return Strike(3);
            yield return Strike(3);
            yield return Strike(4);
            yield return Strike(4);
            yield return Strike(4);
            yield return Strike(4);

            // Draw (補給): 10枚 (1・4 を各2枚 / 2・3 を各3枚)
            yield return Draw(1);
            yield return Draw(1);
            yield return Draw(2);
            yield return Draw(2);
            yield return Draw(2);
            yield return Draw(3);
            yield return Draw(3);
            yield return Draw(3);
            yield return Draw(4);
            yield return Draw(4);

            // Heal (治癒): 8枚 (1〜4 を各2枚)
            yield return Heal(1);
            yield return Heal(1);
            yield return Heal(2);
            yield return Heal(2);
            yield return Heal(3);
            yield return Heal(3);
            yield return Heal(4);
            yield return Heal(4);

            // Resonance (共鳴の要): 10枚 (1・4 を各2枚 / 2・3 を各3枚)
            yield return Resonance(1);
            yield return Resonance(1);
            yield return Resonance(2);
            yield return Resonance(2);
            yield return Resonance(2);
            yield return Resonance(3);
            yield return Resonance(3);
            yield return Resonance(3);
            yield return Resonance(4);
            yield return Resonance(4);

            // Swap (入れ替え): 8枚 (1・2 を各3枚 / 3 を2枚)
            yield return Swap(1);
            yield return Swap(1);
            yield return Swap(1);
            yield return Swap(2);
            yield return Swap(2);
            yield return Swap(2);
            yield return Swap(3);
            yield return Swap(3);

            // 移動 (32枚)
            // Dive (潜行): 8枚 (1〜4 を各2枚)
            yield return Dive(1);
            yield return Dive(1);
            yield return Dive(2);
            yield return Dive(2);
            yield return Dive(3);
            yield return Dive(3);
            yield return Dive(4);
            yield return Dive(4);

            // Surface (浮上): 8枚 (1〜4 を各2枚)
            yield return Surface(1);
            yield return Surface(1);
            yield return Surface(2);
            yield return Surface(2);
            yield return Surface(3);
            yield return Surface(3);
            yield return Surface(4);
            yield return Surface(4);

            // Ebb (潮目・潜): 6枚 (1〜4 を各1枚 / 5 を2枚)
            yield return Ebb(1);
            yield return Ebb(2);
            yield return Ebb(3);
            yield return Ebb(4);
            yield return Ebb(5);
            yield return Ebb(5);

            // Flow (潮目・浮): 6枚 (1 を2枚 / 2〜5 を各1枚)
            yield return Flow(1);
            yield return Flow(1);
            yield return Flow(2);
            yield return Flow(3);
            yield return Flow(4);
            yield return Flow(5);

            // Abyss (深淵の扉): 4枚 (4・5 を各2枚)
            yield return Abyss(4);
            yield return Abyss(4);
            yield return Abyss(5);
            yield return Abyss(5);

            // 印 (12枚)
            // MClaim (印奪い): 4枚 (2〜5 を各1枚)
            yield return MClaim(2);
            yield return MClaim(3);
            yield return MClaim(4);
            yield return MClaim(5);

            // MProtect (印守り): 4枚 (1〜4 を各1枚)
            yield return MProtect(1);
            yield return MProtect(2);
            yield return MProtect(3);
            yield return MProtect(4);

            // MStrike (印読み): 4枚 (2〜5 を各1枚)
            yield return MStrike(2);
            yield return MStrike(3);
            yield return MStrike(4);
            yield return MStrike(5);

            // 0の札・深層の仕上げ (10枚)
            // Brank (空白): 4枚 (0 を4枚)
            yield return Brank(0);
            yield return Brank(0);
            yield return Brank(0);
            yield return Brank(0);

            // DeStrike (深撃): 6枚 (3〜5 を各2枚)
            yield return DeStrike(3);
            yield return DeStrike(3);
            yield return DeStrike(4);
            yield return DeStrike(4);
            yield return DeStrike(5);
            yield return DeStrike(5);
        }

        private static CardDefinition Strike(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(4),
                ActorType.Opponent,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition> { },
                HpChangeAmountSource.Definition);
            var eff2 = new DealHpValueEffectDefinition(
                new HpChangeAmount(3),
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
                "Strike",
                new List<EffectDefinition> { eff1 },
                new List<EffectDefinition> { eff2 },
                CardDestination.Field);
        }

        private static CardDefinition Draw(int number)
        {
            var eff1 = new DrawEffectDefinition(
                new Draw(1),
                ActorType.Self,
                DrawSource.Card,
                new List<PostProcessEffect>(),
                new List<IEffectCondition>());
            var eff2 = new DrawEffectDefinition(
                new Draw(1),
                ActorType.Self,
                DrawSource.Card,
                new List<PostProcessEffect>(),
                new List<IEffectCondition>
                {
                    new AppliedSum()
                });
            return new CardDefinition(
                new CardNumber(number),
                "Draw",
                new List<EffectDefinition> { eff1 },
                new List<EffectDefinition> { eff2 },
                CardDestination.Field);
        }

        private static CardDefinition Heal(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(4),
                ActorType.Self,
                HpChangeSource.Card,
                HpChangeKind.Heal,
                new List<IEffectCondition>(),
                HpChangeAmountSource.Definition);
            var riderEff2 = new DealHpValueEffectDefinition(
                new HpChangeAmount(3),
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
                "Heal",
                new List<EffectDefinition> { eff1 },
                new List<EffectDefinition> { riderEff2 },
                CardDestination.Field);
        }

        // 共鳴の要: 2ダメ / 和: 1ドロー / 積: 3ダメ / 差: 深度+1
        private static CardDefinition Resonance(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(2),
                ActorType.Opponent,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition>(),
                HpChangeAmountSource.Definition);
            var riderSum = new DrawEffectDefinition(
                new Draw(1),
                ActorType.Self,
                DrawSource.Card,
                new List<PostProcessEffect>(),
                new List<IEffectCondition>
                {
                    new AppliedSum()
                });
            var riderMul = new DealHpValueEffectDefinition(
                new HpChangeAmount(3),
                ActorType.Opponent,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition>
                {
                    new AppliedMul()
                },
                HpChangeAmountSource.Definition);
            var riderSub = new DepthShiftEffectDefinition(
                DepthChangeSource.Card,
                new DepthShiftStep(1, DepthDirection.Dive),
                new List<IEffectCondition>
                {
                    new AppliedSub()
                });
            return new CardDefinition(
                new CardNumber(number),
                "Resonance",
                new List<EffectDefinition> { eff1 },
                new List<EffectDefinition> { riderSum, riderMul, riderSub },
                CardDestination.Field);
        }
        // 入れ替え: 2枚捨てて2ドロー / 和: +1ドロー
        private static CardDefinition Swap(int number)
        {
            var eff1 = new DiscardEffectDefinition(
                ActorType.Self,
                2,
                DiscardSource.Card,
                DiscardAmountSource.Definition,
                new List<PostProcessEffect>(),
                new List<IEffectCondition>());
            var eff2 = new DrawEffectDefinition(
                new Draw(2),
                ActorType.Self,
                DrawSource.Card,
                new List<PostProcessEffect>(),
                new List<IEffectCondition>());
            var riderSum = new DrawEffectDefinition(
                new Draw(1),
                ActorType.Self,
                DrawSource.Card,
                new List<PostProcessEffect>(),
                new List<IEffectCondition>
                {
                    new AppliedSum()
                });
            return new CardDefinition(
                new CardNumber(number),
                "Swap",
                new List<EffectDefinition> { eff1, eff2 },
                new List<EffectDefinition> { riderSum },
                CardDestination.Field);
        }
        // 潜行: 深度+1(無条件) / 差: さらに+1
        private static CardDefinition Dive(int number)
        {
            var eff1 = new DepthShiftEffectDefinition(
                DepthChangeSource.Card,
                new DepthShiftStep(1, DepthDirection.Dive),
                new List<IEffectCondition>());
            var riderSub = new DepthShiftEffectDefinition(
                DepthChangeSource.Card,
                new DepthShiftStep(1, DepthDirection.Dive),
                new List<IEffectCondition>
                {
                    new AppliedSub()
                });
            return new CardDefinition(
                new CardNumber(number),
                "Dive",
                new List<EffectDefinition> { eff1 },
                new List<EffectDefinition> { riderSub },
                CardDestination.Field);
        }
        // 浮上: 深度−1(無条件) / 差: 3回復
        private static CardDefinition Surface(int number)
        {
            var eff1 = new DepthShiftEffectDefinition(
                DepthChangeSource.Card,
                new DepthShiftStep(1, DepthDirection.Surface),
                new List<IEffectCondition>());
            var riderSub = new DealHpValueEffectDefinition(
                new HpChangeAmount(3),
                ActorType.Self,
                HpChangeSource.Card,
                HpChangeKind.Heal,
                new List<IEffectCondition>
                {
                    new AppliedSub()
                },
                HpChangeAmountSource.Definition);
            return new CardDefinition(
                new CardNumber(number),
                "Surface",
                new List<EffectDefinition> { eff1 },
                new List<EffectDefinition> { riderSub },
                CardDestination.Field);
        }
        // 潮目・潜: 3ダメ / 差: 深度+1
        private static CardDefinition Ebb(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(3),
                ActorType.Opponent,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition>(),
                HpChangeAmountSource.Definition);
            var riderSub = new DepthShiftEffectDefinition(
                DepthChangeSource.Card,
                new DepthShiftStep(1, DepthDirection.Dive),
                new List<IEffectCondition>
                {
                    new AppliedSub()
                });
            return new CardDefinition(
                new CardNumber(number),
                "Ebb",
                new List<EffectDefinition> { eff1 },
                new List<EffectDefinition> { riderSub },
                CardDestination.Field);
        }
        // 潮目・浮: 3ダメ / 差: 深度−1
        private static CardDefinition Flow(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(3),
                ActorType.Opponent,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition>(),
                HpChangeAmountSource.Definition);
            var riderSub = new DepthShiftEffectDefinition(
                DepthChangeSource.Card,
                new DepthShiftStep(1, DepthDirection.Surface),
                new List<IEffectCondition>
                {
                    new AppliedSub()
                });
            return new CardDefinition(
                new CardNumber(number),
                "Flow",
                new List<EffectDefinition> { eff1 },
                new List<EffectDefinition> { riderSub },
                CardDestination.Field);
        }
        // 深淵の扉: 深度+3、自分に「深度×2」ダメ
        private static CardDefinition Abyss(int number)
        {
            var eff1 = new DepthShiftEffectDefinition(
                DepthChangeSource.Card,
                new DepthShiftStep(3, DepthDirection.Dive),
                new List<IEffectCondition>());
            var eff2 = new DealHpValueEffectDefinition(
                new HpChangeAmount(2),
                ActorType.Self,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition>(),
                HpChangeAmountSource.DepthTimesValue);
            return new CardDefinition(
                new CardNumber(number),
                "Abyss",
                new List<EffectDefinition> { eff1, eff2 },
                CardDestination.Field);
        }

        private static CardDefinition MClaim(int number)
        {
            var eff1 = new ClaimMarkEffectDefinition(
                new DepthLevel(1),
                MarkRequestSource.CurrentDepth,
                new List<IEffectCondition>
                {
                    new DepthBiggerCondition(new DepthLevel(3))
                });
            return new CardDefinition(
                new CardNumber(number),
                "Claim",
                new List<EffectDefinition>(),
                new List<EffectDefinition> { eff1 },
                CardDestination.Field);
        }

        private static CardDefinition MProtect(int number)
        {
            var aeff = new ActiveEffectDefinition(
                    new List<EffectDefinition>(),
                    500,
                    EffectTrigger.MarkTake,
                    new List<IActiveEffectCondition>(),
                    new List<IEffectModifier> 
                    { 
                        new ClaimOnlyMarkProtection() 
                    },
                    new TurnLifetimeDefinition(1, TurnType.Opponent),
                    new List<IActiveEffectReaction>(),
                    new List<IActionLegalityFilter>(),
                    "MProtect");
            var eff1 = new AddActiveEffectDefinition(
                aeff,
                new List<IEffectCondition>());
            
            var riderSum = new DrawEffectDefinition(
                new Draw(1),
                ActorType.Self,
                DrawSource.Card,
                new List<PostProcessEffect>(),
                new List<IEffectCondition>
                {
                    new AppliedSum()
                });
            return new CardDefinition(
                new CardNumber(number),
                "MProtect",
                new List<EffectDefinition> { eff1 },
                new List<EffectDefinition> { riderSum },
                CardDestination.Field);
        }

        private static CardDefinition MStrike(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(2),
                ActorType.Opponent,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition>(),
                HpChangeAmountSource.OwnMarkCountTimesValue);
            return new CardDefinition(
                new CardNumber(number),
                "MStrike",
                new List<EffectDefinition> { eff1 },
                CardDestination.Field);
        }

        private static CardDefinition Brank(int number)
        {
            var eff1 = new DepthMoveChoiceEffectDefinition(
               DepthChangeSource.Card,
               1,
               new List<IEffectCondition> { });
            var riderSub = new DrawEffectDefinition(
                new Draw(1),
                ActorType.Self,
                DrawSource.Card,
                new List<PostProcessEffect>(),
                new List<IEffectCondition>
                {
                    new AppliedSub()
                });
            return new CardDefinition(
                new CardNumber(number),
                "Brank",
                new List<EffectDefinition> { eff1 },
                new List<EffectDefinition> { riderSub },
                CardDestination.Field);
        }

        private static CardDefinition DeStrike(int number)
        {
            var eff1 = new DealHpValueEffectDefinition(
                new HpChangeAmount(3),
                ActorType.Opponent,
                HpChangeSource.Card,
                HpChangeKind.Damage,
                new List<IEffectCondition>
                {
                    new DepthBiggerCondition(new DepthLevel(3))
                },
                HpChangeAmountSource.DepthTimesValue);
            return new CardDefinition(
                new CardNumber(number),
                "DeStrike",
                new List<EffectDefinition>(),
                new List<EffectDefinition> { eff1 },
                CardDestination.Field);
        }
    }
}
