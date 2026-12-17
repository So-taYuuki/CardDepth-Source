using BattleLogic.Core.Battle;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Battle
{
    internal class WinJudge
    {
        private DepthRuleService _depthRuleService;
        public WinJudge(DepthRuleService depthRuleService)
        {
            _depthRuleService = depthRuleService;
        }
        public BattleResultType Judge(BattleState battleState)
        {
            if (battleState.PlayerState.CurrentHp > 0 &&
                battleState.EnemyState.CurrentHp <= 0)
            {
                return BattleResultType.PlayerWin;
            }
            else if (battleState.EnemyState.CurrentHp > 0 &&
                battleState.PlayerState.CurrentHp <= 0)
            {
                return BattleResultType.EnemyWin;
            }
            else if (battleState.PlayerState.CurrentHp == 0 &&
                battleState.EnemyState.CurrentHp == 0)
            {
                return BattleResultType.Draw;
            }

            var uniqueWins = _depthRuleService.GetDepthWinRule(battleState);
            foreach (var uniqueWin in uniqueWins)
            {
                var result = uniqueWin.Judge(battleState);
                if (result != BattleResultType.Continue)
                {
                    return result;
                }
            }

            if (battleState.CurrentTurn > 100)
            {
                return BattleResultType.TurnLimit;
            }
            return BattleResultType.Continue;
        }

    }
}
