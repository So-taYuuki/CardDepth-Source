using BattleLogic.Core.Battle.Turn;
using BattleLogic.Core.Battle;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Rule.TargetNumber;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity
{
    /// <summary>
    /// Unity側に公開する合法手やskill、ターン終了などを詰めたものを内包
    /// </summary>
    public sealed class BattleActionRequest
    {
        public BattleActor Actor { get; }
        public int CurrentTarget { get; }
        public IReadOnlyList<BattleActionChoice> BattleActionRequests { get; }

        public BattleActionRequest(BattleActor actor, int currentTarget, 
            IEnumerable<BattleActionChoice> battleActionRequests)
        {
            Actor = actor;
            CurrentTarget = currentTarget;
            BattleActionRequests = battleActionRequests.ToList();
        }
    }
}
