using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using System;
using System.Collections.Generic;

namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// 1手読み。合法手を展開し、1つずつ実際に打ってみて、行動直後の局面を評価して一番良い手を選ぶ。
    ///
    /// なぜ1手読みで止めるか:
    ///   2手以上読むと相手の手番をシミュレートすることになり、そこで相手の手札を使ってしまう。
    ///   1手読みは「自分が打つ → 自分のターンが終わる」までしか進めないので、
    ///   相手の手札にも山札の並びにも構造的に触れない。情報ポリシーと矛盾しない最大の深さがここ。
    ///   → 深くするなら Clone + determinization(未知領域の切り直し)が前提になる。
    ///
    /// 実測(150戦, 評価はHP差のみの粗い版): SimpleCpu 43.3% → 70.7%。
    /// </summary>
    internal sealed class LookaheadCpuActionSelector : ICpuActionSelector
    {
        private readonly IActionEvaluator _evaluator;
        private readonly ActionExpander _expander;
        private readonly ICpuActionSelector _fallback;

        /// <summary>直近の判断の内訳。デバッグ用。強さを疑ったときに最初に見る場所。</summary>
        public IReadOnlyList<Score> LastScores => _lastScores;
        private List<Score> _lastScores = new List<Score>();

        public string Name { get; }

        public LookaheadCpuActionSelector(
            IActionEvaluator evaluator,
            ActionExpander expander = null,
            ICpuActionSelector fallback = null,
            string name = "lookahead")
        {
            _evaluator = evaluator;
            _expander = expander ?? new ActionExpander();
            _fallback = fallback ?? new SimpleCpuActionSelector();
            Name = name;
        }

        public BattleActionResult Play(CpuTurnContext context)
        {
            _lastScores = new List<Score>();

            var choices = context.Request.BattleActionRequests;

            // 先読み手段が無ければ評価のしようがない。合法手の先頭を返す方に落ちる。
            if (context.Rebuilder == null || choices.Count == 0)
            {
                return _fallback.Play(context);
            }

            var candidates = _expander.Expand(choices);

            // 実測で 31.6% のターンは分岐1。ここでリプレイを1回も回さずに済む。
            if (candidates.Count == 0)
            {
                return _fallback.Play(context);
            }
            if (candidates.Count == 1)
            {
                return candidates[0];
            }

            var before = context.Knowledge();

            Score best = null;
            foreach (var candidate in candidates)
            {
                var score = Probe(context, before, candidate);
                if (score == null) { continue; }

                _lastScores.Add(score);

                // 同点は先に出た方を残す = 合法手の順序に従う = 決定的。
                if (best == null || score.Value > best.Value)
                {
                    best = score;
                }
            }

            return best != null ? best.Action : candidates[0];
        }

        /// <summary>ターンを閉じる手。合法手には必ず入っている。</summary>
        private static BattleActionResult FindEndTurn(BattleActionRequest request)
        {
            foreach (var choice in request.BattleActionRequests)
            {
                if (choice is EndTurnActionChoice)
                {
                    return new BattleActionResult(
                        choice.ChoiceId, new List<ChoiceAnswer>());
                }
            }
            return null;
        }

        /// <summary>1候補を実際に打ってみて点を付ける。打ち終わった盤面は捨てる。</summary>
        private Score Probe(
            CpuTurnContext context,
            CpuKnowledge before,
            BattleActionResult candidate)
        {
            BattleFacade probe;
            try
            {
                // Rebuild() は WaitingAction で返ってくる契約なので、ここで BeginTurn は呼ばない。
                probe = context.Rebuilder.Rebuild();

                // 1ターンに複数回行動できるので、1手打ってもターンは終わらない。
                // **残りの行動は読まずにターンを閉じる**(読むと1手読みでなくなる)。
                // 閉じるのは、終了時の処理と勝敗判定まで含めた盤面で点を付けるため。
                var acted = probe.SubmitAction(candidate);
                while (acted is BattleFlowResult.ContinueTurnResult cont)
                {
                    var stop = FindEndTurn(cont.BattleActionRequest);
                    if (stop == null) { break; }
                    acted = probe.SubmitAction(stop);
                }

                var end = probe.EndTurn();

                var after = CpuKnowledge.From(probe.CreateView(), context.Me);
                bool finished = end is BattleFlowResult.BattleFinishedResult;
                var result = finished
                    ? ((BattleFlowResult.BattleFinishedResult)end).Winner
                    : BattleResultType.Continue;

                RatedReason reason;
                int value = _evaluator.Evaluate(
                    new ActionOutcome(before, after, finished, result), out reason);

                return new Score(value, reason, candidate);
            }
            catch (InvalidOperationException)
            {
                // 合法手として提示された手が通らなかった = ロジック側の食い違い。
                // 探索を止める理由にはならないので、この候補だけ捨てる。
                return null;
            }
        }
    }
}
