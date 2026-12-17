using BattleLogic.Core.Battle;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace BattleLogic.Core.Runtime.Depth.TurnEndTracker
{
    internal class DepthDominionService : ITurnEndTracker
    {
        private readonly DepthLevel _requiredCountDepth;
        private readonly DepthLevel _requiredMark;

        public DepthDominionService(
            DepthLevel requiredCountDepth,
            DepthLevel requiredMark)
        {
            _requiredCountDepth = requiredCountDepth;
            _requiredMark = requiredMark;
        }

        public void Update(BattleState battleState)
        {
            if (battleState.Depth.IsAtLeast(_requiredCountDepth)
                && _requiredMark.Value < battleState.BreakThroughState.NotifyLength()
                && battleState.BreakThroughState.HasMark(_requiredMark.Value, battleState.User))
            {
                battleState.DepthDominionState.Add(battleState.User);
                return;
            }
            battleState.DepthDominionState.Reset(battleState.User);
            return;
        }
    }
}
