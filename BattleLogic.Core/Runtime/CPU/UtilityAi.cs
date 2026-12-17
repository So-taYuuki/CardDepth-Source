using BattleLogic.Core.Battle.Turn;
using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.CPU
{
    internal class UtilityAi
    {
        public BattleAction SelectAction(
            IEnumerable<BattleAction> battleActions,
            BattleState battleState)
        {
            return battleActions.First();
        }
    }
}
