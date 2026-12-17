using BattleLogic.Core.Battle.ForUnity.Event;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Rule.TargetNumber
{
    internal class TargetResolutionResult
    {
        public TargetNumber BaseTarget { get; }
        public TargetDepthModifyResult DepthResult { get; }
        public TargetEffectModifyResult EffectResult { get; }
        public TargetNumber FinalTarget {  get; }
        public TargetResolvedEvent TargetEvent { get; }

        public TargetResolutionResult(
            TargetNumber baseTarget, 
            TargetDepthModifyResult depthResult,
            TargetEffectModifyResult effectResult,
            TargetNumber finalTarget,
            TargetResolvedEvent targetEvent)
        {
            BaseTarget = baseTarget;
            DepthResult = depthResult;
            EffectResult = effectResult;
            FinalTarget = finalTarget;
            TargetEvent = targetEvent;
        }
    }
}
