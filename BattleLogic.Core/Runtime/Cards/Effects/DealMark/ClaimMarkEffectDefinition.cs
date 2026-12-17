using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Runtime.CardUse.EffectProcessing.ClaimMarkProcessing;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Cards.Effects.DealClaimMark
{
    internal class ClaimMarkEffectDefinition : EffectDefinition
    {
        private DepthLevel _value;
        private MarkRequestSource _source;
        public DepthLevel Value => _value;
        public MarkRequestSource Source => _source;
        public ClaimMarkEffectDefinition(
            DepthLevel value,
            MarkRequestSource source,
            IEnumerable<IEffectCondition> conditions)
            : base(conditions) 
        {
            _value = value;
            _source = source;
        }
    }
}
