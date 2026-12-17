#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PachinkoVR.EditorTools
{
    public static class PachinkoBuild
    {
        const string ScenePath = "Assets/Scenes/SampleScene.unity";
        const string BuildDir = "Build";
        const string ExePath = BuildDir + "/PachinkoTest.exe";

        static void ConfigureAndroidToolsReflection()
        {
            try
            {
                var assembly = System.Reflection.Assembly.Load("UnityEditor.Android.Extensions");
                var type = assembly.GetType("UnityEditor.Android.AndroidExternalToolsSettings");
                if (type == null)
                {
                    Debug.LogWarning("PACHINKO_ANDROID_TOOLS_TYPE_NOT_FOUND");
                    return;
                }

                var flags = System.Reflection.BindingFlags.Public |
                            System.Reflection.BindingFlags.NonPublic |
                            System.Reflection.BindingFlags.Static;
                foreach (var p in type.GetProperties(flags))
                {
                    if (p.Name.ToLowerInvariant().Contains("sdk")) p.SetValue(null, "C:\\AndroidSdk");
                    if (p.Name.ToLowerInvariant().Contains("ndk")) p.SetValue(null, "C:\\AndroidSdk\\ndk\\23.1.7779620");
                    if (p.Name.ToLowerInvariant().Contains("jdk") || p.Name.ToLowerInvariant().Contains("java"))
                        p.SetValue(null, "C:\\Program Files\\Microsoft\\jdk-17.0.21.103-hotspot");
                }
                Debug.Log("PACHINKO_ANDROID_TOOLS_APPLIED");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("PACHINKO_ANDROID_TOOLS_REFLECTION_FAILED: " + e.Message);
            }
        }

        [MenuItem("Pachinko/Build Android APK")]
        public static void BuildAndroidApk()
        {
            Directory.CreateDirectory(BuildDir);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            // Keep all Android tool paths ASCII; the project itself is built from
            // an ASCII staging folder because Android tools reject CJK paths.
            EditorPrefs.SetString("AndroidSdkRoot", "C:\\AndroidSdk");
            EditorPrefs.SetString("AndroidNdkRoot", "C:\\AndroidSdk\\ndk\\23.1.7779620");
            EditorPrefs.SetString("JdkPath", "C:\\Program Files\\Microsoft\\jdk-17.0.21.103-hotspot");
            ConfigureAndroidToolsReflection();

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            Checks.Run();
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = BuildDir + "/Pachinko.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("PACHINKO_ANDROID_RESULT=" + report.summary.result +
                      " errors=" + report.summary.totalErrors +
                      " size=" + report.summary.totalSize);
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        [MenuItem("Pachinko/Build Windows Test")]
        public static void BuildWindowsTest()
        {
            Directory.CreateDirectory(BuildDir);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ExePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("PACHINKO_BUILD_RESULT=" + report.summary.result +
                      " errors=" + report.summary.totalErrors +
                      " size=" + report.summary.totalSize);

            if (report.summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
            EditorApplication.Exit(0);
        }
    }
}
#endif

