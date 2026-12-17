using BattleLogic.Core.CardUse.EffectProcessing;

namespace BattleLogic.Core.Cards.Effects.EffectCondition
{
    internal class EvenFieldTop : IEffectCondition
    {
        public bool IsSatisfied(EffectResolutionContext context)
        {
            return (context.FieldTopAtUse.FieldValue % 2) == 0;
        }
    }
}