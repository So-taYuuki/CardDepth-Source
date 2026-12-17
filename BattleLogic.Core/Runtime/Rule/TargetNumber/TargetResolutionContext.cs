using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Rule.TargetNumber
{
    internal class TargetResolutionContext
    {
        public BattleState BattleState { get; }
        public TargetNumber BaseTarget { get; }
        public TargetResolutionContext(
            BattleState battleState, 
            TargetNumber baseTarget)
        {
            BattleState = battleState;
            BaseTarget = baseTarget;
        }
    }
}
