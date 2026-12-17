using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.CardUse.EffectApplyResult;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Runtime.Cards.Effects.PostEffect;
using BattleLogic.Core.Runtime.Depth.DepthReach;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace BattleLogic.Core.CardUse.EffectProcessing.DepthChangeProcessing
{
    internal class DepthChangeService : IDepthChangeService
    {
        public DepthAscendService DepthAscendService { get; }
        public DepthChangeService(DepthAscendService depthAscendService)
        {
            DepthAscendService = depthAscendService;
        }
        public DepthApplyResult Apply(
            DepthChangeEffectDefinition depthChangeEffectDefinition, 
            EffectResolutionContext context)
        {
            var currentDepth = context.DepthAtUse;
            var changedDepth = context.BattleState.Depth.ChangeDepthValue(depthChangeEffectDefinition.DepthNumber.Value);

            var ascendResult = DepthAscendService.OnDepthChanged(
                    currentDepth, changedDepth, context.BattleActor, context.BattleState);

            context.BattleState.ApplyDepth(ascendResult.DepthResult);
            var followUps = new List<EffectDefinition> { };
            followUps.AddRange(ascendResult.EffectDefinitions);



            return new DepthApplyResult(
                currentDepth, 
                depthChangeEffectDefinition.DepthNumber,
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
