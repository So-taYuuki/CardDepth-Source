using System;
using System.Collections.Generic;
using BattleLogic.Core.Battle.ForUnity;

namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// **CPU をアセンブリの外(Unity)から使うための唯一の口。**
    ///
    /// CPU 一式(<see cref="ICpuActionSelector"/> / <see cref="CpuTurnContext"/> /
    /// <see cref="CpuCatalog"/> / <see cref="IPositionRebuilder"/>)は internal のまま残す。
    /// 探索の内部構造は外に見せる価値がなく、公開すると差し替えのたびに Unity 側が壊れる。
    /// **外に出すのは「名前で作る」と「1ターン分の入力を渡すと手が1つ返る」の2つだけ。**
    ///
    /// 情報ポリシーの門は今までどおり <see cref="CpuTurnContext.Knowledge"/> にある。
    /// ここは <see cref="BattleView"/> を Context に詰めるだけで、評価関数には渡していない。
    /// **この口が増えたことでポリシーの線は動いていない。**
    /// → CardDepth_Note/10_Reference/CPU設計メモ.md
    /// </summary>
    public sealed class CpuAgent
    {
        /// <summary>
        /// 出荷候補の CPU 名。determinization 入りで情報ポリシーを満たす。
        /// **強さの正本はノート側**なので、ここを変えるときは CPU設計メモ も一緒に直すこと。
        /// </summary>
        // 2026-11-12 に pimc5 → pimc3(vs pimc5 で 600 seed 差なし・1手 約 1/4。WebGL の止まりを減らすため)。
        public const string ShippingName = "pimc3";

        /// <summary>
        /// 選べる CPU 名の一覧。デバッグ用のドロップダウンに使う。
        /// **`search2` 系は相手の手札を覗いているので出荷不可**(上限の測定用)。
        /// </summary>
        public static IReadOnlyList<string> Names => CpuCatalog.Names;

        private readonly ICpuActionSelector _selector;

        // Rebuilder は Facade 1つにつき1個でよい(ClonePositionRebuilder の契約)。
        // 毎ターン作り直しても壊れないが、契約どおり使い回す。
        private BattleFacade _boundFacade;
        private IPositionRebuilder _rebuilder;

        private CpuAgent(ICpuActionSelector selector)
        {
            _selector = selector;
        }

        /// <summary>
        /// 名前から CPU を作る。使える名前は <see cref="Names"/>。
        /// "search:turns=5,beam=8,samples=8" と "tune:Key=Value,..." の形も受ける。
        /// 未知の名前は例外にする(黙って別の CPU になるほうが困る)。
        /// </summary>
        public static CpuAgent Create(string name)
            => new CpuAgent(CpuCatalog.Create(name));

        /// <summary>出荷候補(<see cref="ShippingName"/>)を作る。</summary>
        public static CpuAgent CreateDefault() => Create(ShippingName);

        /// <summary>この CPU の名前。ログに出す用。</summary>
        public string Name => _selector.Name;

        /// <summary>
        /// 1ターン分の手を1つ返す。**局面は一切変えない。**
        /// 返ってきた <see cref="BattleActionResult"/> を呼び出し側が
        /// <see cref="BattleFacade.SubmitAction"/> に渡す。
        /// </summary>
        /// <param name="request">BeginTurn が返した合法手一覧。</param>
        /// <param name="view">
        /// **BeginTurn の後に取った View。** ターゲットは BeginTurn の中で再生成されるので、
        /// 前に取ったものを渡すと1ターン古い盤面で考えることになる。
        /// </param>
        /// <param name="facade">
        /// 進行中の Facade。先読みが「試して戻す」ために複製する。
        /// 複製した局面をいくら打っても**この Facade には影響しない**。
        /// </param>
        public BattleActionResult Play(
            BattleActionRequest request,
            BattleView view,
            BattleFacade facade)
        {
            if (request == null) { throw new ArgumentNullException(nameof(request)); }
            if (view == null) { throw new ArgumentNullException(nameof(view)); }
            if (facade == null)
            {
                // 先読みしない CPU(simple)なら無くても動くが、名前を差し替えた瞬間に
                // 例外も出さず静かに弱くなる。常に要求しておくほうが事故が少ない。
                throw new ArgumentNullException(nameof(facade),
                    "先読みが局面を複製するために要る。進行中の Facade をそのまま渡すこと。");
            }

            if (!ReferenceEquals(_boundFacade, facade))
            {
                _boundFacade = facade;
                _rebuilder = new ClonePositionRebuilder(facade);
            }

            // "deep" 系の評価項目はすべて BattleView と効果テキストの IR から取れる。
            // 2026-08-23 まで sandbox のリフレクション仮設(IDeepStateReader)を挿す口が
            // あったが、reader あり "deep" と なし "viewdeep" が 600戦で完全一致したため
            // 2026-09-02 に撤去した。**Unity 実機でも強さはそのまま出る。**
            return _selector.Play(new CpuTurnContext(
                request,
                view,
                view.CurrentActor,
                _rebuilder));
        }
    }
}
