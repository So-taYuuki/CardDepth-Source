using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// WebGL と Windows 64bit の公開用ビルドを CLI / メニューから実行する。
/// ビルド前に <see cref="StaticFontBaker.Bake"/> で静的フォントを焼き直す。
/// </summary>
public static class ReleaseBuildMenu
{
    private const long MaxSingleFileBytes = 50L * 1024 * 1024;

    [MenuItem("CardDepth/Release/Build WebGL")]
    public static void BuildWebGL()
    {
        const string outputDir = "Builds/WebGL";
        if (Directory.Exists(outputDir))
        {
            Directory.Delete(outputDir, true);
        }

        var report = RunBuild(BuildTarget.WebGL, outputDir);
        LogDirectoryFiles("Builds/WebGL/Build");
        LogDirectoryFiles(outputDir, recursive: true, summaryOnly: true);
        Debug.Log($"[ReleaseBuildMenu] WebGL build succeeded: {report.summary.totalSize} bytes");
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

        var report = RunBuild(BuildTarget.StandaloneWindows64, exePath);
        LogDirectoryFiles(outputDir, recursive: true);
        Debug.Log($"[ReleaseBuildMenu] Windows build succeeded: {report.summary.totalSize} bytes");
    }

    private static BuildReport RunBuild(BuildTarget target, string locationPathName)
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
            options = BuildOptions.None,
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

        foreach (var f in files)
        {
            string rel = Path.GetRelativePath(dir, f.FullName);
            double mb = f.Length / (1024.0 * 1024.0);
            if (f.Length > MaxSingleFileBytes)
            {
                Debug.LogError($"[ReleaseBuildMenu] OVER 50MB LIMIT: {rel} = {mb:F2} MB ({f.Length} bytes)");
            }
            else
            {
                Debug.Log($"[ReleaseBuildMenu]   {rel}: {mb:F2} MB ({f.Length} bytes)");
            }
        }
    }
}
