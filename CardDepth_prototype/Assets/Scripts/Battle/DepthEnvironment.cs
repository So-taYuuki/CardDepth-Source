using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;   // Volume(URP のポストプロセス)
using DG.Tweening;

/// <summary>
/// 深度ごとの環境の「役割」。深度が変わったら、周りの見た目を次の深度へ寄せる。
///
/// <para>
/// **殻(球 / 壁のモデル)は子に置く**(決定ノート「シーンは見た目と役割を親子で分ける」)。
/// ここが持つのは「どの値をどの深度にするか」だけで、殻の形は知らない。
/// </para>
/// <para>
/// 毎回の変化は短い補間(_blendSeconds)。**初めて降りた深度だけ** DepthArrivalEffect を先に流し、
/// 終わってから同じ補間で合流する。浮上は補間だけ。カメラは動かさない(2026-10-02 の方針)。
/// </para>
/// <para>
/// 「初めて」は Core の初踏破と同じ判定: 降りたとき(to &gt; from)に、着いた深度をまだ見ていなければ初回。
/// 飛ばした深度は数えない。BattleView.DepthReached は行動後の値なので比べる元に使えず、ここで覚えておく。
/// 記録は1戦ぶん(このコンポーネントが生きている間)。
/// </para>
/// <para>
/// 配列はすべて **[0] = 深度1**。未設定の要素は飛ばす(値の補間だけ、置物だけ、のように部分的に使える)。
/// </para>
/// </summary>
public sealed class DepthEnvironment : MonoBehaviour
{
    [Header("深度ごとの値([0] = 深度1)")]
    [SerializeField] private DepthEnvironmentProfile[] _profiles = new DepthEnvironmentProfile[4];

    [Header("深度ごとのシーンの物([0] = 深度1。空でよい)")]
    [Tooltip("その深度のときだけ出す置物。補間の中ほどで切り替わる")]
    [SerializeField] private GameObject[] _dressings = new GameObject[4];

    [Tooltip("その深度のポストプロセス。今の深度の Volume の重みが 1、他は 0 になるよう混ぜる")]
    [SerializeField] private Volume[] _volumes = new Volume[4];

    [Tooltip("その深度に初めて降りたときの演出")]
    [SerializeField] private DepthArrivalEffect[] _arrivalEffects = new DepthArrivalEffect[4];

    [Header("値を渡す先(空なら触らない)")]
    [SerializeField] private bool _driveFog = true;
    [Tooltip("環境光をグラデーション(空 / 地平 / 地面)にして、深度ごとの値を渡す。オフなら Lighting の設定のまま")]
    [SerializeField] private bool _driveAmbient = false;
    [SerializeField] private Light _light;
    [SerializeField] private Renderer _shell;
    [SerializeField] private string _shellColorProperty = "_Tint";
    [SerializeField] private string _shellAmountProperty = "_Depth";

    [Header("手触り")]
    [Tooltip("深度が変わるときの補間の長さ(毎回)")]
    [SerializeField] private float _blendSeconds = 0.8f;

    /// <summary>補間で動かす値。Volume の重みは数が可変なので別に持つ</summary>
    private struct Look
    {
        public Color Fog; public float FogDensity;
        public Color Light; public float LightIntensity;
        public Color AmbientSky, AmbientEquator, AmbientGround;
        public Color Shell; public float ShellAmount;

        public static Look Lerp(Look a, Look b, float t) => new Look
        {
            Fog = Color.Lerp(a.Fog, b.Fog, t),
            FogDensity = Mathf.Lerp(a.FogDensity, b.FogDensity, t),
            Light = Color.Lerp(a.Light, b.Light, t),
            LightIntensity = Mathf.Lerp(a.LightIntensity, b.LightIntensity, t),
            AmbientSky = Color.Lerp(a.AmbientSky, b.AmbientSky, t),
            AmbientEquator = Color.Lerp(a.AmbientEquator, b.AmbientEquator, t),
            AmbientGround = Color.Lerp(a.AmbientGround, b.AmbientGround, t),
            Shell = Color.Lerp(a.Shell, b.Shell, t),
            ShellAmount = Mathf.Lerp(a.ShellAmount, b.ShellAmount, t),
        };
    }

    private int _depth;                       // 0 = まだ並べていない
    private Look _shellLook;                  // 殻の値は読み戻せないので覚えておく
    private readonly HashSet<int> _seen = new HashSet<int>();
    private MaterialPropertyBlock _block;
    private Tween _tween;

    /// <summary>
    /// 演出なしで、その深度の見た目にする。BattleDriver が開始時と Present の最後に呼ぶ
    /// (HandView.Render などと同じ「最後に正しい値へ揃える」役)。同じ深度なら何もしない。
    /// </summary>
    public void Render(int depth)
    {
        if (depth == _depth) { return; }

        _tween?.Kill();
        _seen.Add(depth);   // 開始時の深度と、イベントを経ずに変わった深度は「見た」扱い
        _depth = depth;

        if (TryProfile(depth, out var profile)) { Apply(ToLook(profile)); }
        SetVolumes(depth, 1f, CaptureWeights());
        SetDressing(depth);
    }

    /// <summary>
    /// 深度が変わった。監督(BattleEventPlayer)が DepthChangedEvent ごとに呼び、終わるまで待つ。
    /// </summary>
    public IEnumerator Change(int from, int to)
    {
        if (from == to) { yield break; }
        if (_depth == 0) { Render(from); }   // 開始時に並べ損ねていても、変わる前の深度から始める

        bool first = to > from && _seen.Add(to);
        _depth = to;   // 先に進めておく(Present の最後の Render で二重に動かさない)

        var effect = At(_arrivalEffects, to);
        if (first && effect != null)
        {
            _tween?.Kill();
            yield return effect.Play(from, to);
        }

        yield return Blend(to);
    }

    private IEnumerator Blend(int to)
    {
        _tween?.Kill();

        var start = Capture();
        var target = TryProfile(to, out var profile) ? ToLook(profile) : start;
        var startWeights = CaptureWeights();
        bool dressed = false;

        _tween = DOVirtual.Float(0f, 1f, _blendSeconds, t =>
            {
                Apply(Look.Lerp(start, target, t));
                SetVolumes(to, t, startWeights);
                if (!dressed && t >= 0.5f) { SetDressing(to); dressed = true; }
            })
            .SetEase(Ease.InOutQuad)
            .SetLink(gameObject);

        yield return _tween.WaitForCompletion();
        if (!dressed) { SetDressing(to); }
    }

    // ───── 値の出し入れ ─────

    private static Look ToLook(DepthEnvironmentProfile p) => new Look
    {
        Fog = p.FogColor, FogDensity = p.FogDensity,
        Light = p.LightColor, LightIntensity = p.LightIntensity,
        AmbientSky = p.AmbientSkyColor, AmbientEquator = p.AmbientEquatorColor, AmbientGround = p.AmbientGroundColor,
        Shell = p.ShellColor, ShellAmount = p.ShellAmount,
    };

    /// <summary>
    /// いまシーンにある値を読む。初回の演出がフォグやライトを動かしていても、そこから合流できるように。
    /// 殻はマテリアルから読み戻せないので、最後に渡した値を使う。
    /// </summary>
    private Look Capture() => new Look
    {
        Fog = RenderSettings.fogColor, FogDensity = RenderSettings.fogDensity,
        Light = _light != null ? _light.color : Color.white,
        LightIntensity = _light != null ? _light.intensity : 1f,
        AmbientSky = RenderSettings.ambientSkyColor,
        AmbientEquator = RenderSettings.ambientEquatorColor,
        AmbientGround = RenderSettings.ambientGroundColor,
        Shell = _shellLook.Shell, ShellAmount = _shellLook.ShellAmount,
    };

    private void Apply(Look look)
    {
        if (_driveFog)
        {
            RenderSettings.fogColor = look.Fog;
            RenderSettings.fogDensity = look.FogDensity;
        }
        if (_light != null)
        {
            _light.color = look.Light;
            _light.intensity = look.LightIntensity;
        }
        if (_driveAmbient)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = look.AmbientSky;
            RenderSettings.ambientEquatorColor = look.AmbientEquator;
            RenderSettings.ambientGroundColor = look.AmbientGround;
        }
        if (_shell != null)
        {
            _block ??= new MaterialPropertyBlock();
            _shell.GetPropertyBlock(_block);
            if (!string.IsNullOrEmpty(_shellColorProperty)) { _block.SetColor(Shader.PropertyToID(_shellColorProperty), look.Shell); }
            if (!string.IsNullOrEmpty(_shellAmountProperty)) { _block.SetFloat(Shader.PropertyToID(_shellAmountProperty), look.ShellAmount); }
            _shell.SetPropertyBlock(_block);
        }
        _shellLook = look;
    }

    private float[] CaptureWeights()
    {
        var weights = new float[_volumes.Length];
        for (int i = 0; i < _volumes.Length; i++) { weights[i] = _volumes[i] != null ? _volumes[i].weight : 0f; }
        return weights;
    }

    /// <summary>今の深度の Volume を 1 へ、他を 0 へ、t の割合だけ寄せる</summary>
    private void SetVolumes(int depth, float t, float[] start)
    {
        for (int i = 0; i < _volumes.Length; i++)
        {
            if (_volumes[i] == null) { continue; }
            float goal = i == depth - 1 ? 1f : 0f;
            _volumes[i].weight = Mathf.Lerp(start[i], goal, t);
        }
    }

    private void SetDressing(int depth)
    {
        for (int i = 0; i < _dressings.Length; i++)
        {
            if (_dressings[i] != null) { _dressings[i].SetActive(i == depth - 1); }
        }
    }

    private bool TryProfile(int depth, out DepthEnvironmentProfile profile)
    {
        profile = At(_profiles, depth);
        if (profile == null) { Debug.LogWarning($"DepthEnvironment: 深度 {depth} のプロファイルが無い。値は動かさない。", this); }
        return profile != null;
    }

    private static T At<T>(T[] array, int depth) where T : class
        => array != null && depth >= 1 && depth <= array.Length ? array[depth - 1] : null;

    // ───── 仮再生(見た目の調整用) ─────
    // 1戦の記録とは関係なく流す。初回の演出を見直すときは「初回の記録を消す」を先に。

    [ContextMenu("仮再生/深度 1 → 2")] private void Preview12() => Preview(1, 2);
    [ContextMenu("仮再生/深度 2 → 3")] private void Preview23() => Preview(2, 3);
    [ContextMenu("仮再生/深度 3 → 4")] private void Preview34() => Preview(3, 4);
    [ContextMenu("仮再生/深度 4 → 1(浮上)")] private void Preview41() => Preview(4, 1);

    [ContextMenu("仮再生/初回の記録を消す")]
    private void ForgetSeen() { _seen.Clear(); _seen.Add(_depth); }

    private void Preview(int from, int to)
    {
        if (!Application.isPlaying) { Debug.LogWarning("Play 中に使うこと", this); return; }
        Render(from);
        StartCoroutine(Change(from, to));
    }
}
