using System;
using System.Collections.Generic;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.Cards.Effects.ActiveEffect.ActionFilter;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeDefinition;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DestinationModifier;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.TargetModifier;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction;
using BattleLogic.Core.CardUse.EffectProcessing.ActiveEffectProcessing;
using BattleLogic.Core.Rule.TargetNumber;
using BattleLogic.Core.Cards.Effects.EffectCondition;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.Depth;
using BattleLogic.Core.CardUse.EffectProcessing.DepthChangeProcessing;
using BattleLogic.Core.Runtime.Cards.Effects.ActiveEffect.EffectLifetimeInstance;
namespace BattleLogic.Core.Battle.ForUnity.Factory.CardFactory
{
    internal class IceCardCatalog
    {
        public static IEnumerable<CardDefinition> CreateAll() => CreateAll(maxDepth: 4);

        /// <summary>
        /// 最大深度が浅い遭遇用(2026-12-01・Web 版のステージ1・本人の「任せる」で Claude)。
        /// DeBind は「深度を自分の数字にする」ので、最大深度を超える数字の札は、札は 4 なのに深度は切り詰められて 3 になる
        /// (<c>DepthAscendService</c>)。文面と動きがずれないよう、超える札を最大深度の札に替える。**枚数と並びは変えない。**
        /// </summary>
        public static IEnumerable<CardDefinition> CreateAll(int maxDepth)
        {
            // Card50-55 : DepthSetBind 深度=自身値 + 同数字縛り
            yield return DeBind(Math.Min(2, maxDepth));
            yield return DeBind(Math.Min(2, maxDepth));
            yield return DeBind(Math.Min(3, maxDepth));
            yield return DeBind(Math.Min(3, maxDepth));
            yield return DeBind(Math.Min(4, maxDepth));
            yield return DeBind(Math.Min(4, maxDepth));

            // Card96-98 : Lock FieldTop凍結(S=5・3ターン)
            yield return DeLock(5);
            yield return DeLock(5);
            yield return DeLock(5);
        }

        private static CardDefinition DeLock(int number)
        {
            var modifyEffect = new ActiveEffectDefinition(
                new List<EffectDefinition> { },
                600,
                EffectTrigger.DestinationResolution,
                new List<IActiveEffectCondition> { },
                new List<IEffectModifier>
                {
                    new FixDeckBottom()
                },
                new TurnLifetimeDefinition(3, TurnType.Opponent),
                new List<IActiveEffectReaction> { },
                new List<IActionLegalityFilter> { },
                "LockFieldNumber");
                
            return new CardDefinition(
                new CardNumber(number),
                "DeLock",
                new List<EffectDefinition>
                {
                    new AddActiveEffectDefinition(
                        modifyEffect,
                        new List<IEffectCondition>{})
                },
                CardDestination.Field);
        }

        private static CardDefinition DeBind(int number)
        {
            var eff1 = new DepthChangeEffectDefinition(
                new DepthLevel(number),
                DepthChangeSource.Card,
                new List<IEffectCondition>());
            var aeff1 = new ActiveEffectDefinition(
                new List<EffectDefinition> { },
                450,
                EffectTrigger.DepthReference,
                new List<IActiveEffectCondition>(),
                new List<IEffectModifier>(),
                new TurnLifetimeDefinition(1, TurnType.Own),
                new List<IActiveEffectReaction>(),
                new List<IActionLegalityFilter>
                {
                    new LockToNumberFilter(number)
                },
                "DepthSetBind");
            return new CardDefinition(
                new CardNumber(number),
                "DeBind",
                new List<EffectDefinition>
                {
                    eff1,
                    new AddActiveEffectDefinition(
                        aeff1,
                        new List<IEffectCondition> { })
                },
                CardDestination.Field);
        }
    }
}
