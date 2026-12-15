#if UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the game for the browser and packs it as a zip that itch.io accepts
/// (index.html at the root of the zip). Output: Builds/WebGL and Builds/TrickalTCG-WebGL-[version].zip
/// </summary>
public static class WebGLReleaseBuilder
{
    private const string OutputFolder = "Builds/WebGL";

    [MenuItem("Tools/Build/WebGL for itch.io")]
    public static void BuildForItch()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
        {
            EditorUtility.DisplayDialog("WebGL build", "No scenes are enabled in Build Settings.", "OK");
            return;
        }
        if (scenes.Any(path => path.EndsWith("CardTest.unity")))
        {
            EditorUtility.DisplayDialog("WebGL build", "Remove the CardTest scene from Build Settings first (it is editor-only).", "OK");
            return;
        }

        // itch.io cannot send compression headers: gzip + decompression fallback works everywhere.
        var previousCompression = PlayerSettings.WebGL.compressionFormat;
        bool previousFallback = PlayerSettings.WebGL.decompressionFallback;
        int previousWidth = PlayerSettings.defaultWebScreenWidth;
        int previousHeight = PlayerSettings.defaultWebScreenHeight;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.defaultWebScreenWidth = 1280; // the UI is laid out for 16:9
        PlayerSettings.defaultWebScreenHeight = 720;

        try
        {
            if (Directory.Exists(OutputFolder))
                Directory.Delete(OutputFolder, true);

            BuildReport report = BuildPipeline.BuildPlayer(
                new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = OutputFolder,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None,
                }
            );
            if (report.summary.result != BuildResult.Succeeded)
            {
                EditorUtility.DisplayDialog("WebGL build", $"Build {report.summary.result}. See the Console for errors.", "OK");
                return;
            }

            string zipPath = $"Builds/TrickalTCG-WebGL-{SafeVersion(PlayerSettings.bundleVersion)}.zip";
            Zip(OutputFolder, zipPath);
            long megabytes = new FileInfo(zipPath).Length / (1024 * 1024);
            EditorUtility.RevealInFinder(zipPath);
            EditorUtility.DisplayDialog(
                "WebGL build",
                $"Done: {zipPath} ({megabytes} MB).\nUpload it to itch.io as an HTML game. See Design/Release/itch-io.md.",
                "OK"
            );
        }
        finally
        {
            PlayerSettings.WebGL.compressionFormat = previousCompression;
            PlayerSettings.WebGL.decompressionFallback = previousFallback;
            PlayerSettings.defaultWebScreenWidth = previousWidth;
            PlayerSettings.defaultWebScreenHeight = previousHeight;
        }
    }

    private static string SafeVersion(string version)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            version = version.Replace(c, '-');
        return string.IsNullOrWhiteSpace(version) ? "build" : version;
    }

    // index.html must sit at the root of the zip for itch.io.
    private static void Zip(string folder, string zipPath)
    {
        if (File.Exists(zipPath))
            File.Delete(zipPath);
        string root = Path.GetFullPath(folder);
        using (var stream = new FileStream(zipPath, FileMode.Create))
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            foreach (string file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
            {
                string entryName = file.Substring(root.Length + 1).Replace('\\', '/');
                ZipArchiveEntry entry = archive.CreateEntry(entryName, System.IO.Compression.CompressionLevel.Optimal);
                using (Stream input = File.OpenRead(file))
                using (Stream output = entry.Open())
                    input.CopyTo(output);
            }
        }
    }
}
#endif
