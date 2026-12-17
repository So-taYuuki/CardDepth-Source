using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BattleLogic.Core.Battle;                 // BattleActor
using BattleLogic.Core.Battle.ForUnity;        // CardView
using DG.Tweening;

/// <summary>
/// ドロー1回ぶんの演出(工程4)。監督(BattleEventPlayer)から DrawAppliedEvent ごとに呼ばれる。
///
/// <para>
/// 山札の上から像が飛び、手札に着いたところで本物のカードに入れ替わる。
/// 山札の枚数は飛び出す時点で減らす。相手のドローは裏向きの像が _enemyHandPoint へ飛ぶだけ
/// (**中身は見せない**。相手の手札は枚数だけ)。
/// </para>
/// <para>
/// **引いたカードの中身はイベントに無い**(枚数だけ)ので、行動後の手札との差分で拾う。
/// 手札の表示(HandView)は Present の最後まで行動前のままなので、
/// 「行動後の手札にあって、いま並んでいないカード」が引いた札。
/// Core はドローを手札の末尾に足す(ActorState.AddHandOfCards)ので、
/// 1回の Present にドローが複数あっても、差分の先頭から順に割り当てれば引いた順と一致する。
/// </para>
/// <para>
/// **手札に入る枚数は HandCountAfter − HandCountBefore。**DrawCount は手札上限で溢れて
/// 場の底へ行った札も数えている。溢れた札は山札から減らすだけで、飛ばさない。
/// </para>
/// <para>
/// 山札の途中補充(0枚になって場から戻す)はイベントに載らないので、
/// 演出中の山札の枚数はそのときだけずれる。最後の DeckView.Render で正しい値に戻る。
/// </para>
/// </summary>
public sealed class DrawPresenter : MonoBehaviour
{
    [Header("つなぐもの")]
    [SerializeField] private HandView _hand;
    [SerializeField] private DeckView _deck;
    [SerializeField] private Transform _enemyHandPoint;   // 相手のドローの行き先

    [Header("演出用の像")]
    [SerializeField] private CardObject _cardPrefab;   // HandView と同じカードのプレハブ(自分のドロー)
    [SerializeField] private GameObject _backPrefab;   // DeckView と同じ裏面のプレハブ(相手のドロー)

    [Header("手触り")]
    [SerializeField] private AnimationCurve _flyCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private float _flySeconds = 0.35f;

    [Tooltip("2枚以上引いたとき、1枚ごとに飛び出しをずらす間")]
    [SerializeField] private float _staggerSeconds = 0.1f;

    [Tooltip("最後の1枚が着いてから次へ進むまで")]
    [SerializeField] private float _holdSeconds = 0.1f;

    private readonly List<CardObject> _faceProxies = new List<CardObject>();
    private readonly List<GameObject> _backProxies = new List<GameObject>();

    /// <param name="actor">引いた側</param>
    /// <param name="drawCount">山札から出た枚数(溢れた札を含む)</param>
    /// <param name="toHand">手札に入った枚数</param>
    /// <param name="playerHandAfter">行動後の自分の手札。自分のドローで引いた札を拾うのに使う</param>
    public IEnumerator Play(BattleActor actor, int drawCount, int toHand, IReadOnlyList<CardView> playerHandAfter)
    {
        if (_hand == null || _deck == null)
        {
            Debug.LogError("DrawPresenter: _hand / _deck が未設定。", this);
            yield break;
        }

        // 山札の上の位置は、減らす**前**に取る(減らすと一番上が1枚下になる)
        var from = _deck.Top;
        _deck.Render(Mathf.Max(0, _deck.Count - drawCount));

        if (toHand <= 0) { yield break; }

        Sequence seq;
        if (actor == BattleActor.Player) { seq = BuildPlayer(from, toHand, playerHandAfter); }
        else if (actor == BattleActor.Enemy) { seq = BuildEnemy(from, toHand); }
        else
        {
            // System* は初期手札の配りでしか使われず、そのイベントは Core の中で捨てられて届かない
            Debug.LogWarning($"DrawPresenter: 想定外の Actor {actor}。演出を飛ばす。", this);
            yield break;
        }

        if (seq == null) { yield break; }
        yield return seq.WaitForCompletion();
    }

    /// <summary>
    /// 自分のドロー。手札を「いま並んでいる札 + 今回引いた札」で先に並べ直し、
    /// 引いた札だけ隠して、その定位置へ像を飛ばす。着いたら像と本物を入れ替える。
    ///
    /// <para>
    /// **位置を決めるのは HandView だけ。**並べ直しは Render に任せ、ここは結果の transform を読むだけ。
    /// 隠した札を戻すのは SetActive だけ(CardPlayPresenter が出したカードを隠すのと同じ扱い)。
    /// </para>
    /// </summary>
    private Sequence BuildPlayer(Transform from, int toHand, IReadOnlyList<CardView> handAfter)
    {
        if (_cardPrefab == null) { Debug.LogError("DrawPresenter: _cardPrefab が未設定。", this); return null; }
        if (handAfter == null) { return null; }

        // 行動後の手札の並びのまま、「いま並んでいる札」と「今回引いた札」だけを残す。
        // 使ったカード(もう手札に無い)はここで抜ける。後のドローで引く札はまだ入れない。
        var next = new List<CardView>(handAfter.Count);
        var drawn = new List<CardView>(toHand);
        foreach (var card in handAfter)
        {
            if (_hand.TryGetCard(card.Id.Value, out _)) { next.Add(card); }
            else if (drawn.Count < toHand) { next.Add(card); drawn.Add(card); }
        }

        if (drawn.Count < toHand)
        {
            // 差分が枚数に足りない = 手札に入る経路がドロー以外にもある。起きたら声を出させる
            Debug.LogWarning($"DrawPresenter: 手札に入った {toHand} 枚のうち {drawn.Count} 枚しか差分に見つからない。", this);
        }

        _hand.Render(next);

        var seq = DOTween.Sequence().SetLink(gameObject);
        float fromLong = LongSide(from);
        for (int i = 0; i < drawn.Count; i++)
        {
            if (!_hand.TryGetCard(drawn[i].Id.Value, out var target)) { continue; }
            target.gameObject.SetActive(false);

            var proxy = FaceProxy(i);
            proxy.BindFace(drawn[i].CardNumber, drawn[i].CardName);

            // 出発時は山札の1枚と同じ長さに合わせる(山札とカードは別のモデルなので、長辺を実測して揃える)
            var endScale = target.transform.lossyScale;
            float targetLong = LongSide(target.transform);
            var startScale = targetLong > 0f ? endScale * (fromLong / targetLong) : endScale;

            proxy.transform.SetPositionAndRotation(from.position, from.rotation);
            proxy.transform.localScale = startScale;
            proxy.gameObject.SetActive(true);

            var land = target;
            seq.Join(DOTween.Sequence()
                .AppendInterval(i * _staggerSeconds)
                .Append(proxy.transform.DOMove(land.transform.position, _flySeconds).SetEase(_flyCurve))
                .Join(proxy.transform.DORotateQuaternion(land.transform.rotation, _flySeconds).SetEase(_flyCurve))
                .Join(proxy.transform.DOScale(endScale, _flySeconds).SetEase(_flyCurve))
                .AppendCallback(() =>
                {
                    land.gameObject.SetActive(true);
                    proxy.gameObject.SetActive(false);
                }));
        }

        seq.AppendInterval(_holdSeconds);
        return seq;
    }

    /// <summary>相手のドロー。裏向きの像が _enemyHandPoint へ飛んで消える。</summary>
    private Sequence BuildEnemy(Transform from, int toHand)
    {
        if (_backPrefab == null || _enemyHandPoint == null)
        {
            Debug.LogError("DrawPresenter: _backPrefab / _enemyHandPoint が未設定。", this);
            return null;
        }

        var seq = DOTween.Sequence().SetLink(gameObject);
        for (int i = 0; i < toHand; i++)
        {
            var proxy = BackProxy(i);
            proxy.transform.SetPositionAndRotation(from.position, from.rotation);
            proxy.transform.localScale = from.lossyScale;   // 像はこのクラスの子(拡縮1)なので lossyScale を写す
            proxy.SetActive(true);

            seq.Join(DOTween.Sequence()
                .AppendInterval(i * _staggerSeconds)
                .Append(proxy.transform.DOMove(_enemyHandPoint.position, _flySeconds).SetEase(_flyCurve))
                .Join(proxy.transform.DORotateQuaternion(_enemyHandPoint.rotation, _flySeconds).SetEase(_flyCurve))
                .AppendCallback(() => proxy.SetActive(false)));
        }

        seq.AppendInterval(_holdSeconds);
        return seq;
    }

    /// <summary>
    /// 演出専用の像。**当たり判定は切る**(CardPlayPresenter.CreateProxy と同じ理由:
    /// CardObject は Awake で BoxCollider を付けるので、切らないと手札として選べてしまう)。
    /// 足りなければその場で足す。
    /// </summary>
    private CardObject FaceProxy(int index)
    {
        while (_faceProxies.Count <= index)
        {
            var proxy = Instantiate(_cardPrefab, transform);
            proxy.name = $"Proxy_Draw{_faceProxies.Count}";
            foreach (var c in proxy.GetComponentsInChildren<Collider>(true)) { c.enabled = false; }
            proxy.gameObject.SetActive(false);
            _faceProxies.Add(proxy);
        }
        return _faceProxies[index];
    }

    private GameObject BackProxy(int index)
    {
        while (_backProxies.Count <= index)
        {
            var proxy = Instantiate(_backPrefab, transform);
            proxy.name = $"Proxy_EnemyDraw{_backProxies.Count}";
            proxy.SetActive(false);
            _backProxies.Add(proxy);
        }
        return _backProxies[index];
    }

    /// <summary>ワールドでの長辺(CardPlayPresenter と同じ測り方)</summary>
    private static float LongSide(Transform t) => MeshMeasure.LongSide(t);

    // ───── 仮再生(見た目の調整用) ─────
    // 自分のドローは CardView を Unity 側で作れない(コンストラクタが internal)ので、相手側だけ。
    // 山札の枚数は次の本物の Render で正しい値に戻る。

    [ContextMenu("仮再生/相手が1枚引く")]
    private void PreviewEnemyOne() => PreviewEnemy(1);

    [ContextMenu("仮再生/相手が2枚引く")]
    private void PreviewEnemyTwo() => PreviewEnemy(2);

    private void PreviewEnemy(int count)
    {
        if (!Application.isPlaying) { Debug.LogWarning("Play 中に使うこと", this); return; }
        StartCoroutine(Play(BattleActor.Enemy, count, count, null));
    }
}
