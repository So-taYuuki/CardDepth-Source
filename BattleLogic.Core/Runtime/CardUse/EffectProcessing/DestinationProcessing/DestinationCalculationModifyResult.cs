using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.Cards;

namespace BattleLogic.Core.CardUse.EffectProcessing.DestinationProcessing
{
    internal class DestinationCalculationModifyResult
    {
        public CardDestination BaseDestination { get; }
        public CardDestination FinalDestination { get; }
        public IReadOnlyList<ActiveEffectInstance> ConsumedEffects { get; }
        public bool WasChanged { get; }

        public DestinationCalculationModifyResult(
            CardDestination baseDestination,
            CardDestination finalDestination,
            IEnumerable<ActiveEffectInstance> consumedEffects,
            bool wasChanged)
        {
            BaseDestination = baseDestination;
            FinalDestination = finalDestination;
            ConsumedEffects = consumedEffects.ToList();
            WasChanged = wasChanged;
        }
    }
}
