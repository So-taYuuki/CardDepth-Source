using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Cards
{
    public readonly struct CardInstanceId : IEquatable<CardInstanceId>
    {
        public int Value { get; }
        public CardInstanceId(int value) { Value = value; }

        public bool Equals(CardInstanceId other) 
            => Value == other.Value;
        public override bool Equals(object obj) 
            => obj is CardInstanceId o && Equals(o);
        public override int GetHashCode() => Value;
        public static bool operator 
            ==(CardInstanceId a, CardInstanceId b) => a.Equals(b);
        public static bool operator 
            !=(CardInstanceId a, CardInstanceId b) => !a.Equals(b);
    }
}
