using System.Linq;
using BattleLogic.Core.CardUse;
using BattleLogic.Core.CardUse.EffectProcessing;

namespace BattleLogic.Core.Cards.Effects.EffectCondition
{
    internal class AppliedMul : IEffectCondition
    {
        public bool IsSatisfied(EffectResolutionContext context)
        {
            return context.Operations.Any(formation => formation == Formation.Multiplication);
        }
    }
}
