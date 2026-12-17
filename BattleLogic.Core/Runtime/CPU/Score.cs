using BattleLogic.Core.Battle.ForUnity;

namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// 「この手にこの点」を1件。理由(RatedReason)を必ず連れて歩く。
    ///
    /// 運ぶのは BattleAction ではなく BattleActionResult。
    /// CPU に届くのは公開用の合法手(BattleActionChoice)であって内部の BattleAction ではないので、
    /// CPU 側で点を付けられる粒度は「提出できる回答」の単位になる。
    /// </summary>
    internal sealed class Score
    {
        public BattleActionResult Action { get; }
        public int Value { get; }
        public RatedReason RatedReason { get; }

        public Score(int value, RatedReason reason, BattleActionResult action)
        {
            Value = value;
            RatedReason = reason;
            Action = action;
        }

        public Score Add(int addValue)
            => new Score(Value + addValue, RatedReason, Action);

        public Score Sub(int subValue)
            => new Score(Value - subValue, RatedReason, Action);
    }
}
