using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Runtime.Battle.ForUnity.EffectText;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle.ForUnity
{
    /// <summary>
    /// CardInstance → CardView。
    ///
    /// **IR とテキストは CardDefinition だけで決まる純関数**なので結果をキャッシュする。
    /// CPU の1手読みは候補ごとに Facade ごと作り直して CreateView を呼ぶため、
    /// キャッシュが static でないと probe のたびに捨てられて効果が出ない。
    /// 定義は 100 個で固定なのでエントリ数も 100 で頭打ち。
    ///
    /// キャッシュを2段に分けているのは依存先が違うから:
    ///   IR      … 言語に依存しない → CardDefinition だけでキー
    ///   テキスト … 言語に依存する   → テキストソースごとに分ける
    ///
    /// **スレッド安全にしてある**(2026-10-16)。Unity は CPU を別スレッドで回し、
    /// 画面のスレッド(CreateView)と CPU のスレッド(CpuKnowledge)の両方がここに書く。
    /// 素の Dictionary だと、同時に触ったときに落ちるか、落ちずに違う手を打った(sandbox の --thread-check で実測)。
    /// GetOrAdd は表に残った方を返すので、同じ定義の IR の参照は1つに揃う
    /// (CardPotentialEstimator はこの参照をキーにしている)。
    /// </summary>
    internal class CardViewFactory
    {
        private static readonly EffectFactBuilder FactBuilder = new EffectFactBuilder();

        private static readonly ConcurrentDictionary<CardDefinition, IReadOnlyList<EffectFact>> FactCache
            = new ConcurrentDictionary<CardDefinition, IReadOnlyList<EffectFact>>();

        private static readonly ConcurrentDictionary<IEffectTextSource, ConcurrentDictionary<CardDefinition, string>> TextCache
            = new ConcurrentDictionary<IEffectTextSource, ConcurrentDictionary<CardDefinition, string>>();

        private readonly IEffectTextSource _source;
        private readonly EffectDescriber _describer;

        public CardViewFactory(IEffectTextSource source)
        {
            _source = source;
            _describer = new EffectDescriber(source);
        }

        public CardView Create(CardInstance card)
        {
            var definition = card.CardDefinition;
            return new CardView(
                card.CardId,
                definition.CardName,
                definition.Number.ID,
                TextOf(definition),
                FactsOf(definition));
        }

        private static IReadOnlyList<EffectFact> FactsOf(CardDefinition definition)
            => FactCache.GetOrAdd(definition, d => FactBuilder.BuildCard(d));

        private string TextOf(CardDefinition definition)
            => TextCache
                .GetOrAdd(_source, _ => new ConcurrentDictionary<CardDefinition, string>())
                .GetOrAdd(definition, d => _describer.DescribeCard(FactsOf(d)));
    }
}
