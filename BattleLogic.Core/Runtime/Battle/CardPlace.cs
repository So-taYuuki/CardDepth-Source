using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Battle
{
    internal sealed class CardPlace
    {
        private PlaceOfName _place;
        public PlaceOfName Place => _place;
        public CardPlace(PlaceOfName place)
        {
            _place = place;
        }
    }
    internal enum PlaceOfName
    {
        Player,
        Enemy,
        Deck,
        Field,
    }
}
