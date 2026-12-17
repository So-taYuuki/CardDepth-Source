using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// この環境で lilToon が動かないとき(WebGL)だけ、キャラの材質を WebGL 用のトゥーンに付け替える。
///
/// lilToon 2.4.1 は WebGL(gles3)で「All subshaders removed」になり、URP/Unlit(真っ白)に落ちる。
/// 上流にも未解決の報告がある(lilToon #257 #258 #303)→ Unity接続メモ §12。
/// そこで lilToon と同じプロパティ名を持つ <c>CardDepth/Web/Toon</c> と <c>CardDepth/Web/ToonOutline</c> を用意し、
/// 材質を「複製してシェーダーだけ替える」。プロパティ名が同じなので、材質の値はそのまま効く。
///
/// - 付け替えるのは、シェーダーが <see cref="Shader.isSupported"/> で false の材質だけ。Windows では何もしない
/// - 資産(.mat・PC_Renderer)は書き換えない。複製を作って差し替え、終了時に元へ戻す
/// - 輪郭線は RenderObjects の上書き材質なので、描画設定(ScriptableRendererData)の側で差し替える
/// - エディタでは、メニュー「CardDepth/Web/WebGL のキャラの見た目を Play で試す」で強制的に付け替えられる
///   (<c>Assets/Scripts/Editor/Web/WebToonPreviewMenu.cs</c>)
/// </summary>
public static class WebToonFallback
{
    const string ToonShaderResource = "CardDepthWebToon";
    const string OutlineShaderResource = "CardDepthWebToonOutline";

    /// <summary>エディタで WebGL の見た目を試すときに true(EditorPrefs から読む)。</summary>
    public const string ForcePrefKey = "CardDepth.WebToonFallback.Force";

    /// <summary>
    /// WebGL だけの見た目の調整: 材質名に含まれる語 → ハイライトの倍率(<c>_WebSpecularScale</c>)。
    /// 髪は WebGL で lilToon よりつやが強く見えた(11-04 本人。エディタで同じ瞬間を並べると差は無く、原因は未特定)。
    /// </summary>
    static readonly (string nameContains, float specularScale)[] WebLookTweaks =
    {
        ("Hair", 0.6f),
    };

    static Shader toonShader;
    static Shader outlineShader;
    static readonly Dictionary<Material, Material> replaced = new Dictionary<Material, Material>();
    static readonly List<(RenderObjects feature, ScriptableRendererData data, Material original)> outlineSwaps
        = new List<(RenderObjects, ScriptableRendererData, Material)>();
    static bool hooked;

    static bool Forced
    {
        get
        {
#if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetBool(ForcePrefKey, false);
#else
            return false;
#endif
        }
    }

    static bool NeedsSwap(Material m)
    {
        if (m == null || m.shader == null) return false;
        if (m.shader == toonShader || m.shader == outlineShader) return false;
        if (!IsLilToon(m.shader)) return false;
#if UNITY_WEBGL && !UNITY_EDITOR
        // WebGL のプレイヤーでは isSupported に頼らない。11-04 のビルドで、lilToon は白く描かれているのに
        // 差し替えが起きなかった(フォールバックで描けるので「対応している」と返ると読んでいる・未確認)
        return true;
#else
        return Forced || !m.shader.isSupported;
#endif
    }

    static bool IsLilToon(Shader s)
    {
        string n = s.name;
        return n.StartsWith("lilToon") || n.StartsWith("_lil/") || n.StartsWith("Hidden/lilToon") || n.StartsWith("Hidden/ltspass");
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        toonShader = Resources.Load<Shader>(ToonShaderResource);
        outlineShader = Resources.Load<Shader>(OutlineShaderResource);
        if (toonShader == null || outlineShader == null)
        {
            Debug.LogWarning("[WebToonFallback] WebGL 用のシェーダーが Resources に見つからない");
            return;
        }

        if (!hooked)
        {
            hooked = true;
            SceneManager.sceneLoaded += (scene, mode) => SwapRenderers(scene);
            Application.quitting += RestoreAll;
        }

        SwapOutline();
        for (int i = 0; i < SceneManager.sceneCount; i++) SwapRenderers(SceneManager.GetSceneAt(i));
    }

    /// <summary>場面の中の Renderer の材質を差し替える。後から出したキャラは <see cref="Apply"/> を呼ぶ。</summary>
    static void SwapRenderers(Scene scene)
    {
        if (!scene.isLoaded || toonShader == null) return;
        int before = replaced.Count;
        foreach (var root in scene.GetRootGameObjects()) Apply(root);
#if UNITY_WEBGL && !UNITY_EDITOR
        LogShaders(scene, replaced.Count - before);
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    /// <summary>WebGL で、場面の材質がどのシェーダーで読み込まれたかを console に1行で出す(差し替えが効かないときの手がかり)。</summary>
    static void LogShaders(Scene scene, int swapped)
    {
        var seen = new SortedDictionary<string, int>();
        foreach (var root in scene.GetRootGameObjects())
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || m.shader == null) continue;
                    string key = m.shader.name + (m.shader.isSupported ? "" : "(unsupported)");
                    seen.TryGetValue(key, out int n);
                    seen[key] = n + 1;
                }
        var parts = new List<string>();
        foreach (var kv in seen) parts.Add(kv.Key + "×" + kv.Value);
        Debug.Log("[WebToonFallback] " + scene.name + ": 差し替え " + swapped + " 材質 / 輪郭線 " + outlineSwaps.Count + " / シェーダー " + string.Join(", ", parts));
    }
#endif

    /// <summary>この GameObject 以下の Renderer の材質を、要るときだけ差し替える。</summary>
    public static void Apply(GameObject root)
    {
        if (toonShader == null) return;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!NeedsSwap(mats[i])) continue;
                mats[i] = GetReplacement(mats[i], toonShader);
                changed = true;
            }
            if (changed) r.sharedMaterials = mats;
        }
    }

    static Material GetReplacement(Material original, Shader shader)
    {
        if (replaced.TryGetValue(original, out var copy)) return copy;
        // 複製してシェーダーだけ替える。同じ名前のプロパティは値が残る
        copy = new Material(original) { name = original.name + " (Web)", shader = shader, hideFlags = HideFlags.DontSave };
        if (shader == toonShader)
            foreach (var (nameContains, specularScale) in WebLookTweaks)
                if (original.name.Contains(nameContains)) copy.SetFloat("_WebSpecularScale", specularScale);
        replaced[original] = copy;
        return copy;
    }

    static void SwapOutline()
    {
        if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)) return;
        foreach (var data in urp.rendererDataList)
        {
            if (data == null) continue;
            foreach (var feature in data.rendererFeatures)
            {
                if (!(feature is RenderObjects ro)) continue;
                var m = ro.settings.overrideMaterial;
                if (!NeedsSwap(m)) continue;
                outlineSwaps.Add((ro, data, m));
                ro.settings.overrideMaterial = GetReplacement(m, outlineShader);
                ro.Create();
                data.SetDirty();
            }
        }
    }

    /// <summary>描画設定と材質を元に戻す。エディタで Play を抜けたときに資産へ複製が残らないようにする。</summary>
    public static void RestoreAll()
    {
        foreach (var (feature, data, original) in outlineSwaps)
        {
            if (feature == null) continue;
            feature.settings.overrideMaterial = original;
            feature.Create();
            if (data != null) data.SetDirty();
        }
        outlineSwaps.Clear();
        foreach (var copy in replaced.Values)
        {
            if (copy == null) continue;
            if (Application.isPlaying) Object.Destroy(copy); else Object.DestroyImmediate(copy);
        }
        replaced.Clear();
    }
}
