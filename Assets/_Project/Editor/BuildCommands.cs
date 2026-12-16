#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace UF.Editor
{
    /// <summary>
    /// Command-line and menu entry points for repeatable Android builds. The build is always
    /// produced from the bootstrap scene and writes a development APK into Builds/Android.
    /// </summary>
    public static class BuildCommands
    {
        private const string BuildDirectory = "Builds/Android";
        private const string ApkFileName = "UltimateFootball.apk";
        private const string MainScenePath = "Assets/_Project/Scenes/Main.unity";

        [MenuItem("UF/Build/Android APK (Development)")]
        public static void BuildAndroid()
        {
            ProjectSetup.Run();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                {
                    throw new InvalidOperationException("Could not switch the active build target to Android.");
                }
            }

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.OpenGLES3
            });
            PlayerSettings.SetMobileMTRendering(NamedBuildTarget.Android, false);

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outputDirectory = Path.Combine(projectRoot, BuildDirectory);
            Directory.CreateDirectory(outputDirectory);

            string apkPath = Path.Combine(outputDirectory, ApkFileName);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException("Android build failed: " + report.summary.result);
            }

            Debug.Log("Ultimate Football Android APK built: " + apkPath);
        }
    }
}
#endif
