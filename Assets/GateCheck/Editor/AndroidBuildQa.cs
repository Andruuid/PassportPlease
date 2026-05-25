#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GateCheck.Editor
{
    public static class AndroidBuildQa
    {
        private const string DefaultBuildPath = "Build/Android/GateCheck-0.1.0-dev.apk";

        public static void ConfigureAndroidSettings()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            PlayerSettings.companyName = "Codex";
            PlayerSettings.productName = "GateCheck";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.codex.gatecheck");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
            PlayerSettings.Android.optimizedFramePacing = false;

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.development = true;
            EditorUserBuildSettings.allowDebugging = true;
            ConfigureExternalTools();

            Debug.Log("GateCheck Android settings configured for portrait development APK.");
        }

        public static void BuildDevelopmentApk()
        {
            ConfigureAndroidSettings();

            string buildPath = GetCommandLineValue("-gateCheckAndroidBuildPath") ?? DefaultBuildPath;
            buildPath = Path.GetFullPath(buildPath);
            string buildDirectory = Path.GetDirectoryName(buildPath);
            if (!string.IsNullOrEmpty(buildDirectory))
            {
                Directory.CreateDirectory(buildDirectory);
            }

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("No enabled scenes are configured in EditorBuildSettings.");
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = buildPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development | BuildOptions.AllowDebugging
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.LogFormat(
                "GateCheck Android build {0}: {1} bytes, {2:0.0}s, output {3}",
                summary.result,
                summary.totalSize,
                summary.totalTime.TotalSeconds,
                buildPath);

            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException("Android build failed with result: " + summary.result);
            }
        }

        private static string GetCommandLineValue(string key)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int index = 0; index < args.Length - 1; index++)
            {
                if (string.Equals(args[index], key, StringComparison.OrdinalIgnoreCase))
                {
                    return args[index + 1];
                }
            }

            return null;
        }

        private static void ConfigureExternalTools()
        {
            SetToolPath(
                "Android SDK",
                "-gateCheckAndroidSdk",
                new[] { "ANDROID_SDK_ROOT", "ANDROID_HOME" },
                value => AndroidExternalToolsSettings.sdkRootPath = value);

            SetToolPath(
                "Android NDK",
                "-gateCheckAndroidNdk",
                new[] { "ANDROID_NDK_HOME", "ANDROID_NDK_ROOT" },
                value => AndroidExternalToolsSettings.ndkRootPath = value);

            SetToolPath(
                "JDK",
                "-gateCheckJdk",
                new[] { "JAVA_HOME" },
                value => AndroidExternalToolsSettings.jdkRootPath = value);

            Debug.LogFormat(
                "GateCheck Android external tools: SDK={0}, NDK={1}, JDK={2}",
                AndroidExternalToolsSettings.sdkRootPath,
                AndroidExternalToolsSettings.ndkRootPath,
                AndroidExternalToolsSettings.jdkRootPath);
        }

        private static void SetToolPath(string label, string argumentName, string[] environmentNames, Action<string> apply)
        {
            string path = GetCommandLineValue(argumentName);
            if (string.IsNullOrWhiteSpace(path))
            {
                path = environmentNames
                    .Select(Environment.GetEnvironmentVariable)
                    .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            path = Path.GetFullPath(path);
            if (!Directory.Exists(path))
            {
                throw new DirectoryNotFoundException(label + " path does not exist: " + path);
            }

            apply(path);
        }
    }
}
#endif
