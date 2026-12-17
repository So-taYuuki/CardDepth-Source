using UnityEngine;

/// <summary>
/// 深度1つぶんの見た目の値。DepthEnvironment が深度ごとに1つ持ち、変わるときはこの値の間を補間する。
///
/// <para>
/// **数値だけを持つ。**シーンの物(置物・Volume・初回の演出)はアセットから参照できないので、
/// DepthEnvironment の側に深度ごとの配列で持たせている。
/// </para>
/// <para>
/// 方向(2026-06-09 のノート): 深いほど暗く・赤く・歪む。言葉なしで危険度を伝える。
/// </para>
/// </summary>
[CreateAssetMenu(fileName = "DepthEnvironment_D1", menuName = "CardDepth/Depth Environment Profile")]
public sealed class DepthEnvironmentProfile : ScriptableObject
{
    [Header("フォグ(Lighting の Fog を有効にしておくこと)")]
    [SerializeField] private Color _fogColor = new Color(0.06f, 0.07f, 0.09f);
    [SerializeField] private float _fogDensity = 0.02f;

    [Header("ライト")]
    [SerializeField] private Color _lightColor = new Color(1f, 1f, 1f);
    [SerializeField] private float _lightIntensity = 1f;

    [Header("環境光(グラデーション: 空 / 地平 / 地面)。DepthEnvironment の _driveAmbient がオンのときだけ使う")]
    [SerializeField] private Color _ambientSkyColor = new Color(0.42f, 0.40f, 0.55f);
    [SerializeField] private Color _ambientEquatorColor = new Color(0.30f, 0.28f, 0.38f);
    [SerializeField] private Color _ambientGroundColor = new Color(0.14f, 0.12f, 0.15f);

    [Header("殻(球 / 壁)のマテリアルに渡す値")]
    [Tooltip("殻のシェーダーの色。プロパティ名は DepthEnvironment 側で指定する")]
    [SerializeField] private Color _shellColor = new Color(1f, 1f, 1f);

    [Tooltip("殻のシェーダーの強さ(暗さ・歪みなど)。0〜1 を想定")]
    [Range(0f, 1f)]
    [SerializeField] private float _shellAmount = 0f;

    public Color FogColor => _fogColor;
    public float FogDensity => _fogDensity;
    public Color LightColor => _lightColor;
    public float LightIntensity => _lightIntensity;
    public Color AmbientSkyColor => _ambientSkyColor;
    public Color AmbientEquatorColor => _ambientEquatorColor;
    public Color AmbientGroundColor => _ambientGroundColor;
    public Color ShellColor => _shellColor;
    public float ShellAmount => _shellAmount;
}
