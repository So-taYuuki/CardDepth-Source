using System.Collections;                      // IEnumerator
using System.Collections.Generic;
using UnityEngine;                             // MonoBehaviour, Transform, AnimationCurve
using UnityEngine.UIElements;                  // UIDocument
using BattleLogic.Core.Battle;                 // BattleActor
using BattleLogic.Core.Battle.ForUnity.Event;  // CardPlayedEvent
using BattleLogic.Core.CardUse;                // Formation / FormationTerm
using DG.Tweening;

/// <summary>
/// カード1枚の使用演出。監督(BattleEventPlayer)から CardPlayedEvent ごとに呼ばれる。
///
/// <para>
/// 流れ: 2枚の像が出る → 合流点の左右へ飛んで並ぶ → 演算子 → ボン(式の答え)→ 2本目の式が乗る。
/// **像と式は片付けない。**次のカード使用で入れ替わるまで、元になった2枚と式を一緒に読み返せる。
/// 例外: 相手のカードは、キャラクターが次のカードを押し始める前に監督が <see cref="ClearResult"/> で片付ける
/// (2026-10-06。合流点がキャラクターの胸の前にあり、残すと押す動きが隠れる)。
/// 像は当たり判定を持たないので、残っていても手札の操作を遮らない。
/// 中央の大きな結果の数字は出さない(2026-09-29 に外した。結果は式の中だけ)。
/// </para>
/// <para>
/// **値は受け取るだけ。**場 / カード / 演算 / 畳む前後はイベントが持っている
/// (決定ノート「式の材料はCoreがイベントに載せる」)。ここで計算し直さない。
/// </para>
/// </summary>
public sealed class CardPlayPresenter : MonoBehaviour
{
	[Header("つなぐもの")]
    [SerializeField] private UIDocument _document;
    [SerializeField] private HandView _hand;          // 自分のカードの出発点と、像の大きさを引く
    [SerializeField] private Transform _fieldPoint;   // 場のカードの出発点
    [SerializeField] private Transform _mergePoint;   // 2枚が並ぶ中心
    [SerializeField] private Transform _enemyPoint;   // 相手のカードの出発点

    [Header("手触り")]
    [SerializeField] private AnimationCurve _flyCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private AnimationCurve _popCurve;
    [SerializeField] private float _flySeconds = 0.3f;
    [SerializeField] private float _popSeconds = 0.3f;

    [Header("演出用の像")]
    [SerializeField] private CardObject _proxyPrefab;   // HandView と同じカードのプレハブ

    [Tooltip("合流点に着いたときの大きさ。手札のカードに対する倍率。" +
        "合流点は手札よりカメラから遠い(2026-09-27 時点で約4.3倍の距離)ので、1 だと小さく見える")]
    [SerializeField] private float _mergeScale = 3f;

    [Tooltip("並んだ2枚の中心どうしの間隔(ワールド)。合流点を挟んで左に場のカード、右に出したカード。" +
        "式の「場 演算子 カード」と同じ並び。倍率 3 のカードの幅は約 0.14(2026-09-29 に画面から見積り)")]
    [SerializeField] private float _cardSpacing = 0.18f;

    private CardObject _proxyA, _proxyB;   // A = 出したカード / B = 場のカード

    [Header("式")]
    [Tooltip("並んでから答えが出るまでの間。ここで演算子が入り、式が組み上がって見える")]
    [SerializeField] private float _holdBeforePop = 0.15f;

    [Tooltip("1本目の答えが出てから、2本目の式が乗るまでの間")]
    [SerializeField] private float _nextTermSeconds = 0.25f;

    [Tooltip("最後の答えが出てから次(ダメージなど)へ進むまで。**像と式は片付けずに残す**")]
    [SerializeField] private float _resultHoldSeconds = 0.4f;

    // 2026-09-29: 最初の値(計 +0.77 秒)では何が起きているか追えなかったので、各段を読む間を取った。
    // 1本・畳む手は 1.92 → 約 2.9 秒になる(見積り。計測メニューで確かめる)。
    // 2026-11-03: Battle_Main のシーンの値だけ、各段を約 6 割に縮めた(本人「8 から 3 に下げる演出はもっと早くても」)。
    // 畳みの場面は 2.0 → 約 1.35 秒(ボンの 0.3 秒を含む)。下の既定値は前のまま(Demo / Test はシーンの値で動く)
    [Header("畳みの場面(畳む式のときだけ)")]
    [Tooltip("01 計算(畳む前の値)を見せてから、段の図に切り替わるまで")]
    [SerializeField] private float _foldPauseSeconds = 0.2f;

    [Tooltip("「−N」の札が付く時間")]
    [SerializeField] private float _foldTagSeconds = 0.2f;

    [Tooltip("札が付いてから数字が落ち始めるまで。「いくつ引くか」を読む間")]
    [SerializeField] private float _foldTagHoldSeconds = 0.25f;

    [Tooltip("落ちる道筋の矢印が伸びる時間。先に行き先を見せてから数字が矢印に沿って落ちる")]
    [SerializeField] private float _foldArrowSeconds = 0.25f;

    [Tooltip("数字が上の段から下の段へ落ちる時間")]
    [SerializeField] private float _foldDropSeconds = 0.45f;

    [Tooltip("着地のボンの後、式に戻るまで")]
    [SerializeField] private float _foldHoldSeconds = 0.35f;

    private FormulaView _formula;
    private VisualElement _formulaRoot;   // クリックが計算パネルの上かを見るため(CardResultDismiss)

    /// <summary>1枚の演出を流している最中か。途中で片付けると動きが途切れるので、クリックで消す側はこれを見て待つ</summary>
    public bool IsPlaying { get; private set; }

    /// <summary>結果(像か計算パネル)が出ているか。出したのも片付けたのもこのクラスなので、自分で覚えておく</summary>
    public bool HasResult { get; private set; }

    /// <summary>画面の点が計算パネルの上か。パネルの上を押したときは消さない(窓の中は閉じない、の先例と同じ)</summary>
    public bool IsOverResult(Vector3 screenPosition) => _formulaRoot != null && PanelHitTest.Contains(_formulaRoot, screenPosition);

    /// <summary>
    /// 式1本ぶんの値。イベントの FormationTerm を写しただけのもの。
    /// **Unity 側で作れる形にしてあるのは仮再生のため**(FormationTerm のコンストラクタは internal)。
    /// </summary>
    private readonly struct Line
    {
        public readonly Formation Op;
        public readonly int Raw;     // 畳む前
        public readonly int Value;   // 畳んだ後 = 目標と一致した値

        public Line(Formation op, int raw, int value) { Op = op; Raw = raw; Value = value; }
    }

    private bool _bound;
    private bool Bind()
    {
        if(_bound) { return _formula != null; }
        _bound = true;

        var root = _document != null ? _document.rootVisualElement : null;
        if(root == null)
        {
            Debug.LogError("CardPlayPresenter: UIDocument が未設定か、まだ構築されていない。", this);
            return false;
        }

        if(_hand == null)
        {
            Debug.LogError("CardPlayPresenter: _hand が未設定。", this);
            return false;
        }

        if(_fieldPoint == null)
        {
            Debug.LogError("CardPlayPresenter: _fieldPoint が未設定。", this);
            return false;
        }
        if(_mergePoint == null)
        {
            Debug.LogError("CardPlayPresenter: _mergePoint が未設定。", this);
            return false;
        }
        if(_enemyPoint == null)
        {
            Debug.LogError("CardPlayPresenter: _enemyPoint が未設定。", this);
            return false;
        }

        _formula = FormulaView.Bind(root, "_formulaWindow");
        _formulaRoot = root.Q<VisualElement>("_formulaWindow");
        return _formula != null;
    }

    private void Awake()
    {
        if (_proxyPrefab == null)
        {
            Debug.LogError("CardPlayPresenter: _proxyPrefab が未設定。", this);
            return;
        }
        _proxyA = CreateProxy("Proxy_Played");
        _proxyB = CreateProxy("Proxy_Field");
    }

    /// <summary>
    /// 演出専用の像。**選択の当たり判定は持たせない。**
    /// CardObject は Awake で自分に BoxCollider を付けるので、ここで切らないと
    /// CardPicker の Raycast に拾われ、手札として選べてしまう。
    /// </summary>
    private CardObject CreateProxy(string proxyName)
    {
        var proxy = Instantiate(_proxyPrefab, transform);
        proxy.name = proxyName;
        foreach (var c in proxy.GetComponentsInChildren<Collider>(true)) { c.enabled = false; }
        proxy.gameObject.SetActive(false);
        return proxy;
    }

    /// <summary>
    /// 監督からの呼び出し口。
    ///
    /// <para>
    /// 出発点: 自分のカードなら手札のその1枚(飛んでいる間は隠す)。
    /// 相手のカードなら、キャラクターがカードを放った位置(<paramref name="enemyLaunch"/>)。写し取れていなければ _enemyPoint。
    /// **隠したカードは戻さない。**演出の後の HandView.Render が手札を配り直すので、
    /// ここで戻すと子イベント(ダメージ等)の再生中に出したカードが手札に見えてしまう。
    /// </para>
    /// </summary>
    public IEnumerator Play(CardPlayedEvent e, CardLaunch enemyLaunch = default)
    {
        if (e == null || !e.IsPlaying || e.FormationTerms.Count == 0) { yield break; }
        if (!Bind() || _proxyA == null) { yield break; }

        var scale = _hand.CardScale;
        Vector3 fromPos = _enemyPoint.position;
        Quaternion fromRot = _enemyPoint.rotation;
        Vector3 startScale = scale;
        CardObject hide = null;

        if (e.Actor == BattleActor.Player && _hand.TryGetCard(e.CardInstanceId, out var src))
        {
            fromPos = src.transform.position;
            fromRot = src.transform.rotation;
            // 手札が多いと HandView がカードを縮めている。出発は手札で見えていた大きさから(着く大きさは scale のまま)
            startScale = src.transform.lossyScale;
            hide = src;
        }
        else if (e.Actor == BattleActor.Enemy && enemyLaunch.Valid)
        {
            fromPos = enemyLaunch.Position;
            fromRot = enemyLaunch.Rotation;
            startScale = ScaleToLongSide(scale, enemyLaunch.LongSide);
        }

        var lines = new List<Line>(e.FormationTerms.Count);
        foreach (var term in e.FormationTerms) { lines.Add(new Line(term.Op, term.Raw, term.Value)); }

        yield return PlayFormula(e.CardNumber, e.CardName, fromPos, fromRot, startScale, e.FieldTopNumber, scale, hide, lines);
    }

    /// <summary>
    /// 前のカードの結果(像2枚と計算パネル)を片付ける。相手が次のカードを**押し始める前**に監督が呼ぶ
    /// (片付けないと、押している間ずっと前の結果が手前に残り、押す動きが見えない)。
    /// 自分のカードは今までどおり、次の像が出る時点で入れ替わる。
    /// </summary>
    public void ClearResult()
    {
        if (_proxyA != null) { _proxyA.gameObject.SetActive(false); }
        if (_proxyB != null) { _proxyB.gameObject.SetActive(false); }
        if (_formula != null)
        {
            _formula.Clear();
            _formula.Hide();
        }
        HasResult = false;
    }

    /// <summary>
    /// 像(手札と同じカード)の長辺が <paramref name="longSide"/> になる大きさ。
    /// キャラクターが持つカードと手札のカードは別のモデルなので、長辺を実測して揃える。
    /// </summary>
    private Vector3 ScaleToLongSide(Vector3 scale, float longSide)
    {
        _proxyA.transform.localScale = scale;   // 像はこのクラスの子(拡縮1)なので、手札と同じ大きさにしてから測る
        float proxyLong = MeshMeasure.LongSide(_proxyA.transform);
        return proxyLong > 0f ? scale * (longSide / proxyLong) : scale;
    }

    /// <summary>
    /// 1枚の使用を通しで流す。
    ///
    /// <para>
    /// **合図はすべて1本の Sequence から出す。**待ち時間を別々に持つと、そのずれで見た目が食い違う(工程3の条件)。
    /// </para>
    /// <para>
    /// 式が2本のとき: カードの演出は1回だけ。1本目のボンの後、2本目が同じ枠に乗る(2本とも残す)。
    /// </para>
    /// </summary>
    private IEnumerator PlayFormula(
        int cardNumber, string cardName, Vector3 fromPos, Quaternion fromRot, Vector3 startScale,
        int fieldNumber, Vector3 scale, CardObject hideDuring,
        IReadOnlyList<Line> lines)
    {
        if (!Bind() || _proxyA == null || _proxyB == null || lines.Count == 0) { yield break; }

        int rows = Mathf.Min(lines.Count, _formula.RowCount);
        if (lines.Count > _formula.RowCount)
        {
            Debug.LogWarning($"CardPlayPresenter: 式が {lines.Count} 本あるが、行は {_formula.RowCount} 本しか無い。", this);
        }

        // 0: 2枚が出る。前の像と式はここで入れ替わる(像は置き直し、式は枠ごと消える)
        if (hideDuring != null) { hideDuring.gameObject.SetActive(false); }
        Place(_proxyA, cardNumber, cardName, fromPos, fromRot, startScale);   // 着いたときの大きさは BuildFly が scale から決める
        Place(_proxyB, fieldNumber, "", _fieldPoint.position, _fieldPoint.rotation, scale);   // 場は卓の上でも数字だけなので名前は出さない
        _formula.Clear();
        _formula.Show();

        HasResult = true;
        IsPlaying = true;
        var seq = BuildSequence(lines, rows, fieldNumber, cardNumber, scale);
        yield return seq.WaitForCompletion();
        IsPlaying = false;
    }

    /// <summary>
    /// 流れを1本の Sequence に組む。<b>長さの計測(MeasureSeconds)もこれを使う</b>ので、
    /// 本番と計測で組み方が食い違わない。
    /// </summary>
    private Sequence BuildSequence(IReadOnlyList<Line> lines, int rows, int fieldNumber, int cardNumber, Vector3 scale)
    {
        var seq = DOTween.Sequence().SetLink(gameObject)
            .Append(BuildFly(scale));

        for (int i = 0; i < rows; i++)
        {
            // 2本目以降は1本目の答えが出た後、同じ枠の下に乗る
            if (i > 0) { seq.AppendInterval(_nextTermSeconds); }
            AppendTerm(seq, i, lines[i], fieldNumber, cardNumber);
        }

        // 答えを読む間を置いてから次へ。像と式は次のカード使用まで残す
        seq.AppendInterval(_resultHoldSeconds);
        return seq;
    }

    /// <summary>
    /// 式1本ぶん。
    ///
    /// <para>
    /// 畳まない式: 「場 演算子 カード =」→ ボン(答え)。
    /// </para>
    /// <para>
    /// 畳む式: 01 計算(畳む前の値でボン)→ 02 折り返し(段の図で「−N」の札が付き、数字が下の段へ落ちる)
    /// → 着地(落ちた数字がボン)→ 03 式に戻り「→ 値」。
    /// 落ちるのは1回だけ。−10 以上でも段を刻まない(2026-09-29 決定)。
    /// </para>
    /// </summary>
    private void AppendTerm(Sequence seq, int row, Line line, int fieldNumber, int cardNumber)
    {
        bool folded = line.Raw != line.Value;

        // 並んだ: パネルが「場 演算子 カード =」を**まとめて**出す。
        // 数字だけ先に出すと、後から入る演算子のぶん文字が横にずれて「2 4 → 2 + 4」と揺れる
        seq.AppendCallback(() => ShowTerm(row, fieldNumber, cardNumber, line.Op))
           .AppendInterval(_holdBeforePop)
           // 01 計算: 答えの欄に畳む前の値(畳まない式ならそのまま最終の値)
           .AppendCallback(() =>
           {
               _formula.SetRawOnly(row, line.Raw);
               _formula.SetResultScale(row, 0f);
           })
           .Append(PopTween(v => _formula.SetResultScale(row, v)));

        if (!folded) { return; }

        seq.AppendInterval(_foldPauseSeconds)
           // 02 折り返し: 式を段の図に切り替え、札を付ける
           .AppendCallback(() => _formula.EnterFold(row, line.Raw, line.Value))
           .Append(DOVirtual.Float(0f, 1f, _foldTagSeconds, v => _formula.SetFoldTagScale(row, v)).SetEase(Ease.OutBack))
           .AppendInterval(_foldTagHoldSeconds)
           // 行き先を先に見せる: 矢印が出発点から着地点へ伸びる
           .Append(DOVirtual.Float(0f, 1f, _foldArrowSeconds, v => _formula.SetFoldArrow(row, v)).SetEase(Ease.OutQuad))
           // 上の段から下の段へ、矢印に沿ってまっすぐ落ちる
           .Append(DOVirtual.Float(0f, 1f, _foldDropSeconds, v => _formula.SetFoldDrop(row, v)).SetEase(Ease.InOutQuad))
           // 着地: 落ちた数字を畳んだ後の値に替えてボン
           .AppendCallback(() =>
           {
               _formula.LandFold(row, line.Value);
               _formula.SetFoldDropScale(row, 0f);
           })
           .Append(PopTween(v => _formula.SetFoldDropScale(row, v)))
           .AppendInterval(_foldHoldSeconds)
           // 03 着地: 式に戻り「畳む前 → 畳んだ後」で残す
           .AppendCallback(() =>
           {
               _formula.ExitFold(row);
               _formula.SetResult(row, line.Raw, line.Value);
               _formula.SetResultScale(row, 1f);
           });
    }

    /// <summary>
    /// 飛ぶ部分。2枚が合流点の左右へ寄って並ぶ(重ならない)。見た目の大きさを揃えるため拡大する。
    /// 左に場のカード、右に出したカード。式の「場 演算子 カード」と同じ並びにして、どの数字の元かを揃える。
    /// </summary>
    private Sequence BuildFly(Vector3 scale)
    {
        var to = _mergePoint;
        var half = to.right * (_cardSpacing * 0.5f);
        var mergeScale = scale * _mergeScale;
        return DOTween.Sequence()
            .Append(_proxyA.transform.DOMove(to.position + half, _flySeconds).SetEase(_flyCurve))
            .Join(_proxyA.transform.DORotateQuaternion(to.rotation, _flySeconds).SetEase(_flyCurve))
            .Join(_proxyA.transform.DOScale(mergeScale, _flySeconds).SetEase(_flyCurve))
            .Join(_proxyB.transform.DOMove(to.position - half, _flySeconds).SetEase(_flyCurve))
            .Join(_proxyB.transform.DORotateQuaternion(to.rotation, _flySeconds).SetEase(_flyCurve))
            .Join(_proxyB.transform.DOScale(mergeScale, _flySeconds).SetEase(_flyCurve));
    }

    /// <summary>式1本ぶんのパネルを出す(答えはまだ出さない)</summary>
    private void ShowTerm(int row, int fieldNumber, int cardNumber, Formation op)
    {
        _formula.SetOperands(row, fieldNumber, cardNumber);
        _formula.SetOperator(row, op);
    }

    /// <summary>
    /// 一度大きくして戻す。**同時に膨らむものは同じ1本の値 v で動かす**(別々に動かすとずれる)。
    /// _popCurve が空(キーが無い)ならオーバーシュートする既定の形を使う。
    /// </summary>
    private Tween PopTween(TweenCallback<float> apply)
    {
        var tween = DOVirtual.Float(0f, 1f, _popSeconds, apply);
        return _popCurve != null && _popCurve.length > 0
            ? tween.SetEase(_popCurve)
            : tween.SetEase(Ease.OutBack);
    }

    /// <summary>
    /// 像を出発点に置く。像は CardPlayPresenter の子(拡縮1)なので、
    /// 大きさは手札のカードの lossyScale を localScale にそのまま写す。
    /// </summary>
    private static void Place(CardObject proxy, int number, string cardName, Vector3 position, Quaternion rotation, Vector3 scale)
    {
        proxy.BindFace(number, cardName);
        proxy.transform.SetPositionAndRotation(position, rotation);
        proxy.transform.localScale = scale;
        proxy.gameObject.SetActive(true);
    }

    // ───── 位置合わせと仮再生(見た目の調整用。ゲームの動きには関わらない) ─────

    [Header("位置合わせ用")]
    [SerializeField] private float _gizmoRadius = 0.1f;

    /// <summary>Scene ビューに3点と飛ぶ道筋を描く</summary>
    private void OnDrawGizmos()
    {
        DrawPoint(_fieldPoint, Color.cyan);
        DrawPoint(_enemyPoint, Color.red);
        DrawPoint(_mergePoint, Color.yellow);

        if (_mergePoint == null) { return; }
        Gizmos.color = Color.white;
        if (_fieldPoint != null) { Gizmos.DrawLine(_fieldPoint.position, _mergePoint.position); }
        if (_enemyPoint != null) { Gizmos.DrawLine(_enemyPoint.position, _mergePoint.position); }
    }

    private void DrawPoint(Transform point, Color color)
    {
        if (point == null) { return; }
        Gizmos.color = color;
        Gizmos.DrawWireSphere(point.position, _gizmoRadius);

    //UnityEditorはビルドに入らない
    #if UNITY_EDITOR
        UnityEditor.Handles.Label(point.position, point.name);
    #endif
    }

    // 仮再生の値は**実際に成立する組み合わせを手で書いたもの**(2026-09-28 に Core の出力で確かめた例)。
    // ここでルールを計算しているわけではない。相手側から出すので手札には触らない。

    [ContextMenu("仮再生/式1本(4 + 4 = 8 → 3)")]
    private void PreviewOneTerm() => Preview(4, 4, new[] { new Line(Formation.Sum, 8, 3) });

    [ContextMenu("仮再生/式1本(|1 − 4| = 3)")]
    private void PreviewAbs() => Preview(1, 4, new[] { new Line(Formation.Subtraction, 3, 3) });

    [ContextMenu("仮再生/式2本(3 + 4 = 7 → 2 と 3 × 4 = 12 → 2)")]
    private void PreviewTwoTerms() => Preview(3, 4, new[] {
        new Line(Formation.Sum, 7, 2),
        new Line(Formation.Multiplication, 12, 2) });

    /// <summary>
    /// 1手の長さを場合分けで出す。**本番と同じ BuildSequence で組み、Duration を読んだらすぐ捨てる**
    /// (再生しないので画面は動かない)。秒数は Sequence の設計上の長さで、フレームの揺れは含まない。
    /// 長さは畳むかどうかと本数だけで決まり、数字の中身には依らない。
    /// </summary>
    [ContextMenu("計測/1手の長さ(秒)")]
    private void MeasureSeconds()
    {
        if (!Application.isPlaying) { Debug.LogWarning("Play 中に使うこと", this); return; }
        if (!Bind() || _proxyA == null || _proxyB == null) { return; }

        var plain = new Line(Formation.Sum, 3, 3);    // 畳まない
        var folded = new Line(Formation.Sum, 8, 3);   // 畳む
        Debug.Log("[計測] 1手の長さ(秒)"
            + $" / 1本・畳まない {Measure(plain)}"
            + $" / 1本・畳む {Measure(folded)}"
            + $" / 2本・畳まない {Measure(plain, plain)}"
            + $" / 2本・片方畳む {Measure(plain, folded)}"
            + $" / 2本・両方畳む {Measure(folded, folded)}", this);
    }

    private string Measure(params Line[] lines)
    {
        var seq = BuildSequence(lines, Mathf.Min(lines.Length, _formula.RowCount), 0, 0, _hand.CardScale);
        float seconds = seq.Duration();
        seq.Kill();
        return seconds.ToString("F2");
    }

    private void Preview(int field, int card, Line[] lines)
    {
        if (!Application.isPlaying) { Debug.LogWarning("Play 中に使うこと", this); return; }
        if (!Bind()) { return; }
        StartCoroutine(PlayFormula(card, "Preview", _enemyPoint.position, _enemyPoint.rotation, _hand.CardScale, field, _hand.CardScale, null, lines));
    }
}
