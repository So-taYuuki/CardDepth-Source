using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Rule
{
    /// <summary>
    /// PCG32。**状態が ulong 2本だけ**なので局面ごと複製できる。
    ///
    /// System.Random から置き換えた理由: Random は内部状態を取り出せないため、
    /// 探索のために局面を複製しても乱数だけ本番と共有されてしまう。
    /// CPU が読むほど本番の山札の並びが変わる、という壊れ方をする。
    /// </summary>
    internal sealed class Pcg32
    {
        private ulong state;
        private readonly ulong increment;

        public Pcg32(ulong seed, ulong sequence = 1)
        {
            state = 0;
            increment = (sequence << 1) | 1;

            NextUInt();
            state += seed;
            NextUInt();
        }

        private Pcg32(Pcg32 other)
        {
            state = other.state;
            increment = other.increment;
        }

        /// <summary>状態ごと複製する。複製後は本番と互いに影響しない。</summary>
        public Pcg32 Clone() => new Pcg32(this);

        public uint NextUInt()
        {
            ulong oldState = state;

            state = unchecked(
                oldState * 6364136223846793005UL
                + increment
            );

            uint xorshifted =
                (uint)(((oldState >> 18) ^ oldState) >> 27);

            int rotation = (int)(oldState >> 59);

            return (xorshifted >> rotation)
                 | (xorshifted << ((-rotation) & 31));
        }

        /// <summary>
        /// [0, exclusiveMax) の一様乱数。
        ///
        /// 単純な `NextUInt() % exclusiveMax` は使えない。2^32 が exclusiveMax で
        /// 割り切れないぶん、小さい値だけ出現確率が高くなる(剰余バイアス)。
        /// 割り切れない下端を捨てて引き直すことで偏りを消す。
        /// 引き直しの回数は状態から決定的に決まるので、複製した局面でも同じ結果になる。
        /// </summary>
        public uint NextUInt(uint exclusiveMax)
        {
            if (exclusiveMax == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(exclusiveMax));
            }

            // threshold = 2^32 % exclusiveMax。これ未満を捨てると残りが割り切れる。
            uint threshold = (uint)((0x1_0000_0000UL - exclusiveMax) % exclusiveMax);

            while (true)
            {
                uint value = NextUInt();
                if (value >= threshold)
                {
                    return value % exclusiveMax;
                }
            }
        }
    }
}
