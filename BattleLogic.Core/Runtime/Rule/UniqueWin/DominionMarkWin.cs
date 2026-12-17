using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Rule.UniqueWin
{
    internal class DominionMarkWin : IUniqueWin
    {
        private readonly int _requiredMarkCount;
        public DominionMarkWin(int requiredMarkCount)
        {
            _requiredMarkCount = requiredMarkCount;
        }
        public BattleResultType Judge(BattleState battleState)
        {

            if (battleState.DepthDominionState.PlayerCount >= _requiredMarkCount)
            {
                return BattleResultType.PlayerWin;
            }
            else if (battleState.DepthDominionState.EnemyCount >= _requiredMarkCount)
            {
                return BattleResultType.EnemyWin;
            }
            return BattleResultType.Continue;
        }
    }
}
