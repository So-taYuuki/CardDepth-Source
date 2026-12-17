using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Rule
{
    internal sealed class FieldTopNumber
    {
        private int _fieldValue;

        public int FieldValue => _fieldValue;
        public FieldTopNumber(int fieldValue)
        {
            _fieldValue = fieldValue;
        }
        public FieldTopNumber ChangeValue(int newValue)
        {
            return new FieldTopNumber(newValue);
        }
    }
}
