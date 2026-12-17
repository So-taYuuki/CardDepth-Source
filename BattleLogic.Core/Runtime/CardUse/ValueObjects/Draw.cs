using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.CardUse.ValueObjects
{
    internal class Draw
    {
        private int _drawValue;
        public int DrawValue => _drawValue;

        public Draw(int drawValue)
        {
            if(DrawValue < 0)
            {
                throw new ArgumentOutOfRangeException("Invalid parameter");
            }
            _drawValue = drawValue;
        }

        public Draw Multiply(int multiplyNumber)
        {
            return new Draw(DrawValue * multiplyNumber);
        }
    }
}
