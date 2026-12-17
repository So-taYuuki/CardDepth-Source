using System.Collections.Generic;
using System.Linq;
using System.Text;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.EffectProcessing;

namespace BattleLogic.Core.CardUse.EffectApplyResult
{
    internal class DiscardApplyResult : EffectResult
    {
        private List<CardInstance> _discardCards;

        public List<CardInstance> DiscardCards => _discardCards;

        public int DiscardCount => _discardCards.Count;
        public bool IsDiscardAny => DiscardCount > 0;
        
        public DiscardAppliedEvent DiscardEvent { get; }

        public DiscardApplyResult(
            IEnumerable<CardInstance> discardCards,
            DiscardAppliedEvent discardEvent,
            IEnumerable<EffectDefinition> followUps)
        :base(discardEvent, followUps)
        {
            _discardCards = discardCards.ToList();
            DiscardEvent = discardEvent;
        }
        
        public override string ToLogText()
        {
            var builder = new StringBuilder();

            builder.AppendLine($"Actor: {DiscardEvent.Actor}");
            builder.AppendLine($"DiscardCount: {DiscardCount}");
            builder.AppendLine($"HandCountBefore: {DiscardEvent.HandCountBefore}");
            builder.AppendLine($"HandCountAfter: {DiscardEvent.HandCountAfter}");
            builder.AppendLine($"IsDiscardAny: {IsDiscardAny}");

            if(_discardCards.Count == 0)
            {
                builder.AppendLine("DiscardCards: None");
                return builder.ToString();
            }

            builder.AppendLine("DiscardCards:");
            foreach (CardInstance card in _discardCards)
            {
                builder.AppendLine($" - {ToCardLogText(card)}");
            }
            return builder.ToString();
        }

        private string ToCardLogText(CardInstance cardInstance)
        {
            return $"{cardInstance.CardDefinition.CardName} / Number: {cardInstance.CardDefinition.Number.ID}";
        }
    }
}
