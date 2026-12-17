using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Actor
{
    internal class ActorDefinition
    {
        private int _maxHp;
        private BattleActor _name;

        public int MaxHp => _maxHp;
        public BattleActor Name => _name;

        public ActorDefinition(int maxHp, BattleActor name) 
        { 
            _maxHp = maxHp;
            _name = name;
        }
    }
}
