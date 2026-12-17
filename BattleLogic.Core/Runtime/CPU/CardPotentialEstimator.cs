using System.Collections.Concurrent;
using System.Collections.Generic;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Runtime.Battle.ForUnity.EffectText;

namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// 手札カード1枚の「使ったら何が起きそうか」を **効果テキストの IR から** 見積もる。
    ///
    /// もともと sandbox の ReflectionStateReader がリフレクションでやっていた仕事を、
    /// EffectFact に置き換えたもの。**CPU 用と表示用で switch を分けない**という
    /// キー+テーブル方式の狙いが効くのがここで、読むのはキーだけで型を知らなくてよい。
    ///
    /// 見るのは**トップレベルの効果だけ**。ActiveEffect の中身や PostEffect まで足し込むと、
    /// 「条件付きで発火するかもしれない値」を確定値のように扱うことになるため。
    /// 1手読みは打った瞬間の結果を実測できるので、これは**手元に残す価値**の代理でしかない。
    /// </summary>
    internal static class CardPotentialEstimator
    {
        /// <summary>
        /// IR は CardDefinition ごとにキャッシュされていて参照が安定しているので、
        /// その参照をキーに見積り結果も使い回す。エントリ数は定義の数(100)で頭打ち。
        ///
        /// **スレッド安全にしてある**(2026-10-16)。Unity は CPU を別スレッドで回し、
        /// この表には CPU の1手の中でも書き込みが入る。素の Dictionary だと、2本のスレッドが
        /// 同時に触ったときに落ちるか、落ちずに違う手を打った(sandbox の --thread-check で実測)。
        /// 同じキーを2本が同時に見積もることはあるが、どちらも同じ値で、表に残るのは片方だけ。
        /// </summary>
        private static readonly ConcurrentDictionary<IReadOnlyList<EffectFact>, CardPotential> Cache
            = new ConcurrentDictionary<IReadOnlyList<EffectFact>, CardPotential>();

        public static CardPotential Of(CardView card)
        {
            var facts = card.Effects;
            if (facts == null) { return new CardPotential(); }

            return Cache.GetOrAdd(facts, _ =>
            {
                var potential = Estimate(facts);
                potential.Name = card.CardName;
                potential.Number = card.CardNumber;
                return potential;
            });
        }

        private static CardPotential Estimate(IReadOnlyList<EffectFact> facts)
        {
            var potential = new CardPotential();

            foreach (var fact in facts)
            {
                switch (fact.Key)
                {
                    case "hp.damage.opponent":
                        Add(fact, potential, v => potential.OpponentDamage += v);
                        break;

                    case "hp.damage.self":
                        Add(fact, potential, v => potential.SelfDamage += v);
                        break;

                    case "hp.heal.self":
                        Add(fact, potential, v => potential.SelfHeal += v);
                        break;

                    case "draw.self":
                        Add(fact, potential, v => potential.SelfDraw += v);
                        break;

                    case "discard.self":
                        Add(fact, potential, v => potential.DiscardCost += v);
                        break;

                    case "discard.self.all":
                        // 枚数がキー自体に畳まれている = 手札枚数依存 = 見積れない
                        potential.AmountIsDynamic = true;
                        break;

                    case "aeff.grant":
                        potential.GrantsActiveEffect = true;
                        break;

                    case "depth.dive":
                    case "depth.surface":
                    case "depth.set":
                    case "depth.choice":
                        potential.MovesDepth = true;
                        break;
                }
            }

            return potential;
        }

        /// <summary>
        /// リテラル値のときだけ足す。動的(手札枚数・ターゲット依存など)なら
        /// 見積り不能の印を立てて値は足さない。AmountFact.Value == null がそのまま
        /// 「解決時にしか決まらない」を意味している。
        /// </summary>
        private static void Add(
            EffectFact fact, CardPotential potential, System.Action<int> add)
        {
            var amount = fact.Amount;
            if (amount == null || amount.Value == null)
            {
                potential.AmountIsDynamic = true;
                return;
            }
            add(amount.Value.Value);
        }
    }
}
