using BattleLogic.Core.CardUse.EffectProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BattleLogic.Core.Runtime.CardUse
{
    internal class RiderApplyResult
    {
        public List<EffectResult> EffectResults { get; }
        public int ResolveCount { get; }
        public EffectResolutionContext ModifyCtx { get; }
        public RiderApplyResult(
            IEnumerable<EffectResult> effectResults,
            int resolveCount,
            EffectResolutionContext modifyCtx)
        {
            EffectResults = effectResults.ToList();
            ResolveCount = resolveCount;
            ModifyCtx = modifyCtx;
        }
    }
}
