using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.EffectProcessing;
using System;

using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.CardUse
{
    internal class CardUseResult
    {
        private bool _isSuccess;
        private EstablishmentResult _establishmentResult;
        private List<EffectResult> _effectResults;
        private CardInstance _cardInstance;
        public EstablishmentResult EstablishmentResult => _establishmentResult;
        public IReadOnlyList<EffectResult> EffectResults => _effectResults;
        public bool IsSuccess => _isSuccess;
        public CardInstance CardInstance => _cardInstance;

        public CardPlayedEvent CardEvent { get; }

        public CardUseResult(
            bool success, 
            EstablishmentResult establishment, 
            IEnumerable<EffectResult> effectDetails,
            CardInstance cardInstance,
            CardPlayedEvent cardEvent)
        {
            _establishmentResult = establishment;
            _isSuccess = success;
            _effectResults = effectDetails.ToList();
            _cardInstance = cardInstance;
            CardEvent = cardEvent;
        }
    }
}
