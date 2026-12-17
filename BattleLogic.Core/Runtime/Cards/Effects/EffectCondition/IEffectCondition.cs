using BattleLogic.Core.CardUse.EffectProcessing;

namespace BattleLogic.Core.Cards.Effects.EffectCondition
{
    internal interface IEffectCondition
    {
        bool IsSatisfied(EffectResolutionContext context);
    }
}