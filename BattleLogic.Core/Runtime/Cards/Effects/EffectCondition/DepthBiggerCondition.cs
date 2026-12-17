using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Depth;

namespace BattleLogic.Core.Cards.Effects.EffectCondition
{
    internal class DepthBiggerCondition : IEffectCondition
    {
        private readonly DepthLevel _requiredDepth;
        public DepthLevel RequiredDepth => _requiredDepth;

        public DepthBiggerCondition(DepthLevel requiredDepth)
        {
            _requiredDepth = requiredDepth;
        }

        public bool IsSatisfied(EffectResolutionContext context)
        {
            return context.DepthAtUse.Value > _requiredDepth.Value;
        }
    }
}
