using BattleLogic.Core.Cards;
using BattleLogic.Core.Battle;

namespace BattleLogic.Core.Battle.ForUnity.Factory.CardFactory
{
    internal class CardInstanceFactory
    {
        private readonly CardInstanceIdMaker _idMaker;

        public CardInstanceFactory(CardInstanceIdMaker idMaker)
        {
            _idMaker = idMaker;
        }

        public CardInstance CreateCardInstance(CardDefinition cardDefinition)
        {
            return new CardInstance(
                cardDefinition,
                new CardPlace(PlaceOfName.Deck),
                _idMaker.Create());
        }
    }
}
