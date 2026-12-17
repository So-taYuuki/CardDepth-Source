using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.CardUse.ValueObjects
{
    internal class HpChangeAmount
    {
        private readonly int _value;

        public int Value => _value;

        public HpChangeAmount(int value)
        {
            if(value < 0) throw new ArgumentOutOfRangeException("value");
            _value = value;
        }

        public HpChangeAmount Add(int addNumber)
        {
            return new HpChangeAmount(Math.Max(0, Value + addNumber));
        }

        public HpChangeAmount Multiply(int multiplyNumber)
        {
            return new HpChangeAmount(Value * multiplyNumber);
        }
    }
}
