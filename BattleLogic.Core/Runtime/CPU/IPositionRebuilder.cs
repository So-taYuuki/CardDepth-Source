using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Factory;
using System.Collections.Generic;

namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// 「試して戻す」の実装手段。現在の局面と同じ状態の Facade を新しく作って返す。
    ///
    /// **契約: 返ってくる Facade は WaitingAction フェイズ**(SubmitAction を呼べる状態)。
    /// 2026-08-24 に TurnStart から変更した。理由は Clone 方式との統一で、
    /// 複製した局面は既に BeginTurn 済みなので、そこから BeginTurn を呼ぶと
    /// ターゲット解決を二重に走らせることになる。
    /// 呼ぶ側から見ると「打てる状態で返ってくる」で揃うので、実装を差し替えても
    /// 探索側のコードは変わらない。
    /// </summary>
    internal interface IPositionRebuilder
    {
        BattleFacade Rebuild();
    }

    /// <summary>
    /// **現行の方式。** 生きている Facade を状態ごと複製する。
    ///
    /// BattleState.Clone() が乱数も含めて何も共有しないので、複製した局面を
    /// いくら打っても本番に影響しない。TurnFlow はサービス群が状態を持たないため共有でよい。
    ///
    /// Replay 方式と違って **history も seed も要らず、コストが局面の大きさにしか依存しない**
    /// (Replay は turn が進むほど打ち直しが長くなる)。
    /// </summary>
    internal sealed class ClonePositionRebuilder : IPositionRebuilder
    {
        private readonly BattleFacade _live;

        /// <param name="live">
        /// 進行中の Facade。CPU が呼ばれている間は WaitingAction フェイズなので、
        /// その複製もそのまま SubmitAction を受けられる。
        /// **同じインスタンスを使い回してよい**(Facade の同一性は試合中変わらない)。
        /// </param>
        public ClonePositionRebuilder(BattleFacade live)
        {
            _live = live;
        }

        public BattleFacade Rebuild() => _live.CloneForSearch();
    }

    /// <summary>
    /// **旧方式。Clone の正しさを検証するオラクルとして残してある。**
    /// seed から作り直して、確定済みの手を打ち直す。
    ///
    /// BattleState に Clone も Undo も無かった時期に唯一成立したロールバック手段。
    /// 実測(500戦): 再現性は 500/500 で完全一致。コストは turn30 で 0.35ms/回。
    ///
    /// 契約: <paramref name="history"/> は「これまでに確定した手」。呼び出し側は
    /// **今のターンの手を決めてから** history に足すこと。順序を逆にすると1手ずれる。
    /// </summary>
    internal sealed class ReplayPositionRebuilder : IPositionRebuilder
    {
        private readonly BattleStartRequest _startRequest;
        private readonly IReadOnlyList<BattleActionResult> _history;

        public ReplayPositionRebuilder(
            BattleStartRequest startRequest,
            IReadOnlyList<BattleActionResult> history)
        {
            _startRequest = startRequest;
            _history = history;
        }

        public BattleFacade Rebuild()
        {
            var facade = new BattleFacadeFactory().Create(_startRequest);

            int i = 0;
            while (true)
            {
                facade.BeginTurn();

                // ターンの切れ目は履歴に書いていない。結果の型が教えてくれるので、
                // ContinueTurnResult の間は同じターンの続きとして打つ。
                bool turnEnded = false;
                while (i < _history.Count)
                {
                    if (facade.SubmitAction(_history[i++])
                        is BattleFlowResult.ContinueTurnResult)
                    {
                        continue;
                    }
                    turnEnded = true;
                    break;
                }

                // 履歴がターンの途中で尽きた = そこが現在地。契約どおり WaitingAction で返す。
                if (!turnEnded) { return facade; }

                if (facade.EndTurn() is BattleFlowResult.BattleFinishedResult)
                {
                    // 決着済みの局面を作り直そうとしている = 呼び出し側のバグ。
                    return facade;
                }
            }
        }
    }
}
