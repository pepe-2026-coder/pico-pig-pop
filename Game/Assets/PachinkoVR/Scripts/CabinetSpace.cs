using System.Collections.Generic;
#if !PIG_STEAMVR
using ByteDance.PICO.XR;
#endif
using PachinkoVR.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace PachinkoVR {
// One world-locked, visual-only mesh. The initial floor pose also anchors placed prizes.
public sealed class CabinetSpace {
    readonly Camera camera;
    readonly MeshFilter filter;
    readonly MeshRenderer renderer;
    readonly Dictionary<Good,Mesh> meshes=new Dictionary<Good,Mesh>();
    Material paint;

    public CabinetSpace(Transform room,Camera camera){
        this.camera=camera;
        var obj=new GameObject("Cabinet space");
        obj.transform.SetParent(room,false);
        obj.transform.localRotation=Quaternion.Euler(0,180,0);
        filter=obj.AddComponent<MeshFilter>();
        renderer=obj.AddComponent<MeshRenderer>();
        renderer.enabled=false;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }

    bool Load(Good skin){
        if(!paint){
            var shader=Resources.Load<Shader>("CabinetSpace");
            if(!shader||!shader.isSupported)return false;
            renderer.sharedMaterial=paint=new Material(shader);
        }
        if(!meshes.TryGetValue(skin,out var mesh)){
            var model=Resources.Load<GameObject>("Space"+skin);
            var source=model?model.GetComponentInChildren<MeshFilter>(true):null;
            if(!source||!source.sharedMesh)return false;
            // The GLB generator bakes every transform into a single mesh in metres.
            meshes.Add(skin,mesh=source.sharedMesh);
        }
        filter.sharedMesh=mesh;
        return true;
    }

    public bool Apply(bool mixedReality,Good skin){
#if PIG_STEAMVR
        mixedReality=false;
        if(!Load(skin))throw new System.InvalidOperationException("Missing immersive space "+skin);
#else
        if(!mixedReality&&!Load(skin)){
            Debug.LogWarning("PIG missing cabinet space for "+skin+", restoring MR");
            mixedReality=true;
        }
#endif
        renderer.enabled=!mixedReality;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.06f,.04f,.13f,mixedReality?0:1);
#if UNITY_ANDROID && !UNITY_EDITOR
        PXR_Manager.EnableVideoSeeThrough=mixedReality;
#endif
        return mixedReality;
    }

    public void Dispose(){
        if(paint){
            if(Application.isPlaying)Object.Destroy(paint);else Object.DestroyImmediate(paint);
        }
    }
}
}
