using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle
{
    internal sealed class BreakThroughState
    {
        private readonly BattleActor?[] _owner;

        public BreakThroughState(int maxDepth)
        {
            _owner = new BattleActor?[maxDepth + 1];
        }

        private BreakThroughState(BattleActor?[] reachedUsers)
        {
            _owner = (BattleActor?[])reachedUsers.Clone();
        }
        public BreakThroughState Clone()
            => new BreakThroughState(_owner);

        public void Mark(int depth, BattleActor actor)
        {
            //深度1 -> _owner[0] は既定でnull
            if (_owner[depth] == actor)
            {
                return;
            }
            _owner[depth] = actor;
            return;
        }

        //以下BattleViewなど外部公開からの呼び出し口
        public bool HasMark(int depth, BattleActor actor) 
            => _owner[depth] == actor;

        public BattleActor? OwnOf(int depth) => _owner[depth];

        public int NotifyLength() => _owner.Length;

        public int CountOwned(BattleActor actor)
        {
            int count = 0;
            foreach(var x in _owner)
            {
                if(x == actor)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
