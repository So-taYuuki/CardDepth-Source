using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 本人のダイヤル(DialAsset_v001 の 8 角柱)の面に Target の数字を載せて転がす。
///
/// 面は 8 つ、値は 0〜4(法5)なので面と数字を固定で対応させない。
/// 転がした「段数」P を持ち、面 i には「P に一番近い、i と 8 で合同な段 q」の数字(q mod 5)を書く。
/// 上に見えている面の前後は必ず続きの数字になり、食い違いは棚の下(見えない側)で起きる。
/// 値が変わると、P を前へ進めて(数字が増える向きにだけ転がる)次の値の段に合わせる。
/// <para>
/// **値は <see cref="Show"/> で受け取る**(<see cref="TableObjects.Render"/> が呼ぶ)。
/// 試作(2026-10-12)は卓の Target の数字(TextMeshPro)の文字を読んでいたが、
/// 表示の文字を値の出どころにしないよう、2026-10-13 に本番へ移すときに直した。
/// </para>
/// <para>
/// <c>_source</c> は「止まったら正面の数字を抜き出して大きく見せる」先として使う(値は読まない)。
/// Edit Mode では <c>_previewValue</c> を出す。
/// </para>
/// </summary>
[ExecuteAlways]
public sealed class TargetDialFaces : MonoBehaviour
{
    [SerializeField] private Transform _dial;           // 回す本体(ローカル Z が回転軸)
    [Tooltip("止まったら大きく見せる数字(卓の Target の TextMeshPro)。値はここから読まない")]
    [SerializeField] private TextMeshPro _source;
    [SerializeField] private bool _hideSource = true;
    [SerializeField] private TMP_FontAsset _font;
    [SerializeField] private int _faces = 8;
    [SerializeField] private int _modulo = 5;
    [Tooltip("ダイヤルの中心から面までの距離(ダイヤルのローカル単位)")]
    [SerializeField] private float _apothem = 2.94f;
    [Tooltip("数字の大きさ。面(幅 2.44 × 奥行き 1.97)からはみ出してよい")]
    [SerializeField] private float _fontSize = 22f;
    [SerializeField] private Color _color = new Color(0.96f, 0.90f, 0.74f, 1f);
    [Tooltip("回る向き。1 か -1")]
    [SerializeField] private int _direction = 1;
    [SerializeField] private float _stepSeconds = 0.18f;
    [SerializeField] private int _previewValue = 1;
    [Tooltip("段 0 で見る人の方を向いている面。今の値はこの位置の面に出る")]
    [SerializeField] private int _frontFace = 1;
    [Tooltip("オンで文字の上を面の回る向き(接線)に、オフで回転軸の向きにする")]
    [SerializeField] private bool _textUpTangent = true;
    [Tooltip("正面から外れた面の数字の薄さ。数字を面より大きくしたとき、隣の数字との重なりを消す(1 で薄くしない)")]
    [SerializeField, Range(0, 1)] private float _sideAlpha = 0f;
    [Tooltip("正面から何度ずれたら消えきるか")]
    [SerializeField, Range(10, 90)] private float _fadeAngle = 40f;
    [Header("止まったら正面の数字を抜き出して大きく見せる")]
    [Tooltip("オンで、ダイヤルが止まると正面の面の数字が消え、元の数字(_source)が大きく出る。回っている間は大きい数字を隠す")]
    [SerializeField] private bool _popOut = true;
    [SerializeField] private float _popSeconds = 0.18f;
    [Tooltip("大きい数字が出始めるときの大きさ(元の大きさに対する比)")]
    [SerializeField, Range(0.1f, 1f)] private float _popFrom = 0.35f;

    private readonly List<TextMeshPro> _labels = new List<TextMeshPro>();
    private int _value = -1;
    private int _shown = -1;      // Show で受け取った値。まだ受け取っていなければ -1
    private int _step;            // 目標の段数 P
    private float _shownStep;     // 表示中の段数(連続)
    private float _pop = 1f;      // 0 = ダイヤルの数字 / 1 = 抜き出した大きい数字
    private Vector3 _sourceScale = Vector3.zero;

    private float StepAngle => 360f / _faces;

    [ContextMenu("Generate")]
    public void Generate()
    {
        if (_dial == null) { return; }
        for (int i = _dial.childCount - 1; i >= 0; i--)
        {
            var c = _dial.GetChild(i).gameObject;
            if (!c.name.StartsWith("Digit_")) { continue; }
            if (Application.isPlaying) { Destroy(c); } else { DestroyImmediate(c); }
        }
        _labels.Clear();

        for (int i = 0; i < _faces; i++)
        {
            // 面 i の外向き(段 0 で面 0 が真上)。回る向きに合わせて面の並びを決める
            float a = (90f - _direction * StepAngle * i) * Mathf.Deg2Rad;
            var outward = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
            var go = new GameObject("Digit_" + i);
            go.transform.SetParent(_dial, false);
            go.transform.localPosition = outward * (_apothem + 0.03f);
            // 面の外から読める向き。文字の上は回転軸の向き(+Z = カメラから見て奥)
            var tangent = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0);
            go.transform.localRotation = Quaternion.LookRotation(-outward, _textUpTangent ? tangent : Vector3.forward);
            var t = go.AddComponent<TextMeshPro>();
            if (_font != null) { t.font = _font; }
            t.fontSize = _fontSize;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.color = _color;
            t.enableWordWrapping = false;
            t.rectTransform.sizeDelta = new Vector2(3f, 3f);
            _labels.Add(t);
        }
        SetSourceVisible(!_hideSource || !isActiveAndEnabled);
        _value = -1;
        Refresh(true);
    }

    private void Start() { if (Application.isPlaying) { Generate(); } }

    /// <summary>
    /// Target の値を受け取る。変わっていれば次のフレームから転がす(同じ値なら何もしない)。
    /// 受け取ったその場で一度更新して、抜き出した大きい数字(_source)を隠す。
    /// 呼ぶ側が先に _source の文字を書き換えるので、隠さないと新しい数字が1フレームだけ見える。
    /// </summary>
    public void Show(int value)
    {
        _shown = Mod(value);
        if (_labels.Count > 0) { Refresh(false); }
    }
    private void OnEnable() { SetSourceVisible(!_hideSource); }
    private void OnDisable() { SetSourceVisible(true); }

    private void SetSourceVisible(bool visible)
    {
        if (_source != null && _source.TryGetComponent<Renderer>(out var r)) { r.enabled = visible; }
    }

    private void Update()
    {
        if (_labels.Count == 0) { return; }
        Refresh(false);
    }

    private void Refresh(bool snap)
    {
        int value = ReadValue();
        if (value != _value)
        {
            if (_value < 0) { _step = NearestCongruent(_step, value, _modulo); }
            else
            {
                // 数字が増える向きにだけ進める(4 → 0 も 1 段で回って戻る)
                int forward = ((value - _value) % _modulo + _modulo) % _modulo;
                _step += forward == 0 ? _modulo : forward;
            }
            _value = value;
            if (snap || !Application.isPlaying) { _shownStep = _step; }
        }

        if (Application.isPlaying && !Mathf.Approximately(_shownStep, _step))
        {
            _shownStep = Mathf.MoveTowards(_shownStep, _step, Time.deltaTime / Mathf.Max(0.02f, _stepSeconds));
        }

        _dial.localRotation = Quaternion.Euler(0, 0, _direction * StepAngle * _shownStep);

        if (_popOut)
        {
            bool settled = Mathf.Approximately(_shownStep, _step);
            if (!Application.isPlaying) { _pop = 1f; }
            else if (!settled) { _pop = 0f; }
            else { _pop = Mathf.MoveTowards(_pop, 1f, Time.deltaTime / Mathf.Max(0.01f, _popSeconds)); }
            UpdateSource();
        }

        // 面 i に、今の段に一番近い「i と合同な段 q」の数字を書く
        for (int i = 0; i < _labels.Count; i++)
        {
            int q = NearestCongruent(_shownStep, ((i - _frontFace) % _faces + _faces) % _faces, _faces);
            string text = (((q % _modulo) + _modulo) % _modulo).ToString();
            if (_labels[i].text != text) { _labels[i].text = text; }
            // 正面からのずれ(度)。正面の面は段 0 で _frontFace の位置
            float off = Mathf.Abs(Mathf.DeltaAngle(0, (i - _frontFace - _shownStep) * StepAngle));
            var c = _color;
            c.a = Mathf.Lerp(1f, _sideAlpha, Mathf.Clamp01(off / _fadeAngle));
            if (_popOut && off < StepAngle * 0.5f) { c.a *= 1f - _pop; }   // 正面の数字は抜き出した分だけ消える
            _labels[i].color = c;
        }
    }

    /// <summary>抜き出した大きい数字(_source)の表示と大きさ。回っている間は隠し、止まったら小さく出て元の大きさへ。</summary>
    private void UpdateSource()
    {
        if (_source == null) { return; }
        if (_sourceScale == Vector3.zero) { _sourceScale = _source.transform.localScale; }
        // 大きい数字と、その子(下地など)をまとめて出し入れする
        foreach (var r in _source.GetComponentsInChildren<Renderer>(true)) { r.enabled = _pop > 0f; }
        float e = 1f - (1f - _pop) * (1f - _pop);   // ease-out
        _source.transform.localScale = _sourceScale * Mathf.Lerp(_popFrom, 1f, e);
        var c = _source.color; c.a = Mathf.Clamp01(_pop * 1.5f); _source.color = c;
    }

    private static int NearestCongruent(float around, int residue, int modulus)
    {
        int baseStep = Mathf.FloorToInt(around) - Mathf.FloorToInt(around) % modulus;
        int best = 0; float bestDist = float.MaxValue;
        for (int k = -2; k <= 2; k++)
        {
            int q = baseStep + residue + k * modulus;
            float d = Mathf.Abs(q - around);
            if (d < bestDist) { bestDist = d; best = q; }
        }
        return best;
    }

    private int ReadValue()
    {
        if (Application.isPlaying && _shown >= 0) { return _shown; }
        return Mod(_previewValue);
    }

    private int Mod(int v) => ((v % _modulo) + _modulo) % _modulo;
}
