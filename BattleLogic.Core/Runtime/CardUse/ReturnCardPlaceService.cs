using BattleLogic.Core.Cards;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DestinationProcessing;

namespace BattleLogic.Core.CardUse
{
    internal class ReturnCardPlaceService
    {
        private readonly DestinationModifierApplier _applier;

        public ReturnCardPlaceService(DestinationModifierApplier applier)
        {
            _applier = applier;
        }

        public DestinationCalculationModifyResult Sorting(
            EffectResolutionContext context,
            CardInstance card)
        {
            var modifyResult = _applier.ApplyActiveEffects(
                card.CardDefinition.Destination, context);
            switch (modifyResult.FinalDestination)
            {
                case CardDestination.DeckBottom:
                    context.BattleState.DeckState.AddToBottom(card);
                    break;
                case CardDestination.Field:
                    context.BattleState.FieldCards.AddTopFiledCards(card);
                    break;
                case CardDestination.FieldBottom:
                    context.BattleState.FieldCards.AddBottomFiledCards(card);
                    break;
            }
            return modifyResult;
        }
    }
}
