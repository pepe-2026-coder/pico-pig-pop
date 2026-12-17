#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using ByteDance.PICO.IconConfigurator.Editor;
using UnityEditor;
using UnityEngine;

namespace PachinkoVR.EditorTools {
public static class PigLauncher {
    // Run explicitly to regenerate the Android library, launcher manifests and signed distance maps.
    [MenuItem("Pachinko/Export PICO launcher artwork")]
    public static void Export(){
        var store=new IconConfiguratorStateStore();
        var config=store.LoadOrCreateConfigAsset();
        config.LastMode=IconConfiguratorMode.Manual;
        var importer=new IconConfiguratorImportService();
        var ids=new[]{"bg","fg2","fg3"};
        for(int i=0;i<ids.Length;i++){
            string path=Path.GetFullPath("Launcher/icon_"+ids[i]+".png");
            var layer=importer.ImportLayer(path,(IconLayerKind)i);
            config.Manual.SetLayerAt(i,layer);
        }
        config.Localizations=new List<LocalizationEntry>{
            new LocalizationEntry{LocaleCode="en-US",AppName="Pig Pop!",IsDefault=true},
            new LocalizationEntry{LocaleCode="zh-CN",AppName="弹猪猪",CanRemove=true}
        };
        store.Save();
        var apply=new IconApplyService(new IconConfiguratorValidator(),new IconCompositePreviewService(),
            new List<IIconExportAdapter>{
                new LayeredIconExportAdapter(),new AndroidAppNameExportAdapter(),new AndroidManifestExportAdapter()
            });
        apply.Apply(config,store.GetConfigGuid());
        // PICO exports the Unity theme. The Android player in this Tuanjie project ships its own.
        foreach(var name in new[]{"AndroidManifest.xml","launcherManifest.xml"}){
            string file="Assets/Plugins/Android/"+name;
            File.WriteAllText(file,File.ReadAllText(file).Replace("@style/UnityThemeSelector","@style/TuanjieThemeSelector"));
            AssetDatabase.ImportAsset(file);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("PIG icon exported: 3 layers");
    }
    public static void Build(){
        Export();
        PachinkoBuild.BuildAndroidApk();
    }
}
}
#endif
