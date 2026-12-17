using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BattleLogic.Core.Runtime.CardUse
{
    internal class RiderEffectService
    {
        private readonly DepthRuleService _depthRuleService;
        private readonly IEffectResolver _effectResolver;

        public RiderEffectService(
            DepthRuleService depthRuleService,
            IEffectResolver effectResolver)
        {
            _depthRuleService = depthRuleService;
            _effectResolver = effectResolver; 
        }

        public RiderApplyResult Apply(
            int baseResolveCount,
            IEnumerable<EffectDefinition> effects,
            EffectResolutionContext ctx)
        {
            //元演算成立の数に起因する回数増加は先に判定すること
            var count = _depthRuleService.ApplyRiderUpCountModifier(baseResolveCount, ctx);
            var formations = _depthRuleService.ApplyFormationModifier(ctx.Operations, ctx);
            var modifyCtx = ctx.WithOperations(formations);

            List<EffectResult> effectDetails = new List<EffectResult>();
            for(int i=0; i<count; i++)
            {
                foreach (var effect in effects)
                {
                    var riderEffectResults = _effectResolver
                        .ResolveAll(effect, modifyCtx);
                    effectDetails.AddRange(riderEffectResults);
                }
            }

            return new RiderApplyResult(
                effectDetails,
                count,
                modifyCtx);
        }
    }
}
