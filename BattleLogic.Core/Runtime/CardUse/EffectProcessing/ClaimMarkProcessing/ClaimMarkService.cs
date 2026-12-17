using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.EffectApplyResult;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Runtime.Battle.ForUnity.Event;
using BattleLogic.Core.Runtime.Cards.Effects.ActiveEffect.EffectModifier.MarkModifier;
using BattleLogic.Core.Runtime.Cards.Effects.DealClaimMark;
using BattleLogic.Core.Runtime.CardUse.EffectApplyResult;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.CardUse.EffectProcessing.ClaimMarkProcessing
{
    internal class ClaimMarkService : IClaimMarkService
    {
        private MarkProtectionChecker _checker;
        public ClaimMarkService(MarkProtectionChecker checker)
        {
            _checker = checker;
        }


        public ClaimMarkResult Apply(
            ClaimMarkEffectDefinition effect,
            EffectResolutionContext context)
        {
            //奪うMarkのvalueを確定
            var requestMark = effect.Source switch
            {
                MarkRequestSource.CurrentDepth => context.BattleState.Depth,
                MarkRequestSource.EffectDepth => effect.Value,
                _ => throw new NotSupportedException()
            };
            //深度の持ち主が自分じゃなければ自分に移す
            var previousOwner = context.BattleState.BreakThroughState.OwnOf(requestMark.Value);
            bool isClaimed = false;
            bool isProtected = false;

            //守られているか検査
            if(!_checker.IsProtected(context.BattleState, new ClaimMarkTake(requestMark.Value, context.BattleActor, previousOwner))
                .WasProtected)
            {
                if (previousOwner != null && previousOwner != context.BattleActor)
                {
                    context.BattleState.BreakThroughState.Mark(requestMark.Value, context.BattleActor);
                    isClaimed = true;
                    isProtected = false;
                }
            }
            else
            {
                isProtected = true;
            }

            return new ClaimMarkResult(
                previousOwner,
                requestMark,
                context.BattleActor,
                isClaimed,
                new MarkClaimedEvent(
                    context.BattleState.CurrentTurn,
                    context.BattleActor,
                    previousOwner,
                    requestMark.Value,
                    isClaimed,
                    isProtected),
                new List<EffectDefinition>());
        }
    }
}
                                                                                                                            