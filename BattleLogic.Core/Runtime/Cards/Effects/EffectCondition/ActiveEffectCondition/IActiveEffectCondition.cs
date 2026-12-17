using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;

namespace BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition
{
    internal interface IActiveEffectCondition
    {
        bool IsSatisfied(in ActiveEffectConditionContext context);
    }
}
