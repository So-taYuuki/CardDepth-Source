using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;

namespace BattleLogic.Core.Cards.Effects.EffectCondition
{
    internal class DepthEqualsCondition : IActiveEffectCondition
    {
        private readonly DepthLevel _requiredDepth;
        public DepthLevel RequiredDepth => _requiredDepth;

        public DepthEqualsCondition(DepthLevel requiredDepth)
        {
            _requiredDepth = requiredDepth;
        }

        public bool IsSatisfied(in ActiveEffectConditionContext context)
        {
            return _requiredDepth.Value == context.Trigger.BattleState.Depth.Value;
        }
    }
}
