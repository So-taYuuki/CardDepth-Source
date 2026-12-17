using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle.Turn.TurnActionCount
{
    internal class ActionCountDefinition
    {
        private readonly int _maxCount;
        public int MaxCount => _maxCount;
        public ActionCountDefinition(int count)
        {
            _maxCount = count;
        }
    }
}
