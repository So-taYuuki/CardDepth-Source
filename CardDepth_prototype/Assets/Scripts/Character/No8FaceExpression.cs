using UnityEngine;

/// <summary>
/// 相手キャラクター(No.8 v005)の表情。Animator の **"Face" レイヤーだけ**を動かす。
///
/// <para>
/// **体の動き(Base Layer)は配布物の No8CombatAnimationPlayer、表情はここ**、と層で担当を分ける。
/// 配布物の README の「別の制御と同時に動かさない」は Base Layer のステートの話なので、別の層ならぶつからない。
/// </para>
/// <para>
/// 体のクリップは顔のシェイプキー 39 本を全部持っている(2026-10-30 に確認)。だから表情は上書きのレイヤーで重ね、
/// 出していないときは**レイヤーの重みを 0** にして体のクリップの顔(待機の顔・ドローの目線)をそのまま見せる。
/// 表情のクリップはシェイプキーだけで、体や頭は動かさない。
/// </para>
/// <para>
/// **瞬きだけは体のクリップに任せる。**体の待機・考えるは 6 秒に 2 回瞬きする(`Blink.L/R` が 5→100)が、
/// 表情のクリップは瞬きを一定値で持つので、そのまま上書きすると表情の間は瞬きが止まる(2026-10-30 に実測)。
/// そこで Face レイヤーには瞬きを抜いた複製(`FaceClips_v001/*_NoBlink.anim`)を置き、
/// 表情が持っていた瞬きの値(02_Focus の 12 など、目を少し細める分)は LateUpdate で
/// 「体の瞬きと、表情の値 × レイヤーの重み」の大きい方として足し戻す。値の表は複製を作るときに一緒に書き込む。
/// </para>
/// <para>
/// どの場面でどの表情を出すかは知らない(呼ぶ側の EnemyCharacter が決める)。ここは「出す / 消す」と、
/// その切り替えをなめらかにするだけ。
/// </para>
/// </summary>
[RequireComponent(typeof(Animator))]
public sealed class No8FaceExpression : MonoBehaviour
{
    private const string LayerName = "Face";

    private const string HeadMeshName = "Mesh_Head";

    [Tooltip("表情を切り替える・出す・消すときの秒数")]
    [SerializeField] private float _fadeSeconds = 0.2f;

    [Header("表情ごとの瞬きの値(複製を作るときに書き込む。手で触らない)")]
    [SerializeField] private string[] _blinkExpressions = new string[0];
    [SerializeField] private float[] _blinkL = new float[0];
    [SerializeField] private float[] _blinkR = new float[0];

    private Animator _animator;
    private int _layer = -1;
    private float _targetWeight;
    private string _lastExpression;   // 消えていく途中も、最後に出していた表情の瞬きを足す
    private SkinnedMeshRenderer _head;
    private int _blinkLIndex = -1, _blinkRIndex = -1;

    /// <summary>いま出している表情(消しているときは null)</summary>
    public string Current { get; private set; }

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _layer = _animator.GetLayerIndex(LayerName);
        if (_layer < 0)
        {
            Debug.LogWarning($"No8FaceExpression: Animator に \"{LayerName}\" レイヤーが無い。表情は出さない。", this);
        }
        foreach (var renderer in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (renderer.name != HeadMeshName || renderer.sharedMesh == null) { continue; }
            _head = renderer;
            _blinkLIndex = renderer.sharedMesh.GetBlendShapeIndex("Blink.L");
            _blinkRIndex = renderer.sharedMesh.GetBlendShapeIndex("Blink.R");
        }
    }

    /// <summary>表情を出す。同じ表情なら何もしない。ステート名は配布物の表情クリップと同じ(例: "02_Focus")</summary>
    public void Show(string expression)
    {
        if (_layer < 0 || string.IsNullOrEmpty(expression)) { return; }
        if (Current == expression && _targetWeight > 0f) { return; }

        int hash = Animator.StringToHash(expression);
        if (!_animator.HasState(_layer, hash))
        {
            Debug.LogWarning($"No8FaceExpression: 表情 {expression} が Face レイヤーに無い。", this);
            return;
        }
        // 消えている途中から出すときは切り替えの補間が要らない(重みのほうで溶かす)
        if (_animator.GetLayerWeight(_layer) <= 0.001f) { _animator.Play(hash, _layer, 0f); }
        else { _animator.CrossFadeInFixedTime(hash, _fadeSeconds, _layer); }
        Current = expression;
        _lastExpression = expression;
        _targetWeight = 1f;
    }

    /// <summary>表情を消して、体のクリップの顔に戻す</summary>
    public void Hide()
    {
        Current = null;
        _targetWeight = 0f;
    }

    private void Update()
    {
        if (_layer < 0) { return; }
        float weight = _animator.GetLayerWeight(_layer);
        if (Mathf.Approximately(weight, _targetWeight)) { return; }
        float step = _fadeSeconds > 0f ? Time.deltaTime / _fadeSeconds : 1f;
        _animator.SetLayerWeight(_layer, Mathf.MoveTowards(weight, _targetWeight, step));
    }

    /// <summary>
    /// Animator が書いた後(体の瞬きが入った値)に、表情の瞬きの値を下限として足し戻す。
    /// 体が瞬きで閉じているときは体の値(大きい方)が勝つので、瞬きは止まらない。
    /// </summary>
    private void LateUpdate()
    {
        if (_layer < 0 || _head == null || _lastExpression == null) { return; }
        float weight = _animator.GetLayerWeight(_layer);
        if (weight <= 0.001f) { return; }

        int i = System.Array.IndexOf(_blinkExpressions, _lastExpression);
        if (i < 0 || i >= _blinkL.Length || i >= _blinkR.Length) { return; }
        Floor(_blinkLIndex, _blinkL[i] * weight);
        Floor(_blinkRIndex, _blinkR[i] * weight);
    }

    private void Floor(int index, float value)
    {
        if (index < 0 || value <= 0f) { return; }
        if (_head.GetBlendShapeWeight(index) < value) { _head.SetBlendShapeWeight(index, value); }
    }
}
