using System;
using System.Collections.Generic;
using System.IO;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.EffectApplyResult;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Cards.Effects.EffectCondition;

using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.Runtime.Cards.Effects.PostEffect;
using BattleLogic.Core.Runtime.Depth.DepthReach;
namespace BattleLogic.Core.CardUse.EffectProcessing.DepthShiftProcessing
{
    internal class DepthShiftService : IDepthShiftService
    {
        public DepthAscendService DepthAscendService { get; }
        public DepthShiftService(DepthAscendService depthAscendService)
        {
            DepthAscendService = depthAscendService;
        }
        public DepthApplyResult Apply(
            DepthShiftEffectDefinition shiftEffectDefinition, 
            EffectResolutionContext context)
        {
            var currentDepth = context.DepthAtUse;
            var shiftDepth = shiftEffectDefinition.Step.Direction switch
            {
                DepthDirection.Dive => context.BattleState.Depth.AddDepthValue(
                    shiftEffectDefinition.Step.Value),
                DepthDirection.Surface => context.BattleState.Depth.DecreaseDepthValue(
                    shiftEffectDefinition.Step.Value),
                _ => throw new NotSupportedException()
            };

            var ascendResult = DepthAscendService.OnDepthChanged(
                currentDepth, shiftDepth, context.BattleActor, context.BattleState);

            context.BattleState.ApplyDepth(ascendResult.DepthResult);
            var followUps = new List<EffectDefinition> { };
            followUps.AddRange(ascendResult.EffectDefinitions);

            
            return new DepthApplyResult(
                currentDepth, 
                new DepthLevel(shiftEffectDefinition.Step.Value),
                ascendResult.DepthResult,
                new DepthChangedEvent(
                    context.BattleState.CurrentTurn,
                    context.BattleActor,
                    currentDepth.Value,
                    ascendResult.DepthResult.Value),
                followUps);
        }
    }
}
