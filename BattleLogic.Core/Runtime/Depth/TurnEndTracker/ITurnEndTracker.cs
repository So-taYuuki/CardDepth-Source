using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Depth.TurnEndTracker
{
    internal interface ITurnEndTracker
    {
        void Update(BattleState battleState);
    }
}
