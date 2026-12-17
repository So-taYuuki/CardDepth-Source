using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing
{
    internal class DrawCalculator :IDrawCalculator
    {
        private readonly DepthRuleService _depthRuleService;
        public DrawCalculator(DepthRuleService depthRuleService)
        {
            _depthRuleService = depthRuleService;
        }

        public DrawCalculationResult Calculate(DrawCalculationContext drawCalculationContext)
        {
            var currentDrawCount = drawCalculationContext.DrawEffect.NumberOfCards;
            var finalDrawCount = _depthRuleService.ApplyDrawModifier(currentDrawCount, drawCalculationContext);

            return new DrawCalculationResult(currentDrawCount, finalDrawCount);
        }
    }
}
