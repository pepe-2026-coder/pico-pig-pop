#if UNITY_EDITOR
using System.Linq;
using ByteDance.PICO.XR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;

namespace PachinkoVR.EditorTools
{
    public static class PachinkoXRSetup
    {
        const string ScenePath = "Assets/Scenes/SampleScene.unity";
        const string GeneralSettingsPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";

        [MenuItem("Pachinko/Enable PICO XR Defines")]
        public static void EnablePicoDefines()
        {
            const string defines = "ENABLE_PICO_XR_SDK";
            PlayerSettings.SetScriptingDefineSymbolsForGroup(BuildTargetGroup.Standalone, defines);
            PlayerSettings.SetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android, defines);
            AssetDatabase.SaveAssets();
            Debug.Log("PACHINKO_PICO_DEFINES_SET");
        }

        [MenuItem("Pachinko/Configure PICO XR")]
        public static void ConfigurePicoXr()
        {
            var buildTargetSettings = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget")
                .Select(guid => AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(AssetDatabase.GUIDToAssetPath(guid)))
                .FirstOrDefault();

            if (buildTargetSettings == null)
            {
                buildTargetSettings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(buildTargetSettings, GeneralSettingsPath);
            }

            var generalSettings = buildTargetSettings.SettingsForBuildTarget(BuildTargetGroup.Android);
            if (generalSettings == null)
            {
                generalSettings = ScriptableObject.CreateInstance<XRGeneralSettings>();
                AssetDatabase.AddObjectToAsset(generalSettings, buildTargetSettings);
                buildTargetSettings.SetSettingsForBuildTarget(BuildTargetGroup.Android, generalSettings);

                var managerSettings = ScriptableObject.CreateInstance<XRManagerSettings>();
                AssetDatabase.AddObjectToAsset(managerSettings, buildTargetSettings);
                generalSettings.Manager = managerSettings;
            }

            if (generalSettings.Manager != null)
            {
                while (generalSettings.Manager.activeLoaders.Count > 0)
                {
                    var loaderName = generalSettings.Manager.activeLoaders[0].GetType().FullName;
                    XRPackageMetadataStore.RemoveLoader(generalSettings.Manager, loaderName, BuildTargetGroup.Android);
                }

                bool assigned = XRPackageMetadataStore.AssignLoader(
                    generalSettings.Manager, "ByteDance.PICO.XR.PXR_Loader", BuildTargetGroup.Android);
                if (!assigned)
                    assigned = XRPackageMetadataStore.AssignLoader(
                        generalSettings.Manager, nameof(PXR_Loader), BuildTargetGroup.Android);
                Debug.Log("PACHINKO_PICO_LOADER=" + assigned);
            }

            var settings = PXR_Settings.GetSettings();
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PXR_Settings>();
                AssetDatabase.CreateAsset(settings, "Assets/XR/PXR_Settings.asset");
                EditorBuildSettings.AddConfigObject("ByteDance.PICO.XR.Settings", settings, true);
            }
            settings.appMode = PXR_Settings.AppMode.XR;
            settings.stereoRenderingModeAndroid = PXR_Settings.StereoRenderingModeAndroid.Multiview;
            settings.systemDisplayFrequency = PXR_Settings.SystemDisplayFrequency.RefreshRate90;
            EditorUtility.SetDirty(settings);

            var project = PXR_ProjectSetting.GetProjectConfig();
            project.handTracking = true;
            project.adaptiveHand = true;
            project.highFrequencyHand = true;
            project.handTrackingSupportType = HandTrackingSupport.ControllersAndHands;
            project.isSpatialAdapter = false;
            PXR_ProjectSetting.SaveAssets();

            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.pachinkovr.game");

            EditorUtility.SetDirty(buildTargetSettings);
            EditorUtility.SetDirty(generalSettings);
            if (generalSettings.Manager != null) EditorUtility.SetDirty(generalSettings.Manager);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("PACHINKO_PICO_XR_CONFIGURED");
        }

        [MenuItem("Pachinko/Setup PICO Hand Tracking Scene")]
        public static void SetupHandTrackingScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            bool executed = EditorApplication.ExecuteMenuItem(
                "GameObject/PICO Building Blocks/PICO Hand/PICO Hand Tracking");
            Debug.Log("PACHINKO_PICO_HAND_BLOCK=" + executed);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
