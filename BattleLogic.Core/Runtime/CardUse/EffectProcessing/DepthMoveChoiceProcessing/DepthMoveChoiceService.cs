using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.CardUse.EffectApplyResult;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Rule.TargetNumber;
using BattleLogic.Core.Runtime.Cards.Effects.PostEffect;
using BattleLogic.Core.Runtime.Depth.DepthReach;
using System;
using System.Collections.Generic;

namespace BattleLogic.Core.CardUse.EffectProcessing.DepthMoveChoiceProcessing
{
    internal class DepthMoveChoiceService : IDepthMoveChoiceService
    {
        public DepthAscendService DepthAscendService { get; }
        public DepthMoveChoiceService(DepthAscendService depthAscendService)
        {
            DepthAscendService = depthAscendService;
        }
        public DepthApplyResult Apply(
            DepthMoveChoiceEffectDefinition effect,
            EffectResolutionContext context,
            DepthDirectionAnswer answer)
        {
            var currentDepth = context.DepthAtUse;

            var shiftDepth = answer.Direction switch
            {
                DepthDirection.Dive => context.BattleState.Depth.AddDepthValue(
                    effect.StepCount),
                DepthDirection.Surface => context.BattleState.Depth.DecreaseDepthValue(
                    effect.StepCount),
                _ => throw new NotSupportedException()
            };

            var ascendResult = DepthAscendService.OnDepthChanged(
                currentDepth, shiftDepth, context.BattleActor, context.BattleState);

            context.BattleState.ApplyDepth(ascendResult.DepthResult);
            var followUps = new List<EffectDefinition> { };
            followUps.AddRange(ascendResult.EffectDefinitions);


            return new DepthApplyResult(
                currentDepth, 
                new DepthLevel(effect.StepCount), 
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