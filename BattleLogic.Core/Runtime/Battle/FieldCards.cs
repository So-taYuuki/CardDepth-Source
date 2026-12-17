using BattleLogic.Core.Cards;
using BattleLogic.Core.Rule;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Battle
{
    internal class FieldCards
    {
        private List<CardInstance> _cards;
        public IReadOnlyList<CardInstance> Cards => _cards;
        public int Count => _cards.Count;

        public FieldCards(IEnumerable<CardInstance> cards)
        {
            _cards = cards.ToList();
        }

        /// <summary>CardInstance は不変なので入れ物だけ複製する。</summary>
        public FieldCards Clone() => new FieldCards(_cards);

        public void AddTopFiledCards(CardInstance newCard)
        {
            _cards.Add(newCard);
        }

        public void AddBottomFiledCards(CardInstance card)
        {
            _cards.Insert(0, card);
        }

        public List<CardInstance> ReturnDeck()
        {
            if( _cards.Count <= 1)
            {
                return new List<CardInstance>();
            }

            int removeCount = _cards.Count - 1;
            List<CardInstance> recoverDeckCards = _cards.GetRange(0, removeCount);
            _cards.RemoveRange(0, removeCount);
            return recoverDeckCards;
        }


        public FieldTopNumber ReadTopNumber()
        {
            int topIndex = _cards.Count - 1;
            return new FieldTopNumber(_cards[topIndex].CardDefinition.Number.ID);
        }
    }
}
