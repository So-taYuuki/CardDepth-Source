using BattleLogic.Core.CardUse.EffectProcessing;

namespace BattleLogic.Core.Cards.Effects.EffectCondition
{
    internal class OddFieldTop : IEffectCondition
    {
        public bool IsSatisfied(EffectResolutionContext context)
        {
            return (context.FieldTopAtUse.FieldValue % 2) == 1;
        }
    }
}