using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Battle;
using System.Collections.Concurrent;
using System;

namespace BattleLogic.Core.Battle.ForUnity.Factory.CardFactory
{
    internal class DeckFactory
    {
        private readonly CardInstanceFactory _cardInstanceFactory;

        public DeckFactory(
            CardInstanceFactory cardInstanceFactory)
        {
            _cardInstanceFactory = cardInstanceFactory;
        }

        public DeckState CreateDeck(string deckId, BattleContext battleContext)
        {
            var cards = new List<CardInstance>();
            foreach (var cardDefinition in DefinitionsOf(deckId))
            {
                cards.Add(_cardInstanceFactory.CreateCardInstance(cardDefinition));
            }

            var deck = new DeckState(cards);
            deck.Shuffle(battleContext);
            return deck;
        }

        /// <summary>
        /// カード定義は不変で、どの試合でも同じものになる。
        /// CPU の1手読みは候補ごとに Facade を作り直すので、ここを毎回組み立てると
        /// 探索コストの大半が「100枚の定義を作る時間」に化ける(実測 77us/回)。
        /// **CardInstance は毎回新しく作る**(Id と置き場を持つため)が、定義は使い回す。
        /// </summary>

        private static readonly ConcurrentDictionary<string, IReadOnlyList<CardDefinition>> _definitionCache
            = new ConcurrentDictionary<string, IReadOnlyList<CardDefinition>>();

        private static IReadOnlyList<CardDefinition> DefinitionsOf(string deckId)
            => _definitionCache.GetOrAdd(deckId, CreateDefinitions);
        private static IReadOnlyList<CardDefinition> CreateDefinitions(string deckId)
        {
            switch (deckId)
            {
                case "deck_001":
                    return FireCardCatalog.CreateAll()
                        .Concat(IceCardCatalog.CreateAll())
                        .ToList();
                case "deck_depth3_001":
                    // deck_001 と同じ 96 枚・同じ並び。DeBind(4) の2枚だけ DeBind(3) に替える(最大深度3の遭遇用)
                    return FireCardCatalog.CreateAll()
                        .Concat(IceCardCatalog.CreateAll(maxDepth: 3))
                        .ToList();
                case "deck_depth6_001":
                    return DepthCardCatalog.CreateAll().ToList();
                default:
                    throw new ArgumentException($"Unknown deck id:{deckId}");
            }
        }
    }
}
