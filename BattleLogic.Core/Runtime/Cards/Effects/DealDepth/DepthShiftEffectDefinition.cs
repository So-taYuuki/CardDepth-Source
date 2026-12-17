using System.Collections.Generic;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CardUse.EffectProcessing.DepthChangeProcessing;
using BattleLogic.Core.Cards.Effects.EffectCondition;

namespace BattleLogic.Core.Cards.Effects.DealDepth
{
    internal class DepthShiftEffectDefinition : EffectDefinition
    {
        private DepthChangeSource _depthChangeSource;
        private DepthShiftStep _step;

        public DepthChangeSource DepthChangeSource => _depthChangeSource;
        public DepthShiftStep Step => _step;

        public DepthShiftEffectDefinition(
            DepthChangeSource depthChangeSource,
            DepthShiftStep step,
            IEnumerable<IEffectCondition> conditions)
        :base(conditions)
        {
            _depthChangeSource = depthChangeSource;
            _step = step;
        }
    }

    
}
