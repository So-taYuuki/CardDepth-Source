namespace BattleLogic.Core.Cards
{
    public class CardInstanceIdMaker
    {
        private int _nextId = 0;

        public CardInstanceId Create()
        {
            return new CardInstanceId(_nextId++);
        }
    }
}