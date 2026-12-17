using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.Turn;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Cards.Effects.ActiveEffect.EffectModifier.MarkModifier
{
    internal interface IMarkTake
    {
        int Depth { get; }
        BattleActor Taker { get; }
        BattleActor? Owner { get; }
    }
    internal sealed class DiveMarkTake : IMarkTake
    {
        public int Depth { get; }
        public BattleActor Taker  { get; }
        public BattleActor? Owner { get; }
        public DiveMarkTake(
            int depth,
            BattleActor user,
            BattleActor? owner)
        {
            Depth = depth;
            Taker = user;
            Owner = owner;
        }
    }

    internal sealed class ClaimMarkTake : IMarkTake
    {
        public int Depth { get; }
        public BattleActor Taker { get; }
        public BattleActor? Owner { get; }
        public ClaimMarkTake(
            int depth,
            BattleActor taker,
            BattleActor? owner)
        {
            Depth = depth;
            Taker = taker;
            Owner = owner;
        }
    }
}
