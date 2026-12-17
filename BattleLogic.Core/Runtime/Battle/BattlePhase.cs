using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Battle
{
    internal enum BattlePhase
    {
        None,
        TurnStart,
        TargetResolution,
        WaitingAction,
        ResolvingAction,
        WaitingEffectInput,
        EndPhase,
        BattleEnd
    }
}
