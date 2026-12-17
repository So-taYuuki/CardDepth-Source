using UnityEngine;

/// <summary>
/// このコンポーネントが有効な間だけ、テクスチャを全体で何段か粗くする(E2 の見た目・2026-10-29)。
///
/// <para>
/// **QualitySettings はプロジェクト全体の値。**だから有効になったときの値を覚え、外れたら必ず戻す。
/// エディタで戻し忘れると、別のシーンも粗いままになる。
/// </para>
/// </summary>
public sealed class TextureMipLimit : MonoBehaviour
{
    [Tooltip("落とす段の数。1 = 縦横 1/2、2 = 1/4")]
    [SerializeField, Range(0, 3)] private int _limit = 1;

    private int _previous;

    private void OnEnable()
    {
        _previous = QualitySettings.globalTextureMipmapLimit;
        QualitySettings.globalTextureMipmapLimit = _limit;
    }

    private void OnDisable()
    {
        QualitySettings.globalTextureMipmapLimit = _previous;
    }
}
