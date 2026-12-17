using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.CardUse.ValueObjects
{
    internal class Hp
    {
        private int _lifePoint;
        public int LifePoint => _lifePoint;

        public Hp(int lifePoint)
        {
            _lifePoint = lifePoint;
        }
    }
}
