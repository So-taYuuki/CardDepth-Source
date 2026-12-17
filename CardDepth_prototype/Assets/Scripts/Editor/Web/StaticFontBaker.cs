using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.Text;

/// <summary>
/// NotoSansJP の字体資産を**使う文字だけを焼いた静的な形**にする(11-04・WebGL の初回ロードを軽くするため)。
///
/// <para>
/// 動的な字体資産は、足りない文字をその場で otf から焼くので、otf(Regular 4.5MB + Bold 4.7MB)を丸ごとビルドに積む。
/// 圧縮がほとんど効かず、ダウンロードで 7.5MB あった。静的にすると otf への参照が外れ、焼いた絵だけが入る。
/// </para>
/// <para>
/// **全プラットフォーム共通**(字体資産は1つなので)。エディタで見えている文字 = WebGL で出る文字になる。
/// ⚠ **画面に新しい文字を足したら焼き直す**(メニュー「CardDepth/Web/字体を使う文字だけで焼き直す」)。
/// 焼いていない文字は表示されない。ビルドの前に <see cref="Check"/> が足りない文字を警告に出す。
/// </para>
/// <para>
/// 集める先: Core と <c>Assets/Scripts</c>(Editor を除く)の C# の文字列リテラル / UXML / シーン / <c>Assets/Settings</c> の資産。
/// コメントは数えない。足りない文字があれば <see cref="Extra"/> に足す。
/// </para>
/// </summary>
public sealed class StaticFontBaker : IPreprocessBuildWithReport
{
    private const string RegularPath = "Assets/Art/Fonts/NotoSansJP/NotoSansJP-Regular SDF.asset";
    private const string BoldPath = "Assets/Art/Fonts/NotoSansJP/NotoSansJP-Bold SDF.asset";

    /// <summary>焼く大きさ。元は 90 / 9(1文字が大きく、613 字で絵が 7 枚ほどになる)。UI の文字は大きくても 60px 程度なので 48 で足りる見立て</summary>
    private const int PointSize = 48;
    private const int Padding = 6;

    /// <summary>集めた文字に加えて必ず焼く文字(実行中に組み立てる文字列で使うもの)</summary>
    private const string Extra = "…・、。「」『』（）〜ー！？：％＋－×÷＝→←↑↓○●◎△▲▽▼□■◇◆★☆";

    public int callbackOrder => 0;

    [MenuItem("CardDepth/Web/字体を使う文字だけで焼き直す")]
    public static void Bake()
    {
        string chars = CollectCharacters();
        foreach (var path in new[] { RegularPath, BoldPath })
        {
            var asset = AssetDatabase.LoadAssetAtPath<FontAsset>(path);
            if (asset == null) { Debug.LogError($"[StaticFontBaker] 見つからない: {path}"); continue; }
            BakeOne(asset, chars);
        }
    }

    private static void BakeOne(FontAsset asset, string chars)
    {
        // 元の otf は資産に残してある GUID から引く(静的にした後は参照が外れているので)
        var so = new SerializedObject(asset);
        var font = AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(so.FindProperty("m_SourceFontFileGUID").stringValue));
        if (font == null) { Debug.LogError($"[StaticFontBaker] {asset.name}: 元の otf が見つからない"); return; }

        // 動的にして otf をつなぎ直すと、焼けるようになる
        asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        so.Update();
        so.FindProperty("m_SourceFontFile").objectReferenceValue = font;
        so.ApplyModifiedPropertiesWithoutUndo();

        // 焼く大きさを変える。文字の寸法(faceInfo)は**今の値を大きさの比で縮める**。
        // otf から読み直す(FontEngine.GetFaceInfo)と行の高さ・上端の取り方が元の資産と違い、
        // 文字の縦位置が数 px ずれた(11-04 に撮って確認)。比で縮めれば並びは変わらない。
        // 何度焼き直しても同じ値になる(今の大きさとの比なので)
        asset.faceInfo = Scaled(asset.faceInfo, PointSize);
        so.Update();
        so.FindProperty("m_AtlasPadding").intValue = Padding;
        so.FindProperty("m_fontAssetCreationEditorSettings.pointSize").floatValue = PointSize;   // ここだけ float
        so.FindProperty("m_fontAssetCreationEditorSettings.padding").intValue = Padding;
        so.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false;   // 静的なので消されては困る
        so.ApplyModifiedPropertiesWithoutUndo();

        asset.ClearFontAssetData(true);
        asset.TryAddCharacters(chars, out string missing);

        // 静的にすると otf への参照が外れる(ビルドに積まれなくなる)
        asset.atlasPopulationMode = AtlasPopulationMode.Static;
        so.Update();
        var source = so.FindProperty("m_SourceFontFile");
        if (source.objectReferenceValue != null)
        {
            source.objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssetIfDirty(asset);
        Debug.Log($"[StaticFontBaker] {asset.name}: {asset.characterTable.Count} 字 / 絵 {asset.atlasTextures.Length} 枚 / {PointSize}pt" +
                  (string.IsNullOrEmpty(missing) ? "" : $" / otf に無い字: {missing}"));
    }

    private static FaceInfo Scaled(FaceInfo f, int pointSize)
    {
        float k = (float)pointSize / f.pointSize;
        f.pointSize = pointSize;
        f.lineHeight *= k;
        f.ascentLine *= k;
        f.capLine *= k;
        f.meanLine *= k;
        f.baseline *= k;
        f.descentLine *= k;
        f.superscriptOffset *= k;
        f.subscriptOffset *= k;
        f.underlineOffset *= k;
        f.underlineThickness *= k;
        f.strikethroughOffset *= k;
        f.strikethroughThickness *= k;
        f.tabWidth *= k;
        return f;   // superscriptSize / subscriptSize は比なのでそのまま
    }

    /// <summary>ビルドの前: 焼いていない文字が使われていないか、otf への参照が残っていないかを見る(止めはしない)</summary>
    public void OnPreprocessBuild(BuildReport report) => Check();

    [MenuItem("CardDepth/Web/字体の焼き漏れを確かめる")]
    public static void Check()
    {
        string chars = CollectCharacters();
        foreach (var path in new[] { RegularPath, BoldPath })
        {
            var asset = AssetDatabase.LoadAssetAtPath<FontAsset>(path);
            if (asset == null) { continue; }
            var lacking = chars.Where(c => !char.IsWhiteSpace(c) && !asset.HasCharacter(c)).Distinct().ToArray();
            if (lacking.Length > 0)
            {
                Debug.LogWarning($"[StaticFontBaker] {asset.name} に焼いていない字が {lacking.Length} 字ある: {new string(lacking)}\n" +
                                 "メニュー「CardDepth/Web/字体を使う文字だけで焼き直す」で焼き直すこと(このままだと表示されない)");
            }
            if (new SerializedObject(asset).FindProperty("m_SourceFontFile").objectReferenceValue != null)
            {
                Debug.LogWarning($"[StaticFontBaker] {asset.name} が otf を参照している(動的のまま)。otf がビルドに積まれる");
            }
        }
    }

    // ---- 文字を集める ----

    private static string CollectCharacters()
    {
        var set = new SortedSet<char>();
        for (char c = (char)0x20; c <= (char)0x7e; c++) { set.Add(c); }
        foreach (char c in Extra) { set.Add(c); }

        var core = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.carddepth.battlelogic");
        var csRoots = new List<string> { Path.GetFullPath("Assets/Scripts") };
        if (core != null) { csRoots.Add(Path.Combine(core.resolvedPath, "Runtime")); }
        foreach (var root in csRoots)
        {
            foreach (var file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                if (file.Replace('\\', '/').Contains("/Editor/")) { continue; }
                AddNonAscii(set, CsLiterals(File.ReadAllText(file)));
            }
        }
        foreach (var file in Directory.GetFiles("Assets/UI", "*.uxml", SearchOption.AllDirectories))
        {
            AddNonAscii(set, Regex.Replace(File.ReadAllText(file), "<!--[\\s\\S]*?-->", ""));
        }
        var yaml = Directory.GetFiles("Assets/Settings", "*.asset", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles("Assets/Scenes", "*.unity", SearchOption.AllDirectories));
        foreach (var file in yaml)
        {
            // YAML は日本語を \uXXXX で書くことがあるので戻してから数える
            AddNonAscii(set, Regex.Replace(File.ReadAllText(file), "\\\\u([0-9a-fA-F]{4})",
                m => ((char)System.Convert.ToInt32(m.Groups[1].Value, 16)).ToString()));
        }
        return new string(set.ToArray());
    }

    private static void AddNonAscii(SortedSet<char> set, string s)
    {
        foreach (char c in s)
        {
            if (c > 0x7e && !char.IsSurrogate(c) && !char.IsControl(c) && c != '�') { set.Add(c); }
        }
    }

    /// <summary>C# のソースから文字列・文字リテラルの中身だけを取り出す(コメントは飛ばす)。厳密な字句解析ではない</summary>
    private static string CsLiterals(string src)
    {
        var sb = new StringBuilder();
        int i = 0, n = src.Length;
        while (i < n)
        {
            char c = src[i], d = i + 1 < n ? src[i + 1] : '\0';
            if (c == '/' && d == '/') { while (i < n && src[i] != '\n') { i++; } continue; }
            if (c == '/' && d == '*') { i = src.IndexOf("*/", i + 2, System.StringComparison.Ordinal); if (i < 0) { break; } i += 2; continue; }
            if (c == '\'')
            {
                i++;
                while (i < n && src[i] != '\'' && src[i] != '\n') { if (src[i] == '\\') { i++; } if (i < n) { sb.Append(src[i]); } i++; }
                i++; continue;
            }
            if (c == '"')
            {
                bool verbatim = false;
                for (int j = i - 1; j >= 0 && (src[j] == '@' || src[j] == '$'); j--) { if (src[j] == '@') { verbatim = true; } }
                i++;
                while (i < n)
                {
                    if (verbatim)
                    {
                        if (src[i] == '"') { if (i + 1 < n && src[i + 1] == '"') { i += 2; continue; } break; }
                    }
                    else
                    {
                        if (src[i] == '\\') { if (i + 1 < n) { sb.Append(src[i + 1]); } i += 2; continue; }
                        if (src[i] == '"' || src[i] == '\n') { break; }
                    }
                    sb.Append(src[i]); i++;
                }
                i++; continue;
            }
            i++;
        }
        return sb.ToString();
    }
}
