using BattleLogic.Core.Battle;

namespace BattleLogic_sandbox.Runner
{
    /// <summary>1試合の結果。Seed があれば単発で再実行できるのがこの型の存在意義。</summary>
    internal sealed class MatchResult
    {
        public int Seed { get; }
        public BattleResultType Result { get; }
        public int Turn { get; }
        public MatchStats Stats { get; }

        /// <summary>途中で例外に落ちた場合のメッセージ。完走したなら null。</summary>
        public string? Failure { get; }

        public bool IsCompleted => Failure == null;

        public MatchResult(
            int seed,
            BattleResultType result,
            int turn,
            MatchStats stats,
            string? failure = null)
        {
            Seed = seed;
            Result = result;
            Turn = turn;
            Stats = stats;
            Failure = failure;
        }

        public static MatchResult Crashed(
            int seed, int turn, MatchStats stats, string failure)
            => new MatchResult(seed, BattleResultType.Continue, turn, stats, failure);
    }
}
