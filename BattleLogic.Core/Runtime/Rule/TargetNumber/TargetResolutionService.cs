using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Rule.TargetNumber
{   
    internal class TargetResolutionService
    {
        private readonly DepthRuleService _depthRule;
        private readonly TargetEffectModifierApplier _effectModifierApplier;
        public TargetResolutionService(
            DepthRuleService depthRule, 
            TargetEffectModifierApplier effectModifierApplier)
        {
            _depthRule = depthRule;
            _effectModifierApplier = effectModifierApplier;
        }
        public TargetResolutionResult Resolution(
            EncounterDefinition encounterDefinition,
            BattleState battleState)
        {
            //Base
            var nextGenerateTarget = encounterDefinition.BaseTarget;
            var currentTarget = battleState.CurrentTargetNumber;

            //Depth
            var targetResolutionContext = new TargetResolutionContext(
                battleState, encounterDefinition.BaseTarget);
            var depthGenerateTarget = _depthRule.ApplyDepthTargetRules(
                encounterDefinition.BaseTarget, targetResolutionContext);
            nextGenerateTarget = depthGenerateTarget.FinalTarget;

            //CardEffect
            var effectGenerateTarget = _effectModifierApplier
                .ApplyActiveEffects(nextGenerateTarget, battleState);
            nextGenerateTarget = effectGenerateTarget.FinalTarget;

            //Apply
            battleState.ApplyTarget(nextGenerateTarget);

            //Result
            return new TargetResolutionResult(
                encounterDefinition.BaseTarget,
                depthGenerateTarget,
                effectGenerateTarget,
                nextGenerateTarget,
                new TargetResolvedEvent(
                    battleState.CurrentTurn,
                    currentTarget.Target,
                    encounterDefinition.BaseTarget.Target,
                    nextGenerateTarget.Target));
        }
    }
}
