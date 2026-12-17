using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects.PlayerChoice;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// 合法手を「実際に打てる形」まで展開する。
    ///
    /// LegalActionProvider の粒度は「どのカードを出すか」までで、捨てるカードの組み合わせや
    /// 深度の向きは展開されていない(アーキテクチャの決定どおり。展開すると合法手が100件規模になる)。
    /// 探索する側はそこを自分で開く必要があるので、その責務をここに閉じる。
    ///
    /// 実測(500戦/13,610ターン): 展開後の分岐数は median 3 / p90 19 / p99 50 / max 285。
    /// 既定の上限 64 で 99% 以上を素通しできる。
    /// </summary>
    internal sealed class ActionExpander
    {
        public const int DefaultCap = 64;

        private readonly int _capPerChoice;

        public ActionExpander(int capPerChoice = DefaultCap)
        {
            if (capPerChoice < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capPerChoice));
            }
            _capPerChoice = capPerChoice;
        }

        /// <summary>
        /// 合法手を BattleActionResult 列に展開する。順序は決定的
        /// (合法手の順 → 捨ての辞書順 → 深度は Dive, Surface の順)。
        /// </summary>
        public List<BattleActionResult> Expand(
            IReadOnlyList<BattleActionChoice> choices)
        {
            var results = new List<BattleActionResult>();

            foreach (var choice in choices)
            {
                if (!(choice is PlayCardActionChoice play) || play.Requests.Count == 0)
                {
                    // Pass / Skill / 入力なしカードは分岐しない
                    results.Add(new BattleActionResult(
                        choice.ChoiceId, new List<ChoiceAnswer>()));
                    continue;
                }

                var perRequest = play.Requests
                    .Select(r => AnswersFor(r).ToList())
                    .ToList();

                foreach (var combo in Product(perRequest))
                {
                    results.Add(new BattleActionResult(choice.ChoiceId, combo));
                }
            }

            return results;
        }

        private IEnumerable<ChoiceAnswer> AnswersFor(ChoiceRequest request)
        {
            switch (request)
            {
                case DiscardRequest discard:
                    foreach (var set in Choose(discard.Candidates, discard.Count))
                    {
                        yield return new DiscardAnswer(discard.Id, set);
                    }
                    break;

                case DepthDirectionRequest depth:
                    yield return new DepthDirectionAnswer(depth.Id, DepthDirection.Dive);
                    yield return new DepthDirectionAnswer(depth.Id, DepthDirection.Surface);
                    break;

                default:
                    // 新種の ChoiceRequest が増えたら、黙って握りつぶさず落とす。
                    // ここを空で返すと「その手が存在しないこと」になって静かに弱くなる。
                    throw new NotSupportedException(
                        $"ActionExpander が知らない ChoiceRequest: {request.GetType().Name}");
            }
        }

        /// <summary>candidates から k 枚選ぶ組み合わせ。元の並び順を保つ。</summary>
        private static IEnumerable<List<CardInstanceId>> Choose(
            IReadOnlyList<CardInstanceId> candidates, int k)
        {
            if (k <= 0)
            {
                yield return new List<CardInstanceId>();
                yield break;
            }

            for (int i = 0; i <= candidates.Count - k; i++)
            {
                var head = candidates[i];
                var rest = new List<CardInstanceId>();
                for (int j = i + 1; j < candidates.Count; j++)
                {
                    rest.Add(candidates[j]);
                }

                foreach (var tail in Choose(rest, k - 1))
                {
                    tail.Insert(0, head);
                    yield return tail;
                }
            }
        }

        /// <summary>リクエストごとの回答候補の直積。1手あたり _capPerChoice 件で打ち切る。</summary>
        private IEnumerable<List<ChoiceAnswer>> Product(
            List<List<ChoiceAnswer>> perRequest)
        {
            var acc = new List<List<ChoiceAnswer>> { new List<ChoiceAnswer>() };

            foreach (var options in perRequest)
            {
                var next = new List<List<ChoiceAnswer>>();
                foreach (var prefix in acc)
                {
                    foreach (var option in options)
                    {
                        if (next.Count >= _capPerChoice) { break; }
                        var combined = new List<ChoiceAnswer>(prefix) { option };
                        next.Add(combined);
                    }
                    if (next.Count >= _capPerChoice) { break; }
                }
                acc = next;
            }

            return acc;
        }
    }
}
