using BattleLogic.Core.Cards;
using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards
{
    internal sealed class CardInstance
    {
        private CardDefinition _cardDefinition;
        private CardPlace _place;
        private CardInstanceId _cardId;

        public CardDefinition CardDefinition => _cardDefinition;
        public CardPlace Place => _place;
        public CardInstanceId CardId => _cardId;

        public CardInstance(
            CardDefinition cardDefinition, 
            CardPlace place,
            CardInstanceId cardId)
        {
            _cardDefinition = cardDefinition;
            _place = place;
            _cardId = cardId;
        }
    }
}
