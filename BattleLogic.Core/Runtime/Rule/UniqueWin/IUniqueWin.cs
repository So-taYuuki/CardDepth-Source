using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Rule.UniqueWin
{
    internal interface IUniqueWin
    {
        public BattleResultType Judge(BattleState battleState);
    }
}
