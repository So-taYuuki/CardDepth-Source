using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Rule
{
    internal class HandLimit
    {
        private int _value;
        public int Value => _value;
        public HandLimit(int value)
        {
            _value = value;
        }
    }
}
