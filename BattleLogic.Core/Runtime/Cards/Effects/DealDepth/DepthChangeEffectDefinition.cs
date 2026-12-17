using BattleLogic.Core.CardUse.EffectProcessing.DepthChangeProcessing;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Cards.Effects.EffectCondition;

namespace BattleLogic.Core.Cards.Effects.DealDepth
{
    internal class DepthChangeEffectDefinition : EffectDefinition
    {
        private DepthLevel _depthNumber;
        private DepthChangeSource _depthChangeSource;

        public DepthLevel DepthNumber => _depthNumber;
        public DepthChangeSource DepthChangeSource => _depthChangeSource;

        public DepthChangeEffectDefinition(
            DepthLevel depthNumber, 
            DepthChangeSource depthChangeSource,
            IEnumerable<IEffectCondition> conditions)
        :base(conditions)
        {
            _depthNumber = depthNumber;
            _depthChangeSource = depthChangeSource;
        }
    }
}
