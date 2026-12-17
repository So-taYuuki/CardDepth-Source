using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.Turn;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle.Turn.LegalAction
{
    internal class LegalActionProvideResult
    {
        public IReadOnlyList<BattleAction> BattleActions { get; }
        public IReadOnlyList<BattleActionChoice> BattleActionsChoice { get; }
        public LegalActionProvideResult(IReadOnlyList<BattleAction> battleActions, IReadOnlyList<BattleActionChoice> battleActionsChoice)
        {
            BattleActions = battleActions;
            BattleActionsChoice = battleActionsChoice;
        }
    }
}
