using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SmashPixel.Editor
{
    public static class MacPlayerBuilder
    {
        [MenuItem("SmashPixel/Build/macOS App")]
        public static void Build()
        {
            string output = Environment.GetEnvironmentVariable("SMASHPIXEL_BUILD_PATH");
            if (string.IsNullOrEmpty(output))
                output = Path.GetFullPath("Builds/macOS/SmashPixel.app");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            PlayerSettings.productName = "SmashPixel";
            PlayerSettings.companyName = "SmashPixel";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.smashpixel.game");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, 2);
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/MainMenu.unity" },
                locationPathName = output,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"macOS build failed: {report.summary.result}");
            Debug.Log($"SMASHPIXEL_MAC_READY: {output} ({report.summary.totalSize} bytes)");
        }
    }
}
