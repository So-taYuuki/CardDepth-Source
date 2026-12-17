using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Rule.TargetNumber
{
    internal class TargetSelectionService
    {
        public ActorState SelfTarget(BattleActor user, BattleState battle)
        {
            ActorState target = user switch
            {
                BattleActor.Player => battle.PlayerState,
                BattleActor.Enemy => battle.EnemyState,
                _ => throw new NotSupportedException()
            };
            return target;
        }

        public ActorState OpponentTarget(BattleActor user, BattleState battle)
        {
            ActorState target = user switch
            {
                BattleActor.Player => battle.EnemyState,
                BattleActor.Enemy => battle.PlayerState,
                BattleActor.SystemForPlayer => battle.PlayerState,
                BattleActor.SystemForEnemy => battle.EnemyState,
                _ => throw new NotSupportedException()
            };
            return target;
        }
    }
}
