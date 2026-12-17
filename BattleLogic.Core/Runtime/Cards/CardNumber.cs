using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards
{
    internal sealed class CardNumber
    {
        private int _iD;
        public int ID => _iD;
        public CardNumber(int id)
        {
            _iD = id;
        }
    }
}
