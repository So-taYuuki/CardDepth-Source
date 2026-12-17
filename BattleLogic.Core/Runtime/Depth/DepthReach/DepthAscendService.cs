using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Runtime.Cards.Effects.ActiveEffect.EffectModifier.MarkModifier;
using BattleLogic.Core.Runtime.Cards.Effects.PostEffect;
using BattleLogic.Core.Runtime.CardUse.EffectProcessing.ClaimMarkProcessing;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Depth.DepthReach
{
    /// <summary>
    /// 深度が変わった際の処理をまとめたサービス
    ///     -> Depthの上限を設定
    /// </summary>
    internal class DepthAscendService
    {
        private readonly int _maxDepth;
        private readonly MarkProtectionChecker _checker;
        public DepthAscendService(int maxDepth, MarkProtectionChecker checker) 
        { _maxDepth = maxDepth; _checker = checker; }
        public DepthAscendResult OnDepthChanged(
            DepthLevel beforeDepth,
            DepthLevel afterDepth,
            BattleActor user,
            BattleState battleState)
        {
            var applyDepth = afterDepth;
            if(afterDepth.Value > _maxDepth) { applyDepth = afterDepth.ChangeDepthValue(_maxDepth); }

            if(applyDepth.Value <= beforeDepth.Value)
            {
                return new DepthAscendResult(
                    applyDepth,
                    new List<EffectDefinition>());
            }

            for (int d = beforeDepth.Value + 1; d <= applyDepth.Value; d++)
            {
                //protectされているか確認してから
                if (!_checker.IsProtected(battleState, new DiveMarkTake(d, user, battleState.BreakThroughState.OwnOf(d)))
                .WasProtected)
                {
                    battleState.BreakThroughState.Mark(d, user);
                }
            }

            var bonusDraw = new List<EffectDefinition> { new DrawEffectDefinition(
                        new Draw(2),
                        ActorType.Self,
                        DrawSource.DepthRule,
                        new List<PostProcessEffect>(),
                        new List<IEffectCondition>{}) };
            return battleState.DepthReachState
                .TryMarkFirstReached(applyDepth.Value)
                ? new DepthAscendResult(applyDepth, bonusDraw)
                : new DepthAscendResult(applyDepth, new List<EffectDefinition>());
        }
    }
}
