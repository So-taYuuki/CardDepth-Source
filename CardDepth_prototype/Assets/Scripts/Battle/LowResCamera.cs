using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using UnityEngine.Experimental.Rendering;

/// <summary>
/// 3D を画面より低い解像度で描き、補間せずに拡大して UI の下に敷く(E2 の見た目・2026-10-29)。
///
/// <para>
/// **元のカメラは動かさない。**子に描く用のカメラを足し、元のカメラは何も描かない(カリング 0・黒で塗る)。
/// 位置・画角は元のまま残るので、画面座標を使う処理(カードを選ぶレイなど)はそのまま効く。
/// </para>
/// <para>
/// 描いた画は UI Toolkit の新しいパネルの背景に全画面で出す。並び順は HUD より下なので、HUD は元の解像度で重なる。
/// URP の Render Scale では Game ビューの撮影に低解像度が写らなかった(原因は未確認)ので、この形にした。
/// </para>
/// <para>
/// 外したら(OnDisable)元のカメラの設定を戻し、足した物を全部消す。
/// </para>
/// </summary>
public sealed class LowResCamera : MonoBehaviour
{
    [Tooltip("元のカメラ。位置と画角はここから写す。空なら Camera.main")]
    [SerializeField] private Camera _source;

    [Tooltip("下に敷く順を決める HUD。テーマもここから借りる")]
    [SerializeField] private UIDocument _hud;

    [Header("描く解像度")]
    [SerializeField] private int _width = 960;
    [SerializeField] private int _height = 540;

    [Tooltip("描く用のカメラでポストプロセスを掛ける(粒子・周辺減光などの Volume)")]
    [SerializeField] private bool _postProcessing = true;

    private Camera _low;
    private RenderTexture _target;
    private GameObject _panelObject;
    private PanelSettings _panelSettings;

    // 戻すために覚えておく元のカメラの設定
    private int _sourceCullingMask;
    private CameraClearFlags _sourceClearFlags;
    private Color _sourceBackground;
    private bool _sourcePostProcessing;

    private void OnEnable()
    {
        if (_source == null) { _source = Camera.main; }
        if (_source == null) { Debug.LogError("LowResCamera: 元のカメラが無い", this); enabled = false; return; }
        if (_hud == null) { Debug.LogError("LowResCamera: _hud が未設定。下に敷く順を決められない", this); enabled = false; return; }

        var desc = new RenderTextureDescriptor(_width, _height, GraphicsFormat.R8G8B8A8_SRGB, 24) { msaaSamples = 1 };
        _target = new RenderTexture(desc) { filterMode = FilterMode.Point, name = "LowResCamera_Target" };
        _target.Create();

        // 元のカメラと同じ写り方の子を作り、そちらにだけ描かせる
        var lowObject = new GameObject("LowResCamera_View");
        lowObject.transform.SetParent(_source.transform, false);
        _low = lowObject.AddComponent<Camera>();
        _low.CopyFrom(_source);
        _low.transform.localPosition = Vector3.zero;
        _low.transform.localRotation = Quaternion.identity;
        _low.targetTexture = _target;
        _low.depth = _source.depth - 1;
        lowObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = _postProcessing;

        var sourceData = _source.GetComponent<UniversalAdditionalCameraData>();
        _sourceCullingMask = _source.cullingMask;
        _sourceClearFlags = _source.clearFlags;
        _sourceBackground = _source.backgroundColor;
        _sourcePostProcessing = sourceData != null && sourceData.renderPostProcessing;
        _source.cullingMask = 0;
        _source.clearFlags = CameraClearFlags.SolidColor;
        _source.backgroundColor = Color.black;
        if (sourceData != null) { sourceData.renderPostProcessing = false; }

        ShowUnderHud();
    }

    /// <summary>描いた画を HUD の下のパネルに全画面で出す</summary>
    private void ShowUnderHud()
    {
        _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
        _panelSettings.themeStyleSheet = _hud.panelSettings.themeStyleSheet;
        _panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
        _panelSettings.scale = 1f;
        _panelSettings.sortingOrder = _hud.panelSettings.sortingOrder - 10;

        // UIDocument は有効になった時点の panelSettings でパネルに載るので、止めたまま付けてから起こす
        _panelObject = new GameObject("LowResCamera_Panel");
        _panelObject.transform.SetParent(transform, false);
        _panelObject.SetActive(false);
        var document = _panelObject.AddComponent<UIDocument>();
        document.panelSettings = _panelSettings;
        _panelObject.SetActive(true);

        var image = new VisualElement { pickingMode = PickingMode.Ignore };
        var zero = new StyleLength(0f);
        image.style.position = Position.Absolute;
        image.style.left = zero; image.style.top = zero; image.style.right = zero; image.style.bottom = zero;
        image.style.backgroundImage = Background.FromRenderTexture(_target);
        document.rootVisualElement.pickingMode = PickingMode.Ignore;
        document.rootVisualElement.Add(image);
    }

    private void LateUpdate()
    {
        // 画角は演出で変わることがあるので毎フレーム写す(位置・向きは子なので付いてくる)
        if (_low != null && _source != null) { _low.fieldOfView = _source.fieldOfView; }
    }

    private void OnDisable()
    {
        if (_source != null && _low != null)
        {
            _source.cullingMask = _sourceCullingMask;
            _source.clearFlags = _sourceClearFlags;
            _source.backgroundColor = _sourceBackground;
            var sourceData = _source.GetComponent<UniversalAdditionalCameraData>();
            if (sourceData != null) { sourceData.renderPostProcessing = _sourcePostProcessing; }
        }

        if (_low != null) { Destroy(_low.gameObject); _low = null; }
        if (_panelObject != null) { Destroy(_panelObject); _panelObject = null; }
        if (_panelSettings != null) { Destroy(_panelSettings); _panelSettings = null; }
        if (_target != null) { _target.Release(); Destroy(_target); _target = null; }
    }
}
