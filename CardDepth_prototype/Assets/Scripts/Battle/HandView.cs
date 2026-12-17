using System.Collections.Generic;
using UnityEngine;
using BattleLogic.Core.Battle.ForUnity;

/// <summary>
/// 手札の3D表示。ルールや入力はもたない。
///
/// **カードは円弧の上に置く。**「横に並べて端を下げる」の近似ではなく、
/// 手前下にある1点(pivot)を中心に回した位置へ置くので、
/// 傾きと位置が必ず一致する = 手で扇を持ったときの形になる。
/// 端が下がるのは円弧の性質として自動的に出るので、drop の指定は要らない。
/// </summary>
public sealed class HandView : MonoBehaviour
{
    [SerializeField] private CardObject _prefab;
    [SerializeField] private int _capacity = 15;             // HandLimit(15) の写し

    [Header("扇の形")]
    [Tooltip("隣のカードへ進む量。カード幅に対する割合。0.45 なら 45% ずつずれる。" +
        "**1枚が見えている幅がこれ**なので、選びやすさに直結する")]
    [SerializeField] private float _spacingRatio = 0.68f;

    [Tooltip("1枚あたりの傾き(度)。大きいほど強く反る")]
    [SerializeField] private float _anglePerCard = 6f;

    [Tooltip("扇全体の開き角の上限(度)。手札が増えても広がりすぎないよう詰める。0 で無効")]
    [SerializeField] private float _maxSpread = 50f;

    [Tooltip("1枚が見えている幅の下限(カード幅に対する割合)。手札が多くて扇が上限で詰まり、" +
        "見えている幅がこれを下回るときは、**カードを小さくして**この割合を保つ(位置と傾きは変えない)。" +
        "カードの数字は真ん中にあるので、隠れないのは 0.6 前後。0 で無効(縮めない)")]
    [SerializeField] private float _minVisibleRatio = 0f;

    [Tooltip("重なり順 兼 z-fighting よけ。表示が逆(左が手前)なら符号を変える")]
    [SerializeField] private float _depthStep = 0.002f;

    [Header("強調")]
    [Tooltip("カーソルが乗ったときに真上へ飛び出す量。カード幅に対する割合")]
    [SerializeField] private float _hoverLiftRatio = 0.20f;

    [Tooltip("選択中に飛び出す量。**hover と見分けが付く差**を付けること")]
    [SerializeField] private float _selectedLiftRatio = 0.35f;

    private CardObject[] _cards;
    private float _cardWidth = 1f;          // 縮める前の幅
    private float _cardHeight = 1f;         // 縮める前の高さ(長辺)
    private Vector3 _baseLocalScale = Vector3.one;   // prefab のままの大きさ。縮めるのはこれに掛ける
    private float _shrink = 1f;             // いまの縮め具合(1 = そのまま)。Render が決める

    // Render が決めた定位置。**飛び出しはここからの差分**として足す。
    // 毎フレーム扇を計算し直さずに済み、戻すときも base に戻すだけでよい。
    private Vector3[] _basePositions;
    private Quaternion[] _baseRotations;
    private int _count;

    private CardObject _hovered, _selected;

    private void Awake()
    {
        _cards = new CardObject[_capacity];
        _basePositions = new Vector3[_capacity];
        _baseRotations = new Quaternion[_capacity];

        for (int i = 0; i < _capacity; i++)
        {
            _cards[i] = Instantiate(_prefab, transform);
            _cards[i].gameObject.SetActive(false);
        }

        _cardWidth = MeasureCardWidth(_cards[0]);
        _cardHeight = MeshMeasure.LongSide(_cards[0].transform);
        _baseLocalScale = _cards[0].transform.localScale;
    }

    /// <summary>
    /// カードの短辺(幅)を実測する。**モデルを差し替えても扇が壊れないため。**
    ///
    /// カードは必ず「厚み &lt; 幅 &lt; 高さ」なので、**3辺の真ん中が幅**。
    /// どの軸が幅かは Blender の書き出し方で変わるので、軸を決め打ちしない。
    /// </summary>
    private static float MeasureCardWidth(CardObject card)
    {
        var filter = card.GetComponentInChildren<MeshFilter>();
        if (filter == null || filter.sharedMesh == null) { return 1f; }

        var size = Vector3.Scale(filter.sharedMesh.bounds.size, filter.transform.lossyScale);

        // Clamp(a, min(b,c), max(b,c)) は3つの中央値を取る書き方。
        float width = Mathf.Clamp(size.x, Mathf.Min(size.y, size.z), Mathf.Max(size.y, size.z));
        return width > 0.0001f ? width : 1f;
    }

    public void Render(IReadOnlyList<CardView> hand)
    {
        if (hand.Count > _cards.Length)
        {
            // Core が HandLimit を変えると 16枚目以降が黙って消える。声を出させる。
            Debug.LogError($"[HandView] 手札 {hand.Count} 枚がプール {_cards.Length} を超えた。", this);
        }

        _count = Mathf.Min(hand.Count, _cards.Length);
        int count = _count;

        // 開き角。手札が増えたぶんだけ1枚あたりを詰めて、扇全体の幅を一定に保つ。
        // **角度を詰めると弧長も同じ比率で詰まる**ので、枚数が多いほど重なりが深くなる。
        float anglePerCard = _anglePerCard;
        if (_maxSpread > 0f && count > 1)
        {
            float spread = _anglePerCard * (count - 1);
            if (spread > _maxSpread) { anglePerCard = _maxSpread / (count - 1); }
        }

        // 半径は「1枚ぶんの傾きで、1枚ぶんの間隔だけ進む」ように決める。
        //   弧長 = 半径 × 角度(ラジアン)  →  半径 = 間隔 / 角度
        // これで間隔と傾きが必ず噛み合い、傾いているのに詰まっている、が起きない。
        float spacing = _cardWidth * _spacingRatio;
        float angleRad = Mathf.Max(_anglePerCard, 0.01f) * Mathf.Deg2Rad;
        float radius = spacing / angleRad;
        var pivot = Vector3.down * radius;   // 中央のカードが原点に来る位置

        // 1枚が見えている幅(カード幅に対する割合)。半径は固定なので、上限で角度を詰めた比率だけ狭くなる。
        // 下限を割るなら、**隣との間隔はそのままカードだけ小さくする** = 見えている割合が下限に戻り、
        // 扇の幅も広がらない(HUD に掛からない)。数字が隠れないことを、カードの大きさより優先した(本人・10-19 の A)
        float visible = _spacingRatio * anglePerCard / Mathf.Max(_anglePerCard, 0.01f);
        _shrink = _minVisibleRatio > 0f && visible < _minVisibleRatio ? visible / _minVisibleRatio : 1f;

        // カードの原点は下の辺にある。そのまま縮めると上が下がるので、
        // 縮めた高さの半分だけ扇の外向きへ出して、**カードの真ん中(数字)の高さを保つ**
        float centerKeep = _cardHeight * 0.5f * (1f - _shrink);

        for (int i = 0; i < _cards.Length; i++)
        {
            if (i >= count) { _cards[i].gameObject.SetActive(false); continue; }

            var card = _cards[i];
            card.gameObject.SetActive(true);
            card.Bind(hand[i]);
            card.transform.localScale = _baseLocalScale * _shrink;

            float t = i - (count - 1) * 0.5f;              // 中央が 0、左右が ±
            var rotation = Quaternion.Euler(0f, 0f, -t * anglePerCard);

            // pivot を中心に回した先が、そのカードの位置。**傾きと位置が同じ回転から出る。**
            _basePositions[i] =
                pivot + rotation * (Vector3.up * (radius + centerKeep)) + Vector3.back * (i * _depthStep);
            _baseRotations[i] = rotation;
        }

        // 手札が配り直されると同じ CardObject が別のカードになる。**強調は持ち越さない。**
        // 選び直しは CardSelection と HandHighlight が次のフレームに入れ直す。
        _hovered = null;
        _selected = null;
        ApplyHighlight();
    }

    /// <summary>
    /// いま手札に出ているカードを Id で探す。演出の出発点を知るため。
    /// **transform は読むだけにすること**(位置を決めるのはこのクラスだけ)。
    /// </summary>
    public bool TryGetCard(int instanceId, out CardObject card)
    {
        for (int i = 0; i < _count; i++)
        {
            if (_cards[i].Card != null && _cards[i].Id.Value == instanceId)
            {
                card = _cards[i];
                return true;
            }
        }
        card = null;
        return false;
    }

    /// <summary>
    /// 手札のカード1枚のワールドでの大きさ(**縮める前**)。相手のカードの像・場に出した像もこれに揃える。
    /// 手札が多くて縮めている間も、像の大きさは変えない(縮むのは手札の中の見え方だけ)。
    /// いま手札で縮んでいる大きさが要るときは、そのカードの transform.lossyScale を読む。
    /// </summary>
    public Vector3 CardScale => _cards != null && _cards.Length > 0
        ? Vector3.Scale(transform.lossyScale, _baseLocalScale)
        : Vector3.one;

    /// <summary>
    /// いま強調するカードを差し替える。**位置を決めるのはこのクラスだけ**なので、
    /// 外から transform を触らないこと(次の Render で消える)。
    /// </summary>
    public void SetHighlight(CardObject hovered, CardObject selected)
    {
        if (ReferenceEquals(hovered, _hovered) && ReferenceEquals(selected, _selected)) { return; }

        _hovered = hovered;
        _selected = selected;
        ApplyHighlight();
    }

    /// <summary>
    /// 定位置に飛び出しぶんを足して置き直す。
    ///
    /// <para>
    /// 飛び出した札は**真上へ平行移動**し、他のどの札よりも手前に出る。
    /// **扇の外向き(半径方向)には動かさない。**半径方向だと、端の札が斜め上へ逃げて
    /// 「持ち上げた」ように見えない。**扇の傾きはそのまま**(戻すと札が別物に見える)。
    /// </para>
    /// </summary>
    private void ApplyHighlight()
    {
        // 飛び出したカードが隣に隠れないよう、全部より手前へ出す量。
        float front = _cards.Length * _depthStep;

        for (int i = 0; i < _count; i++)
        {
            var card = _cards[i];

            // **選択中は hover を足さない。**2重に飛ぶと、選択とカーソルの区別が付かなくなる。
            float lift =
                ReferenceEquals(card, _selected) ? _selectedLiftRatio :
                ReferenceEquals(card, _hovered) ? _hoverLiftRatio : 0f;

            bool lifted = lift > 0f;

            card.transform.localPosition = lifted
                ? _basePositions[i] + Vector3.up * (_cardWidth * _shrink * lift) + Vector3.back * front
                : _basePositions[i];

            card.transform.localRotation = _baseRotations[i];
        }
    }
}
