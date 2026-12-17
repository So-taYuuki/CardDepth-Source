using BattleLogic.Core.Cards;
using BattleLogic.Core.CardUse.EffectApplyResult;
using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Battle
{
    internal class DeckState
    {
        private readonly List<CardInstance> _cards;
        public IReadOnlyList<CardInstance> Cards => _cards;
        public int Count => _cards.Count;

        public DeckState(IEnumerable<CardInstance> cards)
        {
            _cards = cards.ToList();
        }

        /// <summary>
        /// CardInstance は不変(Place にセッターが無い)ので、**入れ物だけ複製すればよい**。
        /// 96枚ぶんの参照コピーで済むのが、局面の複製が安く付く理由。
        /// </summary>
        public DeckState Clone() => new DeckState(_cards);

        public CardInstance DrawTop()
        {
            if(_cards.Count == 0)
            {
                throw new ArgumentException("Deck is empty");
            }

            int topIndex = _cards.Count - 1;
            CardInstance card = _cards[topIndex];
            _cards.RemoveAt(topIndex);

            return card;
        }
        
        public void AddTop(CardInstance card)
        {
            _cards.Add(card);
        }

        public void AddToBottom(CardInstance card)
        {
            _cards.Insert(0, card);
        }

        public void RefillAndShuffle(IEnumerable<CardInstance> cards, BattleContext battleContext)
        {
            _cards.AddRange(cards);
            Shuffle(battleContext);
        }
        public void Shuffle(BattleContext battleContext)
        {
            for(var i = _cards.Count-1; i > 0; i--)
            {
                // [0, i] の範囲で引く。範囲を指定しない NextUInt() をそのまま使うと
                // uint 全域が出るので、添字として使った瞬間に落ちる。
                var j = (int)battleContext.Random.NextUInt((uint)(i + 1));

                (_cards[i], _cards[j]) = (_cards[j], _cards[i]);
            }
        }
    }
}
