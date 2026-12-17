using BattleLogic.Core.Cards;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BattleLogic.Core.Runtime.Cards.Effects.PlayerChoice
{
    internal class ChoiceEffectContext
    {
        public int Id { get; }
        public IReadOnlyList<CardInstanceId> Candidates { get; }
        public ChoiceEffectContext(int id, IEnumerable<CardInstanceId> handOfCards)
        {
            Id = id;
            Candidates = handOfCards.ToList();
        }
    }
}
