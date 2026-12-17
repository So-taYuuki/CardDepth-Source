using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Rule.TargetNumber
{
    internal sealed class TargetDepthModifyResult
    {
        public TargetNumber BaseTarget { get; }
        public TargetNumber FinalTarget { get; }
        public IReadOnlyList<IDepthRule> ConsumedRule { get; } 
        public bool WasChanged { get; }

        public TargetDepthModifyResult(
            TargetNumber baseTarget,
            TargetNumber finalTarget,
            IEnumerable<IDepthRule> consumedRule,
            bool wasChanged)
        {
            BaseTarget = baseTarget;
            FinalTarget = finalTarget;
            ConsumedRule = consumedRule.ToList();
            WasChanged = wasChanged;
        }
    }
}
