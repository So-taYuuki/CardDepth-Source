// Unity を開かずに Assets/ のスクリプトを型チェックするための最小スタブ。
//
// **意図的に最小にしてある。** ここに無い型を使うとビルドが落ちるが、
// それは失敗ではなく「スタブに足す合図」。中身は空でよく、
// 必要なのはシグネチャだけ(型チェックしかしていないので)。
namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; }
        public HideFlags hideFlags { get; set; }   // WebToonFallback の複製の材質(2026-11-10)。実機も Object のプロパティ
        public static T Instantiate<T>(T original) where T : Object => default;
        public static T Instantiate<T>(T original, Transform parent) where T : Object => default;
        public static void Destroy(Object obj) { }
        public static void DestroyImmediate(Object obj) { }
        // 実機は破棄済みも false になる。`if (!animator)` の形で配布物が使う(2026-10-02 に追加)
        public static implicit operator bool(Object exists) => false;
    }
    public class Component : Object
    {
        public Transform transform => default;
        public GameObject gameObject => default;
        public T GetComponent<T>() => default;
        public T GetComponentInChildren<T>() => default;
        public T GetComponentInChildren<T>(bool includeInactive) => default;
        public T GetComponentInParent<T>() => default;
        public T[] GetComponentsInChildren<T>(bool includeInactive) => default;
        public T[] GetComponentsInChildren<T>() => default;
        public bool TryGetComponent<T>(out T component) { component = default; return false; }
    }
    public class Behaviour : Component
    {
        public bool enabled { get; set; }
        public bool isActiveAndEnabled => false;   // 実機も Behaviour のプロパティ(get のみ)
    }
    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(System.Collections.IEnumerator routine) => default;
    }
    public class ScriptableObject : Object
    {
        // LowResCamera(2026-10-29)が PanelSettings をその場で作る
        public static T CreateInstance<T>() where T : ScriptableObject => default;
    }

    public sealed class SerializeFieldAttribute : System.Attribute { }
    public sealed class HeaderAttribute : System.Attribute
    { public HeaderAttribute(string header) { } }
    public sealed class RangeAttribute : System.Attribute
    { public RangeAttribute(float min, float max) { } }
    public sealed class TooltipAttribute : System.Attribute
    { public TooltipAttribute(string tooltip) { } }
    // StageCatalog の説明欄(2026-11-03 に追加)。実機も引数なしと (minLines, maxLines) の2つ
    public sealed class TextAreaAttribute : System.Attribute
    { public TextAreaAttribute() { } public TextAreaAttribute(int minLines, int maxLines) { } }

    // --- キャラクターのアニメーション。No8AnimationPlayer(配布物)と EnemyCharacter に使う(2026-10-02 に追加) ---
    // 実機のシグネチャに揃えてある(既定引数も含む)。
    public sealed class DisallowMultipleComponent : System.Attribute { }
    public sealed class RequireComponent : System.Attribute
    { public RequireComponent(System.Type requiredComponent) { } }

    public class RuntimeAnimatorController : Object { }
    public struct AnimatorStateInfo
    {
        public int fullPathHash => 0;
        public float normalizedTime => 0f;          // 整数部はループ回数(実機)
        public bool IsTag(string tag) => false;
        public bool IsName(string name) => false;   // "Base Layer.名前" でも "名前" だけでも照合する(実機)
    }
    public class Animator : Behaviour
    {
        public RuntimeAnimatorController runtimeAnimatorController { get; set; }
        public float speed { get; set; }   // 再生倍率。EnemyCharacter が動作の間だけ上げる(2026-10-06)
        public static int StringToHash(string name) => 0;
        public bool HasState(int layerIndex, int stateID) => false;
        public void Play(int stateNameHash, int layer = -1, float normalizedTime = float.NegativeInfinity) { }
        public void CrossFadeInFixedTime(int stateHashName, float fixedTransitionDuration, int layer = -1, float fixedTimeOffset = 0f, float normalizedTransitionTime = 0f) { }
        // 表情のレイヤー(No8FaceExpression・2026-10-30)
        public int GetLayerIndex(string layerName) => -1;
        public float GetLayerWeight(int layerIndex) => 0f;
        public void SetLayerWeight(int layerIndex, float weight) { }
        public AnimatorStateInfo GetCurrentAnimatorStateInfo(int layerIndex) => default;
        public bool IsInTransition(int layerIndex) => false;
        public void SetInteger(int id, int value) { }        // v005 の HpBand(2026-10-05 に追加)
        public void SetInteger(string name, int value) { }
    }

    public static class Time { public static float deltaTime => 0f; public static float unscaledDeltaTime => 0f; public static float time => 0f; public static float timeScale { get; set; } = 1f; }   // timeScale は実機も読み書きできる static プロパティ(11-10・PresentationFastForward)

    // --- 深度ごとの環境。DepthEnvironment / DepthEnvironmentProfile に使う(2026-10-02 に追加) ---
    // CreateAssetMenu の引数は実機も名前付きプロパティ(コンストラクタ引数ではない)
    public sealed class CreateAssetMenuAttribute : System.Attribute
    {
        public string fileName { get; set; }
        public string menuName { get; set; }
        public int order { get; set; }
    }
    public sealed class Light : Behaviour
    {
        public Color color { get; set; }
        public float intensity { get; set; }
    }
    public static class RenderSettings
    {
        public static bool fog { get; set; }
        public static Color fogColor { get; set; }
        public static float fogDensity { get; set; }
        public static UnityEngine.Rendering.AmbientMode ambientMode { get; set; }   // 2026-10-21 B5 の環境光
        public static Color ambientSkyColor { get; set; }
        public static Color ambientEquatorColor { get; set; }
        public static Color ambientGroundColor { get; set; }
    }
    public static class Random
    {
        public static float Range(float minInclusive, float maxInclusive) => 0f;
        public static int Range(int minInclusive, int maxExclusive) => 0;   // int 版は上限を含まない
    }

    public sealed class WaitForSeconds { public WaitForSeconds(float s) { } }
    public sealed class WaitUntil { public WaitUntil(System.Func<bool> predicate) { } }

    // --- 演出(CardPlayPresenter)で使う分(2026-09-27 に追加) ---
    // 実機の DOTween の WaitForCompletion は YieldInstruction を返す。Coroutine もその派生
    public class YieldInstruction { }
    public sealed class Coroutine : YieldInstruction { }

    // インスペクタの「⋮」メニューに出す。工程1・2の仮再生用
    public sealed class ContextMenuAttribute : System.Attribute
    { public ContextMenuAttribute(string itemName) { } }
    // TempleDepthVisuals(2026-10-13 に Scripts/Battle/ へ移った)が使う
    public sealed class ExecuteAlways : System.Attribute { }
    // FieldPileScatter(2026-10-13 に Scripts/Battle/ へ移った)が使う
    public sealed class MinAttribute : System.Attribute { public MinAttribute(float min) { } }
    public class RectTransform : Transform
    {
        public Vector2 sizeDelta { get; set; }
        public Vector2 pivot { get; set; }   // 深度の石の数字を左寄せにする(DepthStones・2026-11-01)
    }

    public static class Application
    {
        public static bool isPlaying => false;
        public static void Quit() { }   // タイトルの「おわる」(2026-11-03 に追加)
        // WebGL のトゥーンの付け替えを終わるときに戻す(WebToonFallback・2026-11-10 にスタブへ追加)。実機は event Action
        public static event System.Action quitting { add { } remove { } }
    }

    // ステージのクリアと遊び方を見たかを覚える(StageProgress・2026-12-01 にスタブへ追加)。実機と同じ static の形
    public static class PlayerPrefs
    {
        public static int GetInt(string key, int defaultValue) => defaultValue;
        public static int GetInt(string key) => 0;
        public static void SetInt(string key, int value) { }
        public static bool HasKey(string key) => false;
        public static void DeleteKey(string key) { }
        public static void Save() { }
    }

    // シーンを読んだ後に1回呼ぶ印(WebToonFallback・2026-11-10)。実機の引数は RuntimeInitializeLoadType 1つ
    [System.AttributeUsage(System.AttributeTargets.Method, AllowMultiple = false)]
    public class RuntimeInitializeOnLoadMethodAttribute : System.Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute() { }
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType) { }
    }
    public enum RuntimeInitializeLoadType { AfterSceneLoad = 0, BeforeSceneLoad = 1, AfterAssembliesLoaded = 2, BeforeSplashScreen = 3, SubsystemRegistration = 4 }

    // 以下も WebToonFallback(2026-11-10)。値は実機と同じ
    [System.Flags]
    public enum HideFlags { None = 0, HideInHierarchy = 1, HideInInspector = 2, DontSaveInEditor = 4, NotEditable = 8, DontSaveInBuild = 16, DontUnloadUnusedAsset = 32, DontSave = 52, HideAndDontSave = 61 }
    public static class Resources
    {
        public static T Load<T>(string path) where T : Object => null;
    }

    // Scene ビューの目印。**OnDrawGizmos の中でしか効かない**のは実機と同じ(型チェックでは見えない)
    public static class Gizmos
    {
        public static Color color { get; set; }
        public static void DrawWireSphere(Vector3 center, float radius) { }
        public static void DrawLine(Vector3 from, Vector3 to) { }
    }

    public static class Debug
    {
        public static void Log(object message) { }
        public static void Log(object message, Object context) { }
        public static void LogError(object message) { }
        public static void LogError(object message, Object context) { }
        public static void LogWarning(object message) { }
        public static void LogWarning(object message, Object context) { }
        public static void LogException(System.Exception exception) { }                 // CPU の別スレッド計算の失敗(2026-10-06)
        public static void LogException(System.Exception exception, Object context) { }
    }

    /// <summary>
    /// 旧 Input。**このプロジェクトは `activeInputHandler: 0`(Input Manager / Old)** で、
    /// Input System パッケージは manifest に入っていない。**実機でもこちらを使う。**
    /// (2026-08-26 に Active Input Handling を Old へ戻した経緯 → Unity接続メモ §4-3)
    /// </summary>
    public static class Input
    {
        public static bool GetKey(string name) => false;
        public static bool GetKeyDown(string name) => false;
        public static bool GetMouseButtonDown(int button) => false;
        public static Vector3 mousePosition => default;
    }

    public static class Screen
    {
        public static int width => 0;
        public static int height => 0;
    }

    // --- 数学・シーン。3D の手札(HandView / CardObject)を検証するために追加(2026-08-31) ---

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
    }

    // UI Toolkit の worldBound が返す矩形。**パネル座標**であって画面座標ではない。
    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height)
        { this.x = x; this.y = y; this.width = width; this.height = height; }
        public bool Contains(Vector2 point) => false;
        // 端の座標(FloatingCaption の重なり判定・2026-11-10)。実機は get / set のプロパティ。ここでは get だけ
        public float xMin => x;
        public float yMin => y;
        public float xMax => x + width;
        public float yMax => y + height;
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => default;
        public static Vector3 one => default;
        public static Vector3 up => default;
        public static Vector3 down => default;
        public static Vector3 left => default;
        public static Vector3 right => default;
        public static Vector3 forward => default;
        public static Vector3 back => default;
        public static Vector3 Scale(Vector3 a, Vector3 b) => default;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => default;
        public static Vector3 operator +(Vector3 a, Vector3 b) => default;
        public static Vector3 operator -(Vector3 a, Vector3 b) => default;
        public static Vector3 operator -(Vector3 a) => default;
        public static bool operator ==(Vector3 a, Vector3 b) => false;
        public static bool operator !=(Vector3 a, Vector3 b) => true;
        public override bool Equals(object o) => false;
        public override int GetHashCode() => 0;
        public static Vector3 operator *(Vector3 a, float d) => default;
        public static Vector3 operator *(float d, Vector3 a) => default;
    }

    public struct Quaternion
    {
        public static Quaternion identity => default;
        public static Quaternion Euler(float x, float y, float z) => default;
        public static Quaternion Euler(Vector3 euler) => default;
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) => default;
        public static Quaternion LookRotation(Vector3 forward, Vector3 upwards) => default;
        public static Quaternion AngleAxis(float angle, Vector3 axis) => default;
        public static bool operator ==(Quaternion a, Quaternion b) => true;
        public static bool operator !=(Quaternion a, Quaternion b) => false;
        public override bool Equals(object other) => other is Quaternion;
        public override int GetHashCode() => 0;
        public static Quaternion operator *(Quaternion a, Quaternion b) => default;
        public static Vector3 operator *(Quaternion q, Vector3 v) => default;
    }

    public static class Mathf
    {
        public const float Deg2Rad = 0.0174532924f;
        public const float Rad2Deg = 57.29578f;
        public const float PI = 3.14159274f;
        public static float Abs(float f) => 0f;
        public static float Min(float a, float b) => 0f;
        public static int Min(int a, int b) => 0;
        public static float Max(float a, float b) => 0f;
        public static int Max(int a, int b) => 0;
        public static float Clamp(float value, float min, float max) => 0f;
        public static int Clamp(int value, int min, int max) => 0;   // 実機にも int 版がある(MenuController の遊び方のページ・12-01)
        public static float Clamp01(float value) => 0f;
        public static float Lerp(float a, float b, float t) => 0f;
        public static float Sqrt(float f) => 0f;
        public static float Pow(float f, float p) => 0f;
        public static float Repeat(float t, float length) => 0f;   // 柱と岩の揺れの周期のずらし(TempleDepthVisuals・2026-11-02)   // 深度の石の出し入れの減速(DepthStones・2026-11-02)
        public static float Round(float f) => f;   // 説明の板の位置を画素に丸める(FloatingCaption・2026-11-02)
        public static float Sin(float f) => 0f;
        public static float Cos(float f) => 0f;
        public static int FloorToInt(float f) => 0;
        public static int RoundToInt(float f) => 0;
        public static float MoveTowards(float current, float target, float maxDelta) => 0f;
        public static float DeltaAngle(float current, float target) => 0f;
        public static float Atan2(float y, float x) => 0f;
        public static bool Approximately(float a, float b) => false;
    }

    // --- 演出の時間曲線。CardPlayPresenter の手触りに使う(2026-09-25 に追加) ---
    // 実機は class(struct ではない)。インスペクタで null になり得る点も実機と同じ
    public class AnimationCurve
    {
        public static AnimationCurve EaseInOut(float timeStart, float valueStart, float timeEnd, float valueEnd) => new AnimationCurve();
        public static AnimationCurve Linear(float timeStart, float valueStart, float timeEnd, float valueEnd) => new AnimationCurve();
        public float Evaluate(float time) => 0f;
        public int length => 0;   // キーの数。インスペクタで空のまま保存されると 0
    }

    public struct Bounds
    {
        public Bounds(Vector3 center, Vector3 size) { }
        public void Encapsulate(Bounds bounds) { }
        public Vector3 center => default;
        public Vector3 size => default;
        public Vector3 extents => default;
        public Vector3 min => default;   // 石の左の縁に文を寄せる(DepthStone・2026-11-01)
        public Vector3 max => default;
    }

    public class Mesh : Object
    {
        public Bounds bounds => default;
        public int GetBlendShapeIndex(string blendShapeName) => -1;   // 表情の瞬き(No8FaceExpression・2026-10-30)
    }
    public class MeshFilter : Component { public Mesh sharedMesh { get; set; } public Mesh mesh { get; set; } }
    public class SkinnedMeshRenderer : Renderer
    {
        public Mesh sharedMesh { get; set; }
        public float GetBlendShapeWeight(int index) => 0f;
        public void SetBlendShapeWeight(int index, float value) { }
    }

    // --- マテリアルの上書き。カードの数字色分けに使う(2026-09-22 に追加) ---
    //
    // ⚠ **形だけを実機に合わせてある。**中身は空でよいが、シグネチャが違うと
    // 「型は通るのに実機だけ赤い」が起きる。実機と揃えた点:
    //   - Color は float 4つの struct(byte ではない)
    //   - SetPropertyBlock の第2引数は**マテリアル番号**。付けないと
    //     サブメッシュごとの塗り分けが通らない
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f)
        {
            this.r = r; this.g = g; this.b = b; this.a = a;
        }
        public static Color white => default;
        public static Color red => default;
        public static Color yellow => default;
        public static Color cyan => default;
        public static Color black => default;
        public static Color clear => default;   // (0,0,0,0)。深度の石の「光らない」(DepthStones・2026-11-01)
        public static Color gray => default;    // CardObject.FaceColor の初期値・捨てる窓の空の札(2026-10-16)
        public static Color Lerp(Color a, Color b, float t) => default;   // t は 0〜1 に丸められる(実機も同じ)
        // 浮かぶ石・クレストの光り方(2026-11-01)。実機も成分ごとの足し算・掛け算で、1 を超えてよい(HDR の発光)
        public float maxColorComponent => 0f;
        public static Color operator +(Color a, Color b) => default;
        public static Color operator -(Color a, Color b) => default;
        public static Color operator *(Color a, float b) => default;
        public static Color operator *(float b, Color a) => default;
        public static Color operator *(Color a, Color b) => default;
    }

    // 実機は byte 4つ。Color との間に暗黙変換がある(クレストの数字の縁取り・2026-11-01)
    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static implicit operator Color(Color32 c) => default;
        public static implicit operator Color32(Color c) => default;
    }

    public class MaterialPropertyBlock
    {
        public void SetColor(int nameID, Color value) { }
        public void SetColor(string name, Color value) { }
        public void SetFloat(int nameID, float value) { }
        public float GetFloat(int nameID) => 0f;
        public void SetTexture(int nameID, Texture value) { }
        public void Clear() { }
    }

    // filterMode は Texture のプロパティ(実機)。LowResCamera(2026-10-29)が Point にする
    public enum FilterMode { Point = 0, Bilinear = 1, Trilinear = 2 }
    public class Texture : Object { public FilterMode filterMode { get; set; } }
    // CardPreview(2026-10-13)がカードの絵を写す
    public enum RenderTextureFormat { ARGB32 = 0 }
    public class RenderTexture : Texture
    {
        public RenderTexture(int width, int height, int depth, RenderTextureFormat format) { }
        // 記述子から作る形(LowResCamera・2026-10-29)
        public RenderTexture(RenderTextureDescriptor desc) { }
        public bool Create() => true;
        public bool Release() => true;
    }
    // 実機は struct。msaaSamples は**プロパティ**(LowResCamera・2026-10-29)
    public struct RenderTextureDescriptor
    {
        public RenderTextureDescriptor(int width, int height, UnityEngine.Experimental.Rendering.GraphicsFormat colorFormat, int depthBufferBits) : this() { }
        public int msaaSamples { get; set; }
    }
    // QualitySettings.globalTextureMipmapLimit は全体の値(Unity 2022.2 から。TextureMipLimit・2026-10-29)
    public static class QualitySettings
    {
        public static int globalTextureMipmapLimit { get; set; }
    }
    public enum CameraClearFlags { Skybox = 1, SolidColor = 2, Depth = 3, Nothing = 4 }
    public class Texture2D : Texture { }

    public class Shader : Object
    {
        public static int PropertyToID(string name) => 0;
        // 仮置きの石・クレストの材質(BlockoutMaterial・2026-11-01)。**ビルドに入っていないシェーダーは null**
        public static Shader Find(string name) => null;
        public bool isSupported => false;   // WebToonFallback(2026-11-10)。実機もインスタンスの get のみ
    }

    public class Renderer : Component
    {
        public bool enabled { get; set; }   // 実機も Renderer 自身が持つ(Behaviour ではない)
        public Bounds bounds => default;
        public void SetPropertyBlock(MaterialPropertyBlock properties) { }
        public void SetPropertyBlock(MaterialPropertyBlock properties, int materialIndex) { }
        public void GetPropertyBlock(MaterialPropertyBlock properties) { }
        public void GetPropertyBlock(MaterialPropertyBlock properties, int materialIndex) { }
        public Material[] sharedMaterials { get; set; }
        public Material sharedMaterial { get; set; }
        // 読むと**その Renderer 専用の複製**が作られる(実機)。浮かぶ石・クレストは1個ずつ色が違うのでこちら(2026-11-01)
        public Material material { get; set; }
    }
    // 継続効果の印(EffectCrests・2026-11-02)。実機も Sprite は Object の直下、SpriteRenderer は Renderer の派生
    public sealed class Sprite : Object { }
    public sealed class SpriteRenderer : Renderer
    {
        public Sprite sprite { get; set; }
        public Color color { get; set; }
    }

    public class Material : Object
    {
        public Material(Shader shader) { }
        public Material(Material source) { }
        public Shader shader { get; set; }   // WebToonFallback がシェーダーだけ替える(2026-11-10)
        public bool HasProperty(int nameID) => false;
        public bool HasProperty(string name) => false;
        // BlockoutMaterial(2026-11-01)
        public void SetColor(string name, Color value) { }
        public void SetColor(int nameID, Color value) { }
        public void SetFloat(string name, float value) { }
        public void SetFloat(int nameID, float value) { }
        public void EnableKeyword(string keyword) { }
        public void DisableKeyword(string keyword) { }
    }
    public class MeshRenderer : Renderer { }

    // --- クリック判定。3D の手札を拾うのに使う(2026-09-09 に追加) ---

    // 実機の Collider は Component 直下だが enabled を持つ(Behaviour ではない)
    public class Collider : Component { public bool enabled { get; set; } }

    // center / size は**その GameObject のローカル空間**。
    // だからメッシュと同じ GameObject に付ければ mesh.bounds をそのまま入れられる。
    public class BoxCollider : Collider
    {
        public Vector3 center { get; set; }
        public Vector3 size { get; set; }
    }

    public struct Ray
    {
        public Ray(Vector3 origin, Vector3 direction) : this() { }
        public Vector3 origin => default;
        public Vector3 direction => default;
    }

    // ⚠ collider / transform は**読み取り専用のプロパティ**。実機と形を合わせている。
    public struct RaycastHit
    {
        public Collider collider => default;
        public Transform transform => default;
        public Vector3 point => default;
        public float distance => default;
    }

    public static class Physics
    {
        public static bool Raycast(Ray ray, out RaycastHit hitInfo)
        { hitInfo = default; return false; }
        public static bool Raycast(Ray ray, out RaycastHit hitInfo, float maxDistance)
        { hitInfo = default; return false; }
        // 作り直したクレストの当たり判定を今すぐ効かせる(EffectCrests・2026-11-02)
        public static void SyncTransforms() { }
    }

    public class Camera : Behaviour
    {
        // ⚠ **MainCamera タグが要る。**タグが無いと実機では null が返る。
        public static Camera main => null;
        public Ray ScreenPointToRay(Vector3 position) => default;
        // InfoBalloons(10-13)。z はカメラからの距離で、**カメラの後ろだと負**。Y は下から上。
        public Vector3 WorldToScreenPoint(Vector3 position) => default;
        public bool orthographic { get; set; }
        public float orthographicSize { get; set; }
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public CameraClearFlags clearFlags { get; set; }
        public Color backgroundColor { get; set; }
        public RenderTexture targetTexture { get; set; }
        // LowResCamera(2026-10-29)が写り方を写して子に描かせる
        public int cullingMask { get; set; }
        public float depth { get; set; }
        public float fieldOfView { get; set; }
        public void CopyFrom(Camera other) { }
        // 深度の石の置き場(DepthStones・2026-11-01)。z はカメラからの距離(ワールド単位)
        public Vector3 ViewportToWorldPoint(Vector3 position) => default;
    }

    public class Transform : Component
    {
        public Vector3 position { get; set; }
        public Vector3 localPosition { get; set; }
        public Quaternion rotation { get; set; }
        public Quaternion localRotation { get; set; }
        public Vector3 localScale { get; set; }
        public Transform parent { get; set; }
        public Vector3 InverseTransformVector(Vector3 vector) => default;
        public Vector3 lossyScale => default;
        public void SetPositionAndRotation(Vector3 position, Quaternion rotation) { }
        public Vector3 right => default;
        // 実機は set もある(向きを変える)。浮かぶ石をカメラへ向けるのに読む(2026-11-01)
        public Vector3 forward { get; set; }
        public Vector3 up { get; set; }
        public int childCount => 0;
        public Transform GetChild(int index) => default;
        public void SetParent(Transform parent, bool worldPositionStays) { }
    }

    public class GameObject : Object
    {
        public GameObject(string name) { }
        public UnityEngine.SceneManagement.Scene scene => default;   // 決着の画面の「もう一度」で読み直す(2026-10-06)
        public bool activeSelf => false;
        public Transform transform => default;
        public void SetActive(bool value) { }
        public T GetComponent<T>() => default;
        public T GetComponentInChildren<T>() => default;
        public T[] GetComponentsInChildren<T>(bool includeInactive) => default;   // WebToonFallback(2026-11-10)
        public T AddComponent<T>() where T : Component => default;
        // 仮置きの石・クレスト(2026-11-01)。**コライダーが付いて来る**ので、CardPicker で拾える
        public static GameObject CreatePrimitive(PrimitiveType type) => null;
    }

    public enum PrimitiveType { Sphere = 0, Capsule = 1, Cylinder = 2, Cube = 3, Plane = 4, Quad = 5 }
}

// TextMeshPro。**com.unity.ugui に同梱**(URP の間接依存として解決されている)。
// 3D のカードに数字と名前を出すのに使う。
namespace TMPro
{
    public class TMP_Text : UnityEngine.MonoBehaviour
    {
        public string text { get; set; }
        public float fontSize { get; set; }
        // TargetDialFaces(2026-10-13 に Scripts/Battle/ へ移った)が使う
        public TMP_FontAsset font { get; set; }
        public FontStyles fontStyle { get; set; }
        public TextAlignmentOptions alignment { get; set; }
        public UnityEngine.Color color { get; set; }
        [System.Obsolete("The enabledWordWrapping property is now obsolete. Please use the textWrappingMode property instead.")]
        public bool enableWordWrapping { get; set; }
        public UnityEngine.RectTransform rectTransform => null;
        // クレストの数字の縁取り(EffectCrests・2026-11-01)。実機は Color32
        public float outlineWidth { get; set; }
        public UnityEngine.Color32 outlineColor { get; set; }
        // 読むと**その文字専用の材質の複製**が作られる(実機)。深度の石の数字の光(DepthStone・2026-11-01)
        public UnityEngine.Material fontMaterial { get; set; }
    }
    public class TMP_FontAsset : UnityEngine.Object { }
    public enum FontStyles { Normal = 0, Bold = 1 }
    public enum TextAlignmentOptions { Left = 513, Center = 514 }
    public class TextMeshPro : TMP_Text { }
    public class TextMeshProUGUI : TMP_Text { }
}

// UI Toolkit。BattleHud が使う範囲だけ。
namespace UnityEngine.UIElements
{
    // 実機の WorldToLocal は VisualElementExtensions の拡張メソッド(Vector2 版と Rect 版)。FloatingCaption が Rect 版を使う(2026-11-10)
    public static class VisualElementExtensions
    {
        public static Vector2 WorldToLocal(this VisualElement ele, Vector2 p) => default;
        public static Rect WorldToLocal(this VisualElement ele, Rect r) => default;
    }

    public class VisualElement
    {
        public string name { get; set; }
        // ⚠ 型はあるが**ランタイムパネルでは描画されない**(エディタ UI 専用)。
        //    型チェックが通っても画面には出ない。→ Unity接続メモ §3-8
        public string tooltip { get; set; }
        public bool enabledSelf { get; }
        public bool enabledInHierarchy { get; }
        public IStyle style { get; }
        /// <summary>
        /// レイアウト後の実際の値(InfoBalloons・10-13)。**style と違って包み型ではなく生の値**。
        /// 一度もレイアウトされていない要素では幅・高さが NaN。
        /// </summary>
        public IResolvedStyle resolvedStyle { get; }
        /// <summary>
        /// クリックを拾うか(ActiveEffectWindow・10-15)。Ignore でも**子は自分の値で拾う**ので、
        /// 子ごと止めたいときは子にも付ける。
        /// </summary>
        public PickingMode pickingMode { get; set; }

        /// <summary>要素の矩形。**パネル座標**。画面座標と混ぜないこと。</summary>
        public Rect worldBound => default;

        /// <summary>親に対するレイアウト後の矩形(FloatingCaption がパネルの根の大きさを読む・2026-11-01)。</summary>
        public Rect layout => default;

        /// <summary>親の要素(FloatingCaption が隠さない箱を板の座標に直す・2026-11-10)。実機も get のみ</summary>
        public VisualElement parent => null;

        /// <summary>まだ画面に載っていない要素では null。</summary>
        public IPanel panel => null;

        /// <summary>
        /// 要素に紐づく遅延実行(BattleResultView・10-18)。実機の形: <c>Execute(Action)</c> が
        /// <c>IVisualElementScheduledItem</c> を返し、<c>StartingIn(long ms)</c> も同じ型を返す。
        /// </summary>
        public IVisualElementScheduler schedule { get; }

        public T Q<T>(string name = null, string className = null) where T : VisualElement
            => null;
        public VisualElement Q(string name = null, string className = null) => null;
        public System.Collections.Generic.List<T> Query<T>(string name = null)
            where T : VisualElement => null;

        public void Add(VisualElement child) { }
        public void Remove(VisualElement child) { }
        public void Clear() { }
        public void SetEnabled(bool value) { }

        // USS のクラス。**インラインの style より弱い**ので、コードで style を直接書いた
        // プロパティは、クラスを付け替えても戻らない。
        public void AddToClassList(string className) { }
        public void RemoveFromClassList(string className) { }
        public void EnableInClassList(string className, bool enable) { }
        public bool ClassListContains(string className) => false;
        public System.Collections.Generic.IEnumerable<VisualElement> Children() => null;

        // イベントの登録(DiscardWindow がカードの札の ClickEvent を拾う・2026-10-16)。形は実機の CallbackEventHandler に合わせる
        public void RegisterCallback<TEventType>(EventCallback<TEventType> callback, TrickleDown useTrickleDown = TrickleDown.NoTrickleDown)
            where TEventType : EventBase<TEventType>, new() { }
    }

    public delegate void EventCallback<in TEventType>(TEventType evt);
    public enum TrickleDown { NoTrickleDown = 0, TrickleDown = 1 }
    public abstract class EventBase { }
    public abstract class EventBase<T> : EventBase where T : EventBase<T>, new() { }
    public class ClickEvent : EventBase<ClickEvent> { }
    // 実機では PointerEventBase<T> を継承する(ここでは中身を使わないので EventBase<T> で足りる)
    public sealed class PointerEnterEvent : EventBase<PointerEnterEvent> { }
    public sealed class PointerLeaveEvent : EventBase<PointerLeaveEvent> { }

    /// <summary>
    /// 中身が多いときにスクロールする器(DiscardWindow の候補の列・2026-10-16)。
    /// 実機では Add / Clear が中の contentContainer に向く。
    /// </summary>
    public class ScrollView : VisualElement
    {
        public ScrollView() { }
        public VisualElement contentContainer => null;
    }

    public interface IPanel
    {
        VisualElement visualTree { get; }   // パネルの根。layout が画面全体の大きさ(FloatingCaption・2026-11-01)
    }

    /// <summary>
    /// **画面座標 → パネル座標**の変換。ランタイムのパネルはスケールが 1:1 とは限らないので、
    /// worldBound と比べる前に必ず通すこと。
    /// ⚠ 実機では Y が反転している。呼ぶ側で `Screen.height - y` を渡す。
    /// </summary>
    public static class RuntimePanelUtils
    {
        public static Vector2 ScreenToPanel(IPanel panel, Vector2 screenPosition) => default;
        // ワールド座標 → パネル座標を1回で(Y の反転も中でやる)。浮かぶ文の置き場(FloatingCaption・2026-11-01)
        public static Vector2 CameraTransformWorldToPanel(IPanel panel, Vector3 worldPosition, Camera camera) => default;
    }

    public enum DisplayStyle { Flex, None }

    // style の各プロパティは**生の enum ではなく StyleEnum<T>**。
    // 暗黙変換があるので `style.display = DisplayStyle.None;` と書ける。
    //
    // ⚠ **ここを生の DisplayStyle にしないこと。**それでも代入は通るので
    //    今のコードは緑になるが、`style.display.value` を読む書き方をした瞬間に
    //    「ツールは緑・Unity は赤」になる。**スタブの形が違うと緑が嘘になる。**
    public struct StyleEnum<T> where T : struct
    {
        public T value { get; set; }
        public StyleEnum(T v) : this() { value = v; }
        public static implicit operator StyleEnum<T>(T v) => new StyleEnum<T>(v);
    }

    public enum StyleKeyword { Undefined, Null, Auto, None, Initial }

    public enum LengthUnit { Pixel, Percent }

    // px と % を1つの型で運ぶ。**float の暗黙変換は px** になる。
    public struct Length
    {
        public float value { get; set; }
        public LengthUnit unit { get; set; }

        public Length(float v) : this() { value = v; unit = LengthUnit.Pixel; }
        public Length(float v, LengthUnit u) : this() { value = v; unit = u; }

        public static Length Percent(float p) => new Length(p, LengthUnit.Percent);

        public static implicit operator Length(float v) => new Length(v);
    }

    // 長さの style は **Length そのものではなく StyleLength**。
    // `auto` はキーワード側で持つので、`style.left = 0f` と
    // `style.left = new StyleLength(StyleKeyword.Auto)` は別物。
    public struct StyleLength
    {
        public Length value { get; set; }
        public StyleKeyword keyword { get; set; }

        public StyleLength(Length v) : this() { value = v; }
        public StyleLength(float v) : this() { value = new Length(v); }
        public StyleLength(StyleKeyword k) : this() { keyword = k; }

        public static implicit operator StyleLength(Length v) => new StyleLength(v);
        public static implicit operator StyleLength(float v) => new StyleLength(v);
        public static implicit operator StyleLength(StyleKeyword k) => new StyleLength(k);
    }

    // 拡縮の style も**Scale そのものではなく StyleScale**(StyleLength と同じ包み方)。
    // 結果の数字を「ボン」と出すのに使う(2026-09-25 に追加)。
    // 実機の Scale は Vector3 を持つ。Vector2 版のコンストラクタは z=1 で埋まる
    public struct Scale
    {
        public Vector3 value { get; set; }
        public Scale(Vector3 scale) : this() { value = scale; }
        public Scale(Vector2 scale) : this() { value = new Vector3(scale.x, scale.y, 1f); }
    }

    public struct StyleScale
    {
        public Scale value { get; set; }
        public StyleKeyword keyword { get; set; }

        public StyleScale(Scale v) : this() { value = v; }
        public StyleScale(StyleKeyword k) : this() { keyword = k; }

        public static implicit operator StyleScale(Scale v) => new StyleScale(v);
        public static implicit operator StyleScale(StyleKeyword k) => new StyleScale(k);
    }

    // 平行移動の style。scale と同じく Translate を StyleTranslate で包む(2026-09-29 に追加。畳みで数字を落とす)
    public struct Translate
    {
        public Length x { get; set; }
        public Length y { get; set; }
        public Translate(Length x, Length y) : this() { this.x = x; this.y = y; }
    }

    public struct StyleTranslate
    {
        public Translate value { get; set; }
        public StyleKeyword keyword { get; set; }
        public StyleTranslate(Translate v) : this() { value = v; }
        public StyleTranslate(StyleKeyword k) : this() { keyword = k; }
        public static implicit operator StyleTranslate(Translate v) => new StyleTranslate(v);
        public static implicit operator StyleTranslate(StyleKeyword k) => new StyleTranslate(k);
    }

    // 回転の style。畳みの矢印を道筋の角度に向ける(2026-09-29 に追加)
    public enum AngleUnit { Degree, Gradian, Radian, Turn }
    public struct Angle
    {
        public Angle(float value) : this() { }
        public Angle(float value, AngleUnit unit) : this() { }
    }
    public struct Rotate
    {
        public Rotate(Angle angle) : this() { }
    }
    public struct StyleRotate
    {
        public Rotate value { get; set; }
        public StyleRotate(Rotate v) : this() { value = v; }
        public static implicit operator StyleRotate(Rotate v) => new StyleRotate(v);
    }

    // 数値の style(opacity など)。float から暗黙変換できる(2026-09-29 に追加。HP の変化量を消す)
    public struct StyleFloat
    {
        public float value { get; set; }
        public StyleKeyword keyword { get; set; }
        public StyleFloat(float v) : this() { value = v; }
        public StyleFloat(StyleKeyword k) : this() { keyword = k; }
        public static implicit operator StyleFloat(float v) => new StyleFloat(v);
        public static implicit operator StyleFloat(StyleKeyword k) => new StyleFloat(k);
    }

    // display: none と違い、Hidden は場所を取ったまま見えなくなる。
    public enum Visibility { Visible, Hidden }

    public enum PickingMode { Position, Ignore }

    public interface IResolvedStyle
    {
        DisplayStyle display { get; }
        float width { get; }
        float height { get; }
    }

    public interface IVisualElementScheduler
    {
        IVisualElementScheduledItem Execute(System.Action updateEvent);
    }

    public interface IVisualElementScheduledItem
    {
        IVisualElementScheduledItem StartingIn(long delayMs);
        IVisualElementScheduledItem Every(long intervalMs);
        void Pause();   // 告げる表示を出し直すとき、前の「消す」を止める(DepthAnnouncement・2026-11-01)
    }

    public interface IStyle
    {
        StyleEnum<DisplayStyle> display { get; set; }
        StyleEnum<Visibility> visibility { get; set; }
        StyleLength width { get; set; }
        StyleLength height { get; set; }
        StyleLength left { get; set; }
        StyleLength right { get; set; }
        StyleLength top { get; set; }
        StyleLength bottom { get; set; }
        StyleScale scale { get; set; }
        StyleTranslate translate { get; set; }
        StyleRotate rotate { get; set; }
        StyleFloat opacity { get; set; }
        StyleBackground backgroundImage { get; set; }
        // 地の色(DiscardWindow が札を数字の色で塗る・2026-10-16)。**生の Color ではなく StyleColor**(実機と同じ)
        StyleColor backgroundColor { get; set; }
        // 全画面に敷く(LowResCamera・2026-10-29)
        StyleEnum<Position> position { get; set; }
    }

    public struct StyleColor
    {
        public Color value;
        public StyleColor(Color v) : this() { value = v; }
        public static implicit operator StyleColor(Color v) => new StyleColor(v);
    }

    // 背景画像の style(CardEffectWindow がカードの絵を貼る・2026-10-13)
    public struct Background
    {
        public static Background FromRenderTexture(UnityEngine.RenderTexture rt) => default;
    }
    public struct StyleBackground
    {
        public StyleBackground(Background v) : this() { }
        public static implicit operator StyleBackground(Background v) => new StyleBackground(v);
    }

    public class Label : VisualElement
    {
        public Label() { }
        public Label(string text) { }
        public string text { get; set; }
    }

    public class Button : VisualElement
    {
        public Button() { }
        public Button(System.Action clickEvent) { }
        public string text { get; set; }
        public event System.Action clicked { add { } remove { } }
    }

    public class VisualTreeAsset : ScriptableObject
    {
        public TemplateContainer Instantiate() => null;
        public TemplateContainer CloneTree() => null;
        public void CloneTree(VisualElement target) { }
    }

    public class TemplateContainer : VisualElement { }

    // パネルの設定(LowResCamera・2026-10-29)。**sortingOrder は float**(実機)
    public class StyleSheet : ScriptableObject { }
    public class ThemeStyleSheet : StyleSheet { }
    public enum PanelScaleMode { ConstantPixelSize, ConstantPhysicalSize, ScaleWithScreenSize }
    public class PanelSettings : ScriptableObject
    {
        public ThemeStyleSheet themeStyleSheet { get; set; }
        public PanelScaleMode scaleMode { get; set; }
        public float scale { get; set; }
        public float sortingOrder { get; set; }
    }
    public enum Position { Relative, Absolute }

    public class UIDocument : MonoBehaviour
    {
        public VisualElement rootVisualElement { get; }
        public VisualTreeAsset visualTreeAsset { get; set; }
        public PanelSettings panelSettings { get; set; }
    }
}

// DOTween(Demigiant)。**本物の DLL は本物の UnityEngine を前提にしているので参照できない。**
// 使う API だけを写す。型の階層(Tween ← Tweener ← TweenerCore / Tween ← Sequence)と
// 拡張メソッドの置き場(ShortcutExtensions / TweenSettingsExtensions / TweenExtensions)は実物に合わせた(2026-09-27)
namespace DG.Tweening.Plugins.Options
{
    public struct VectorOptions { }
    public struct NoOptions { }
}

namespace DG.Tweening.Core
{
    public class TweenerCore<T1, T2, TPlugOptions> : DG.Tweening.Tweener where TPlugOptions : struct { }
}

namespace DG.Tweening
{
    using DG.Tweening.Core;
    using DG.Tweening.Plugins.Options;

    public delegate void TweenCallback();
    public delegate void TweenCallback<in T>(T value);

    // 使っているのは OutBack だけ。数値の並びは実物と揃えていない(型チェックしかしないので効かない)
    public enum Ease { Unset, Linear, OutBack, InOutQuad, OutQuad }

    public abstract class Tween { }
    public abstract class Tweener : Tween { }
    public sealed class Sequence : Tween { }

    public static class DOTween
    {
        public static Sequence Sequence() => default;
    }

    public static class DOVirtual
    {
        public static Tweener Float(float from, float to, float duration, TweenCallback<float> onVirtualUpdate) => default;
    }

    public static class TweenSettingsExtensions
    {
        public static Sequence Append(this Sequence s, Tween t) => default;
        public static Sequence Join(this Sequence s, Tween t) => default;
        public static Sequence AppendCallback(this Sequence s, TweenCallback callback) => default;
        public static Sequence AppendInterval(this Sequence s, float interval) => default;
        public static T SetEase<T>(this T t, Ease ease) where T : Tween => default;
        public static T SetEase<T>(this T t, UnityEngine.AnimationCurve animCurve) where T : Tween => default;
        public static T SetLink<T>(this T t, UnityEngine.GameObject gameObject) where T : Tween => default;
    }

    public static class TweenExtensions
    {
        public static UnityEngine.YieldInstruction WaitForCompletion(this Tween t) => default;
        public static float Duration(this Tween t, bool includeLoops = true) => 0f;
        public static void Kill(this Tween t, bool complete = false) { }
    }

    public static class ShortcutExtensions
    {
        public static TweenerCore<UnityEngine.Vector3, UnityEngine.Vector3, VectorOptions> DOMove(this UnityEngine.Transform target, UnityEngine.Vector3 endValue, float duration, bool snapping = false) => default;
        public static TweenerCore<UnityEngine.Vector3, UnityEngine.Vector3, VectorOptions> DOScale(this UnityEngine.Transform target, UnityEngine.Vector3 endValue, float duration) => default;
        public static TweenerCore<UnityEngine.Quaternion, UnityEngine.Quaternion, NoOptions> DORotateQuaternion(this UnityEngine.Transform target, UnityEngine.Quaternion endValue, float duration) => default;
    }
}

// URP のポストプロセス。com.unity.render-pipelines.core(自動参照)にある。
// 深度ごとの Volume の重みを DepthEnvironment が混ぜる(2026-10-02 に追加)。
// 実機の weight は**フィールド**(プロパティではない)。
namespace UnityEngine.Rendering
{
    public class Volume : UnityEngine.MonoBehaviour
    {
        public float weight;
    }
    public enum AmbientMode { Skybox = 0, Trilight = 1, Flat = 3, Custom = 4 }

    // 今の描画パイプライン(WebToonFallback・2026-11-10)。実機の currentRenderPipeline は get のみの static プロパティ
    public abstract class RenderPipelineAsset : UnityEngine.ScriptableObject { }
    public static class GraphicsSettings
    {
        public static RenderPipelineAsset currentRenderPipeline => null;
    }
}

// URP のカメラの追加データ(LowResCamera・2026-10-29)。実機は MonoBehaviour で、renderPostProcessing はプロパティ
namespace UnityEngine.Rendering.Universal
{
    public class UniversalAdditionalCameraData : UnityEngine.MonoBehaviour
    {
        public bool renderPostProcessing { get; set; }
    }

    // 描画設定と Render Objects(WebToonFallback が輪郭線の上書き材質を差し替える・2026-11-10)。
    // 実機: rendererFeatures はプロパティ(List)/ SetDirty は ScriptableRendererData のメソッド /
    // RenderObjects.settings はフィールドで、型は入れ子の RenderObjectsSettings / overrideMaterial もフィールド
    public abstract class ScriptableRendererFeature : UnityEngine.ScriptableObject
    {
        public abstract void Create();
    }
    // 実機(URP 12 以降)の rendererDataList は ReadOnlySpan<ScriptableRendererData>(配列ではない)
    public class UniversalRenderPipelineAsset : UnityEngine.Rendering.RenderPipelineAsset
    {
        public System.ReadOnlySpan<ScriptableRendererData> rendererDataList => default;
    }
    public abstract class ScriptableRendererData : UnityEngine.ScriptableObject
    {
        public System.Collections.Generic.List<ScriptableRendererFeature> rendererFeatures => null;
        public void SetDirty() { }   // 実機は ScriptableObject.SetDirty を隠す new。スタブの ScriptableObject には無いので new を外した
    }
    public class RenderObjects : ScriptableRendererFeature
    {
        public RenderObjectsSettings settings = new RenderObjectsSettings();
        public override void Create() { }
        public class RenderObjectsSettings
        {
            public UnityEngine.Material overrideMaterial = null;
        }
    }
}

// 色の形式(LowResCamera・2026-10-29)。値は実機と揃えていない(型チェックだけ)
namespace UnityEngine.Experimental.Rendering
{
    public enum GraphicsFormat { None = 0, R8G8B8A8_SRGB = 4 }
}

// UnityEvent。キャラクターの配布物 No8_Combat_v004 が AnimationEvent の受け渡しに使う(2026-10-05 に追加)。
// 実機は UnityEventBase を継承した abstract ではないクラス(派生して [Serializable] で使う)。
namespace UnityEngine.Events
{
    public class UnityEvent<T0>
    {
        public void Invoke(T0 arg0) { }
        public void AddListener(UnityAction<T0> call) { }
        public void RemoveListener(UnityAction<T0> call) { }
    }
    public delegate void UnityAction<T0>(T0 arg0);
    public delegate void UnityAction<T0, T1>(T0 arg0, T1 arg1);   // SceneManager.sceneLoaded(2026-11-10)
}

// シーンの読み直し。決着の画面の「もう一度」(BattleDriver.Restart)が使う(2026-10-06 に追加)。
// エディタだけの経路(EditorSceneManager.LoadSceneInPlayMode)は #if UNITY_EDITOR の中なので、ここには要らない。
namespace UnityEngine.SceneManagement
{
    public struct Scene
    {
        public int buildIndex => 0;
        public string path => null;
        public string name => null;
        public bool isLoaded => false;                                  // WebToonFallback(2026-11-10)
        public UnityEngine.GameObject[] GetRootGameObjects() => null;   // 同上
    }
    public enum LoadSceneMode { Single = 0, Additive = 1 }
    public static class SceneManager
    {
        public static void LoadScene(int sceneBuildIndex) { }
        public static void LoadScene(string sceneName) { }
        // WebToonFallback(2026-11-10)。実機の sceneLoaded は event UnityAction<Scene, LoadSceneMode>
        public static event UnityEngine.Events.UnityAction<Scene, LoadSceneMode> sceneLoaded { add { } remove { } }
        public static int sceneCount => 0;
        public static Scene GetSceneAt(int index) => default;
    }
}
