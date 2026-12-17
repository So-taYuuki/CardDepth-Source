using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using System;
using System.Collections.Generic;
using System.Linq;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.PlayerChoice;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.Cards
{
    internal class CardDefinition
    {
        private readonly CardNumber _number;
        private readonly string _cardName;
        private readonly CardDestination _destination;
        //_informationOFIllustration(イラスト情報)

        private readonly List<EffectDefinition> _baseEffects;
        private readonly List<EffectDefinition> _riderEffects;

        public CardNumber Number => _number;
        public IReadOnlyList<EffectDefinition> BaseEffects => _baseEffects;
        public IReadOnlyList<EffectDefinition> RiderEffects => _riderEffects;
        public string CardName => _cardName;
        public CardDestination Destination => _destination;
        
        //新規効果ではなく効果の内入力のいるものの集まり
        public IEnumerable<IPlayerChoiceEffect> ChoiceEffects()
            => BaseEffects.OfType<IPlayerChoiceEffect>();  

        public CardDefinition(
            CardNumber number, 
            string cardName, 
            IEnumerable<EffectDefinition> baseEffects,
            CardDestination destination)
            : this(number, 
                  cardName, 
                  baseEffects, 
                  Enumerable.Empty<EffectDefinition>(), 
                  destination)
        {
        }

        public CardDefinition(
            CardNumber number, 
            string cardName, 
            IEnumerable<EffectDefinition> baseEffects,
            IEnumerable<EffectDefinition> riderEffects,
            CardDestination destination)
        {
            _number = number;
            _cardName = cardName;
            _baseEffects = baseEffects.ToList();
            _riderEffects = riderEffects.ToList();
            if (_riderEffects.Any(e => e is IPlayerChoiceEffect))
            {
                throw new ArgumentException(
                    $"{cardName}: RiderEffects に IPlayerChoiceEffect は置けない");
            }
            _destination = destination;
        }
        
        public CardDefinition AddEffect(EffectDefinition newEffect)
        {
            var newEffects = new List<EffectDefinition>(_baseEffects);
            newEffects.Add(newEffect);

            return new CardDefinition(
                _number, _cardName, newEffects, _riderEffects, _destination);
        }
    }
}

