using System.Collections;
using UnityEngine;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.CPU;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;

/// <summary>
/// 戦闘を回すだけ。**ルールを一切知らない。**
/// BattleFacade の BeginTurn / SubmitAction / EndTurn を順に呼び、
/// その合間に「演出の再生」と「入力待ち」を挟むだけになっている。
///
/// 同期のロジックと非同期の UI はここで繋がる。Facade は同期のままで、
/// 待つ側(このコルーチン)だけが中断する。**Core に async は1文字も入らない。**
/// </summary>
public sealed class BattleDriver : MonoBehaviour
{
    [SerializeField] private HandInputController _input;
    [SerializeField] private BattleEventPlayer _player;
    [SerializeField] private BattleHud _hud;
    [SerializeField] private HandView _hand;
    [SerializeField] private TableObjects _table;
    [SerializeField] private DeckView _deck;

    /// <summary>深度ごとの環境。任意(未設定なら周りは変わらない)。</summary>
    [SerializeField] private DepthEnvironment _environment;

    /// <summary>深度の石・継続効果のクレスト(2026-11-01 の試し)。任意(未設定なら出さない)。</summary>
    [SerializeField] private FloatingBoardInfo _floatingInfo;

    private BattleView _view;

    [Header("戦闘の設定")]
    [SerializeField] private string _encounterId = "debug_001";
    [SerializeField] private string _playerSkillId = "debug_skill001";
    [SerializeField] private ulong _seed = 1111UL;

    /// <summary>敵の思考。使える名前は CpuAgent.Names。</summary>
    [SerializeField] private string _enemyCpuName = CpuAgent.ShippingName;

    private BattleFacade _facade;
    private CpuAgent _enemy;

    private IEnumerator Start()
    {
        if (_input == null || _player == null || _hud == null || _hand == null || _table == null || _deck == null)
        {
            Debug.LogError(
                "[BattleDriver] _input / _player / _hud / _hand / _deck が未設定。インスペクタで割り当てること。");
            yield break;
        }

        // メニューで選んだステージがあれば、その遭遇(= デッキ)・敵の思考・配りの種で始める(11-03)。
        // 無い(エディタで Battle_Main を直接 Play した)ときは、上の欄の値のまま(seed も固定のまま)
        if (BattleSelection.TryGet(out var selected))
        {
            _encounterId = selected.EncounterId;
            _enemyCpuName = selected.EnemyCpuName;
            _seed = selected.Seed;
        }

        _facade = new BattleFacadeFactory().Create(
            new BattleStartRequest(_encounterId, _playerSkillId, _seed));
        _enemy = CpuAgent.Create(_enemyCpuName);

        Debug.Log($"[BattleDriver] 開始 遭遇={_encounterId} / seed={_seed} / 敵CPU={_enemy.Name}");

        // 配った後の手札と山札を先に並べておく。**初期手札の配りはイベントとして届かない**
        // (Factory の中で解決して捨てている)ので、並べずに始めると最初の Present で
        // 配った7枚まで「引いた札」に見えてしまう。ここで並べておけば、
        // 最初の差分は1ターン目のドローだけになる。
        // Target / 場は BeginTurn で作り直されるので、ここでは並べない(最初の Present に任せる)。
        var dealt = _facade.CreateView();
        _hand.Render(dealt.PlayerHand);
        _deck.Render(dealt.DeckCount);
        if (_environment != null) { _environment.Render(dealt.Depth); }   // 開始時の深度は「見た」扱いになる

        yield return RunBattle();
    }

    private IEnumerator RunBattle()
    {
        while (true)
        {
            var start = (TurnStartResult)_facade.BeginTurn();

            // Target は BeginTurn の中で再生成されるので、View は**その後**に取る。
            // 前に取ったものを渡すと1ターン古い盤面で考えることになる。
            var view = _facade.CreateView();

            // 相手の手番なら、**演出を流す前に**1手目の計算を始めておく(考える動きの裏で計算が進む)。
            var request = start.BattleActionRequest;
            // WebGL では先に始めない(PrestartCpu)。止まりが演出の前に来るため
            var pending = PrestartCpu && view.CurrentActor == BattleActor.Enemy ? StartCpu(request, view) : null;

            yield return Present(start, view);

            bool firstAsk = true;   // 1手目は Present(start) の中で考える動きを流している

            // 1ターンに複数回行動する。**ターンの切れ目を知っているのは結果の型だけ**なので、
            // ContinueTurnResult が返る間は同じターンの続きとして訊き続ける。
            // 終わらせるのはプレイヤー(ターン終了ボタン)か、行動回数が尽きたとき。
            while (true)
            {
                BattleActionResult answer = null;
                if (_view.CurrentActor == BattleActor.Player)
                {
                    yield return _input.Ask(request, a => answer = a);
                }
                else
                {
                    // CpuAgent は局面を複製して先読みする。**本番の Facade は変わらない。**
                    // 計算は前の演出の間に始めてある。終わっていなければ、ここで終わるのを待つ
                    // WebGL は計算の間その場が止まる。2手目以降は、止まる前に考える合図を出しておく(2026-11-12)
                    if (!PrestartCpu && !firstAsk) { yield return _player.EnemyThinksAgain(); }
                    yield return WaitCpu(pending ?? StartCpu(request, _view), a => answer = a);
                    pending = null;
                    if (answer == null) { yield break; }   // CPU が例外を出した(WaitCpu がログに出している)
                }

                var acted = _facade.SubmitAction(answer);
                firstAsk = false;
                view = _facade.CreateView();

                // 相手の手番が続くなら、**この手の演出を流す前に**次の手の計算を始める。
                // 計算(1手 0.6〜3.0 秒)が、カードの演出とキャラクターの動きの裏に隠れる。
                // 動いた後の盤面(view)で考えるので、演出の後に始めたときと同じ手になる。
                if (PrestartCpu && acted is ContinueTurnResult next && view.CurrentActor == BattleActor.Enemy)
                {
                    pending = StartCpu(next.BattleActionRequest, view);
                }

                yield return Present(acted, view);

                if (!(acted is ContinueTurnResult cont)) { break; }
                request = cont.BattleActionRequest;
            }

            // プレイヤーの手番が終わったら、最後に出したカードの結果(像2枚と計算パネル)を片付ける。
            // ターン終了を押したときのほか、行動が尽きて終わるとき(3枚の後にスキル)も同じ。
            // 相手の手番の結果は、次のプレイヤーの手番まで残す(相手が何をしたか読めるように)
            if (_view.CurrentActor == BattleActor.Player) { _player.ClearCardResult(); }

            var end = _facade.EndTurn();
            yield return Present(end);

            if (end is BattleFinishedResult finished)
            {
                // キャラクターの勝利 / 敗北の決めを待ってから、決着の画面を出す
                yield return _player.ShowResult(finished.Winner);
                // 勝ち抜き(12-01): 勝てば今のステージのクリアを覚える。「次のステージへ」を出すかがクリアで決まるので、画面より先に呼ぶ
                SceneFlow.FinishStage(finished.Winner);
                _hud.ShowBattleResult(finished.Winner, _view, Restart, SceneFlow.ToStageSelect,
                    SceneFlow.HasNextStage ? SceneFlow.ToNextStage : (System.Action)null);
                yield break;
            }
        }
    }

    ///<summary>
    ///Facade を叩いた結果を画面に出す。盤面の取得はここだけにして、
    ///古い View が出回らないようにする。
    ///
    /// 演出を先に流してから HUD を更新する。「5ダメージ」と出たから HP が減る方が
    /// 因果が読める。逆にすると数字が先に動いてしまう。
    ///</summary>
    private IEnumerator Present(BattleFlowResult result) => Present(result, _facade.CreateView());

    /// <summary>
    /// 先に取った View で出す。相手の次の手の計算を、演出より先に同じ View で始めるときに使う
    /// (演出中は本番の Facade に触らないので、計算と演出が同時に走っても読み合いにならない)。
    /// </summary>
    private IEnumerator Present(BattleFlowResult result, BattleView view)
    {
        _view = view;
        yield return _player.Play(_view, result.Events);
        _hud.Render(_view);
        _hand.Render(_view.PlayerHand);
        _table.Render(_view.CurrentTarget, _view.FieldTopNumber);
        _deck.Render(_view.DeckCount);
        if (_environment != null) { _environment.Render(_view.Depth); }   // 演出で寄せ終わっていれば何もしない
        if (_floatingInfo != null) { _floatingInfo.Render(_view); }
    }

    /// <summary>
    /// 相手の手の計算を、演出の前に先に始めるか。別スレッドがあれば演出の裏に隠れる。
    /// WebGL はその場で計算して画面が止まるので、先に始めると止まりが演出の前に来る
    /// (ターン終了 → 止まる → 相手が引く)。WebGL では考える動きの後(WaitCpu の所)で計算する(2026-11-11・本人の A)。
    /// どちらでも計算に渡す盤面は同じ(Present が _view = view を入れる)なので、選ぶ手は変わらない。
    /// </summary>
#if UNITY_WEBGL && !UNITY_EDITOR
    private static readonly bool PrestartCpu = false;
#else
    private static readonly bool PrestartCpu = true;
#endif

    /// <summary>
    /// CPU に1手の計算を始めさせる。**別のスレッドで計算する。**答えは <see cref="WaitCpu"/> で受け取る。
    ///
    /// <para>
    /// 出荷の CPU(pimc5)は1手に 0.6〜3.0 秒かかる(2026-10-06 実測)。画面と同じスレッドで待つと、
    /// その間キャラクターのアニメーションも含めて画面全体が止まり、カクついて見えた。
    /// さらに、前の手の演出を流す**前**に始めることで、計算を演出の裏に隠す(RunBattle)。
    /// </para>
    /// <para>
    /// 別スレッドで回してよい理由: 計算の間、**本番の Facade を書き換えるものが無い**
    /// (書き換えるのは SubmitAction / EndTurn だけで、どちらも WaitCpu で答えを受け取った後に呼ぶ)。
    /// 演出は先に取った View(読み取り専用の写し)だけを見る。CpuAgent は局面を複製して読むだけで、
    /// Core は UnityEngine に依存せず、共有の static は読むだけ
    /// (効果テキストの部品は状態を持たない / 山札の定義のキャッシュは対戦を作るときに一度だけ書かれる)。
    /// </para>
    /// <para>
    /// WebGL はスレッドが使えないので、その場で計算する(止まる)。
    /// </para>
    /// </summary>
    private System.Threading.Tasks.Task<BattleActionResult> StartCpu(BattleActionRequest request, BattleView view)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return System.Threading.Tasks.Task.FromResult(_enemy.Play(request, view, _facade));
#else
        return System.Threading.Tasks.Task.Run(() => _enemy.Play(request, view, _facade));
#endif
    }

    /// <summary>計算が終わるまで1フレームずつ待って、答えを渡す。失敗したらログに出して null を渡す。</summary>
    private IEnumerator WaitCpu(System.Threading.Tasks.Task<BattleActionResult> task, System.Action<BattleActionResult> answer)
    {
        while (!task.IsCompleted) { yield return null; }

        if (task.IsFaulted)
        {
            Debug.LogException(task.Exception != null ? task.Exception.GetBaseException() : new System.Exception("CPU の計算が失敗した"), this);
            answer(null);
            yield break;
        }
        answer(task.Result);
    }

    /// <summary>
    /// 決着の画面の「もう一度」。今のシーンを読み直して、最初から戦い直す。
    /// **途中の状態を手で戻さない**(手札・山札・キャラクター・環境の戻し忘れが起きない)。
    /// エディタではビルド設定に無いシーンも読み直せるよう、パスで読む。
    /// </summary>
    private void Restart()
    {
        var scene = gameObject.scene;
#if UNITY_EDITOR
        if (scene.buildIndex < 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                scene.path, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            return;
        }
#endif
        UnityEngine.SceneManagement.SceneManager.LoadScene(scene.buildIndex);
    }
}
