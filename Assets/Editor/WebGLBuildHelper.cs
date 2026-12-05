using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class WebGLBuildHelper
{
    private const string OutputFolder = "Builds/WebGL";
    private const string ZipOutputPath = "Builds/Midnight_Greenhouse_WebGL_itchio.zip";

    [MenuItem("Build/Build WebGL for itch.io")]
    public static void BuildWebGLForItchIO()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            string msg = "WebGL Build Support is not installed for Unity " + Application.unityVersion + ".";
            Debug.LogError(msg);
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("WebGL Build Support Missing", msg, "OK");
            }
            else
            {
                EditorApplication.Exit(1);
            }
            return;
        }

        // Configure itch.io-friendly WebGL Player Settings
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;

        string[] scenes = { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Scene.unity" };

        if (Directory.Exists(OutputFolder))
        {
            Directory.Delete(OutputFolder, true);
        }
        Directory.CreateDirectory(OutputFolder);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputFolder,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            if (File.Exists(ZipOutputPath))
            {
                File.Delete(ZipOutputPath);
            }
            ZipFile.CreateFromDirectory(OutputFolder, ZipOutputPath);
            Debug.Log($"WebGL build succeeded! Ready-to-upload itch.io zip created at: {Path.GetFullPath(ZipOutputPath)}");

            if (!Application.isBatchMode)
            {
                EditorUtility.RevealInFinder(ZipOutputPath);
            }
        }
        else
        {
            Debug.LogError($"WebGL build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
