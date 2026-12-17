using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Runtime.Rule;
using System.Collections.Generic;

namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// **未知領域の切り直し(determinization)。**
    ///
    /// 数手読みは相手のターンをシミュレートするので、素朴にやると
    /// 相手の合法手を作る時点で**相手の実際の手札を使ってしまう**。
    /// そこで探索に入る前に、CPU から見て未知の部分だけを切り直す。
    ///
    /// 未知集合 = 全96枚 − 自分の手札 − 場のカード = **相手の手札 ∪ 山札**。
    /// 自分の手札と場は公開情報なので、この2つを一緒くたにしてシャッフルし、
    /// 相手には「枚数だけ」配り直し、残りを山札に戻す。
    ///
    /// 枚数は `CpuKnowledge.OpponentHandCount` として見てよい情報。
    /// 構成(96枚の内訳)は既知としてよい ← 2026-08-24 の決定。並びは見せない。
    ///
    /// **この操作で残るもの**: 自分の手札 / 場 / 両者HP / 深度 / ターゲット /
    /// スキルCD / 継続効果 / 相手の手札**枚数** / 山札の**枚数**。
    /// **消えるもの**: 相手が実際に何を持っているか / 山札の実際の並び。
    ///
    /// 呼ぶのは**複製した局面に対してだけ**。本番の局面に対して呼ぶと試合が壊れる。
    /// </summary>
    internal static class Determinizer
    {
        /// <summary>
        /// <paramref name="state"/> の未知領域を切り直す。**必ず Clone 済みの局面に対して呼ぶこと。**
        /// </summary>
        public static void Apply(BattleState state, BattleActor me, Pcg32 rng)
        {
            var opponent = me == BattleActor.Player
                ? state.EnemyState
                : state.PlayerState;

            int handCount = opponent.HandOfCards.Count;
            var pool = new List<CardInstance>(handCount + state.DeckState.Count);

            // 相手の手札を回収する。RemoveUseCard は手札から外すだけで場には送らない
            // (Discard 系を使うと場の最下段に積まれてしまい、場の枚数が変わる)。
            var opponentHand = new List<CardInstance>(opponent.HandOfCards);
            for (int i = 0; i < opponentHand.Count; i++)
            {
                opponent.RemoveUseCard(opponentHand[i].CardId, state);
                pool.Add(opponentHand[i]);
            }

            // 山札を回収する。
            while (state.DeckState.Count > 0)
            {
                pool.Add(state.DeckState.DrawTop());
            }

            // **シャッフル前に Id で並べ直す。**
            // ここを飛ばすと、切り直しの結果が「隠された側の元の並び」に依存してしまう
            // (Fisher-Yates は入力順が違えば同じ乱数列でも別の並びを作る)。
            // それだと「相手の手札の中身が違えば CPU の手も変わりうる」ことになり、
            // 情報ポリシーを検査で縛れない。
            // Id の集合は 全96枚 − 自分の手札 − 場 で決まる = 公開情報から導けるので、
            // ここで並べ直しても隠された情報は使っていない。
            pool.Sort((x, y) => x.CardId.Value.CompareTo(y.CardId.Value));

            Shuffle(pool, rng);

            // 枚数だけ合わせて配り直す。
            for (int i = 0; i < handCount; i++)
            {
                opponent.AddHandOfCards(pool[i]);
            }
            for (int i = handCount; i < pool.Count; i++)
            {
                state.DeckState.AddTop(pool[i]);
            }
        }

        /// <summary>
        /// 探索用の乱数。**本番の乱数とは分ける。**
        ///
        /// 本番の `BattleContext.Random` を使うと、CPU が読むほど本番の山札の並びが変わる。
        /// 局面から決定的に導くので「同じ seed なら同じ手」の規約も保たれる。
        /// seed 値そのものは順序の情報を持たないので、これを使っても山札は覗いていない。
        /// </summary>
        public static Pcg32 SearchRandom(BattleState state, BattleActor me, int sample)
        {
            ulong seed = state.BattleContext.BattleSeed;
            seed ^= (ulong)state.CurrentTurn * 0x9E3779B97F4A7C15UL;
            seed ^= (ulong)(sample + 1) * 0xBF58476D1CE4E5B9UL;
            seed ^= me == BattleActor.Player ? 0UL : 0x94D049BB133111EBUL;
            return new Pcg32(seed);
        }

        private static void Shuffle(List<CardInstance> cards, Pcg32 rng)
        {
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int j = (int)rng.NextUInt((uint)(i + 1));
                (cards[i], cards[j]) = (cards[j], cards[i]);
            }
        }
    }
}
