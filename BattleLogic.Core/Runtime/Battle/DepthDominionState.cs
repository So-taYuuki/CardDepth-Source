using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle
{
    internal class DepthDominionState
    {
        private int _playerCount;
        private int _enemyCount;
        public int PlayerCount => _playerCount;
        public int EnemyCount => _enemyCount;

        public DepthDominionState(
            int playerCount, int enemyCount)
        {
            _playerCount = playerCount;
            _enemyCount = enemyCount;
        }

        public void Add(BattleActor actor)
        {
            switch (actor) 
            {
                case BattleActor.Player:
                    _playerCount++;
                    break;
                case BattleActor.Enemy:
                    _enemyCount++;
                    break;
            }
        }

        public void Reset(BattleActor actor)
        {
            switch (actor)
            {
                case BattleActor.Player:
                    _playerCount = 0;
                    break;
                case BattleActor.Enemy:
                    _enemyCount = 0;
                    break;
            }
        }

        public void Reset()
        {
            _playerCount = 0;
            _enemyCount = 0;
        }

        public DepthDominionState Clone() => new DepthDominionState(_playerCount, _enemyCount);

    }
}
