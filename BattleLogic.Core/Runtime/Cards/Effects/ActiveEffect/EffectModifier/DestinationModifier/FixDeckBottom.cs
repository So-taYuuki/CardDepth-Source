using BattleLogic.Core.Cards;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DestinationModifier
{
    internal class FixDeckBottom : IDestinationModifier
    {
        public DestinationModifierResult Modify(CardDestination destination)
        {
            return new DestinationModifierResult(
                destination,
                CardDestination.DeckBottom,
                true);
        }
    }
}