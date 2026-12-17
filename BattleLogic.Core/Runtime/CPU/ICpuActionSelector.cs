using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;

namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// CPU 1体分の「この局面でどの手を返すか」。
    /// 実装は決定的であること(同じ seed なら同じ手)。乱数を持ち込まない。
    /// </summary>
    internal interface ICpuActionSelector
    {
        string Name { get; }
        BattleActionResult Play(CpuTurnContext context);
    }

    /// <summary>
    /// CPU に渡す1ターン分の入力。
    /// Rebuilder は「試して戻す」手段。持っていない CPU もある(ルールベース)ので null 可。
    /// </summary>
    internal sealed class CpuTurnContext
    {
        /// <summary>合法手一覧。ChoiceId はこの中のものしか使えない。</summary>
        public BattleActionRequest Request { get; }

        /// <summary>全知ビュー。**評価関数には直接渡さない**。CpuKnowledge を通すこと。</summary>
        public BattleView View { get; }

        /// <summary>今動く側。View.CurrentActor と同じだが、意図を明示するために持つ。</summary>
        public BattleActor Me { get; }

        /// <summary>先読み用のロールバック手段。無ければ先読みできない。</summary>
        public IPositionRebuilder Rebuilder { get; }

        public CpuTurnContext(
            BattleActionRequest request,
            BattleView view,
            BattleActor me,
            IPositionRebuilder rebuilder)
        {
            Request = request;
            View = view;
            Me = me;
            Rebuilder = rebuilder;
        }

        /// <summary>
        /// 評価関数に渡す唯一の材料。**情報ポリシーの門はここ1箇所。**
        ///
        /// 2026-09-02 まで、ここには BattleView に載っていない材料を読む
        /// `IDeepStateReader`(実装は sandbox のリフレクション仮設)を挿す口があった。
        /// 2026-08-23 に評価項目が全部 BattleView + 効果テキストの IR から取れるように
        /// なって以降、誰も挿していなかったので撤去した。
        /// </summary>
        public CpuKnowledge Knowledge() => CpuKnowledge.From(View, Me);
    }
}
