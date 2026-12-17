using BattleLogic.Core.Actor;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Depth.TurnEndRule
{
    internal class TurnEndDepthContext
    {
        public DepthLevel CurrentDepth { get; }
        public ActorState Owner { get; }
        public int MarkDifferenceFromOwner { get; }
        public TurnEndDepthContext(
            DepthLevel currentDepth, ActorState owner, 
            int markDifferenceFromOwner)
        {
            CurrentDepth = currentDepth;
            Owner = owner;
            MarkDifferenceFromOwner = markDifferenceFromOwner;
        }
    }
}
