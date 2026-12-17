using BattleLogic.Core.Cards;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DestinationModifier
{
    internal interface IDestinationModifier : IEffectModifier
    {
        public DestinationModifierResult Modify(CardDestination destination);
    }
}