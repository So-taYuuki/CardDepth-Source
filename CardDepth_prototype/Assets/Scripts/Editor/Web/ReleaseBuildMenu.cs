using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// WebGL と Windows 64bit の公開用ビルドを CLI / メニューから実行する。
/// ビルド前に <see cref="StaticFontBaker.Bake"/> で静的フォントを焼き直し、
/// Windows 版は 1 ファイル 50MB 以下に収めるためテクスチャ最適化と LZ4HC 圧縮を行う。
/// </summary>
public static class ReleaseBuildMenu
{
    private const long MaxSingleFileBytes = 50L * 1024 * 1024;
    private const int WindowsTextureQuality = 75;

    [MenuItem("CardDepth/Release/Build WebGL")]
    public static void BuildWebGL()
    {
        const string outputDir = "Builds/WebGL";
        if (Directory.Exists(outputDir))
        {
            Directory.Delete(outputDir, true);
        }

        var report = RunBuild(BuildTarget.WebGL, outputDir, BuildOptions.None);
        LogDirectoryFiles("Builds/WebGL/Build");
        LogDirectoryFiles(outputDir, recursive: true, summaryOnly: true);
        Debug.Log($"[ReleaseBuildMenu] WebGL build succeeded: {report.summary.totalSize} bytes");
    }

    [MenuItem("CardDepth/Release/Optimize Windows Textures")]
    public static void OptimizeWindowsTextures()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/3D" });
        int updated = 0;
        int skipped = 0;

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) { continue; }

                var webgl = importer.GetPlatformTextureSettings("WebGL");
                int targetMaxSize = (webgl.overridden && webgl.maxTextureSize > 0 && webgl.maxTextureSize <= 1024)
                    ? webgl.maxTextureSize
                    : Math.Min(importer.maxTextureSize > 0 ? importer.maxTextureSize : 1024, 1024);

                bool targetCrunch = importer.textureType != TextureImporterType.NormalMap;
                var standalone = importer.GetPlatformTextureSettings("Standalone");

                bool alreadyMatches = standalone.overridden
                    && standalone.maxTextureSize == targetMaxSize
                    && standalone.textureCompression == TextureImporterCompression.Compressed
                    && standalone.crunchedCompression == targetCrunch
                    && standalone.compressionQuality == WindowsTextureQuality
                    && standalone.format == TextureImporterFormat.Automatic;

                if (alreadyMatches)
                {
                    skipped++;
                    continue;
                }

                standalone.name = "Standalone";
                standalone.overridden = true;
                standalone.maxTextureSize = targetMaxSize;
                standalone.textureCompression = TextureImporterCompression.Compressed;
                standalone.crunchedCompression = targetCrunch;
                standalone.compressionQuality = WindowsTextureQuality;
                standalone.format = TextureImporterFormat.Automatic;

                importer.SetPlatformTextureSettings(standalone);
                importer.SaveAndReimport();
                updated++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            AssetDatabase.SaveAssets();
        }

        Debug.Log($"[ReleaseBuildMenu] OptimizeWindowsTextures: updated={updated}, alreadyUpToDate={skipped}");
    }

    [MenuItem("CardDepth/Release/Build Windows 64-bit")]
    public static void BuildWindows()
    {
        const string outputDir = "Builds/CardDepth_YuukiSouta";
        const string exePath = outputDir + "/CardDepth_YuukiSouta.exe";
        if (Directory.Exists(outputDir))
        {
            Directory.Delete(outputDir, true);
        }
        Directory.CreateDirectory(outputDir);

        OptimizeWindowsTextures();

        var report = RunBuild(BuildTarget.StandaloneWindows64, exePath, BuildOptions.CompressWithLz4HC);

        foreach (string doNotShip in Directory.GetDirectories(outputDir, "*_DoNotShip"))
        {
            Directory.Delete(doNotShip, true);
            Debug.Log($"[ReleaseBuildMenu] Removed debug directory: {doNotShip}");
        }

        LogDirectoryFiles(outputDir, recursive: true);
        Debug.Log($"[ReleaseBuildMenu] Windows build succeeded: {report.summary.totalSize} bytes");
    }

    private static BuildReport RunBuild(BuildTarget target, string locationPathName, BuildOptions buildOptions)
    {
        StaticFontBaker.Bake();
        StaticFontBaker.Check();

        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            throw new InvalidOperationException("[ReleaseBuildMenu] EditorBuildSettings に有効なシーンがありません。");
        }

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = locationPathName,
            target = target,
            options = buildOptions,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"[ReleaseBuildMenu] {target} ビルド失敗: {report.summary.result} (errors={report.summary.totalErrors})");
        }

        return report;
    }

    private static void LogDirectoryFiles(string dir, bool recursive = false, bool summaryOnly = false)
    {
        if (!Directory.Exists(dir)) { return; }

        var option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        var files = Directory.GetFiles(dir, "*", option)
            .Select(p => new FileInfo(p))
            .OrderByDescending(f => f.Length)
            .ToList();

        long total = files.Sum(f => f.Length);
        Debug.Log($"[ReleaseBuildMenu] {dir}: {files.Count} files, total {total / (1024.0 * 1024.0):F2} MB ({total} bytes)");

        if (summaryOnly) { return; }

        long maxLen = files.Count > 0 ? files[0].Length : 0;
        int shown = 0;
        foreach (var f in files)
        {
            string rel = Path.GetRelativePath(dir, f.FullName);
            double mb = f.Length / (1024.0 * 1024.0);
            if (f.Length > MaxSingleFileBytes)
            {
                Debug.LogError($"[ReleaseBuildMenu] OVER 50MB LIMIT: {rel} = {mb:F2} MB ({f.Length} bytes)");
            }
            else if (shown < 15)
            {
                Debug.Log($"[ReleaseBuildMenu]   {rel}: {mb:F2} MB ({f.Length} bytes)");
                shown++;
            }
        }

        if (maxLen <= MaxSingleFileBytes)
        {
            Debug.Log($"[ReleaseBuildMenu] ALL FILES <= 50MB: OK (max = {maxLen / (1024.0 * 1024.0):F2} MB)");
        }
    }
}
