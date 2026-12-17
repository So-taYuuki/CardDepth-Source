using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Depth.DepthReach
{
    internal class DepthAscendResult
    {
        public DepthLevel DepthResult { get; }
        public IReadOnlyList<EffectDefinition> EffectDefinitions;
        public DepthAscendResult(DepthLevel depthResult, IReadOnlyList<EffectDefinition> effectDefinitions)
        {
            DepthResult = depthResult;
            EffectDefinitions = effectDefinitions;
        }
    }
}
