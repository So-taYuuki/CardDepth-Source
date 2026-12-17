using System.Collections.Generic;
using BattleLogic.Core.Cards;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DestinationModifier
{
    internal class DestinationModifierResult
    {
        public CardDestination PreviousPlace { get; }
        public CardDestination FinalPlace { get; }
        public bool ShouldConsumeSource { get; }

        public DestinationModifierResult(
            CardDestination previousPlace,
            CardDestination finalPlace,
            bool shouldConsumeSource)
        {
            PreviousPlace = previousPlace;
            FinalPlace = finalPlace;
            ShouldConsumeSource = shouldConsumeSource;
        }
    }
}
