using BattleLogic.Core.Battle;

namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// 「行動前の局面」と「その手を打った直後の局面」を比べて点を付ける。
    /// 見てよい情報の線引きは CpuKnowledge が持っているので、ここは BattleView を受け取らない。
    /// </summary>
    internal interface IActionEvaluator
    {
        int Evaluate(ActionOutcome outcome, out RatedReason reason);
    }

    /// <summary>1手を試した結果。評価関数の入力。</summary>
    internal sealed class ActionOutcome
    {
        /// <summary>行動前(このターンの BeginTurn 直後)。</summary>
        public CpuKnowledge Before { get; }

        /// <summary>行動後(SubmitAction + EndTurn の直後)。</summary>
        public CpuKnowledge After { get; }

        /// <summary>この手で決着したか。</summary>
        public bool Finished { get; }

        /// <summary>決着した場合の結果。Finished が false なら Continue。</summary>
        public BattleResultType Result { get; }

        public ActionOutcome(
            CpuKnowledge before,
            CpuKnowledge after,
            bool finished,
            BattleResultType result)
        {
            Before = before;
            After = after;
            Finished = finished;
            Result = result;
        }
    }
}
