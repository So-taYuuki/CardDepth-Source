using System;

namespace BattleLogic.Core.Runtime.Depth.DepthReach
{
    /// <summary>
    /// その深度に対する初踏破ボーナス
    /// </summary>
    internal sealed class DepthReachState
    {
        private readonly bool[] _reachedDepths;

        public DepthReachState(int maxDepth)
        {
            _reachedDepths = new bool[maxDepth + 1];
        }

        private DepthReachState(bool[] reachedDepths)
        {
            _reachedDepths = (bool[])reachedDepths.Clone();
        }

        public DepthReachState Clone() 
            => new DepthReachState(_reachedDepths);

        public bool TryMarkFirstReached(int depth)
        {

            if (_reachedDepths[depth])
            {
                return false;
            }

            _reachedDepths[depth] = true;
            return true;
        }

        public bool HasReached(int depth) => _reachedDepths[depth];
        public int NotifyLength() => _reachedDepths.Length;
    }
}
