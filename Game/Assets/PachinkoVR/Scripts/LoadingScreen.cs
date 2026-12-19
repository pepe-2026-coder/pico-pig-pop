using UnityEngine;

namespace PachinkoVR {
// A camera-relative plane gives both eyes a common focal distance while tracking settles.
public sealed class LoadingScreen : System.IDisposable {
    readonly GameObject panel;
    readonly Material ink;

    public LoadingScreen(Transform head){
        ink=new Material(Resources.Load<Shader>("LoadingOverlay")){
#if PIG_STEAMVR
            mainTexture=SteamLanguage.Texture("Loading")
#else
            mainTexture=Resources.Load<Texture2D>("Loading")
#endif
        };
        panel=GameObject.CreatePrimitive(PrimitiveType.Quad);
        panel.name="Pig Pop loading";
        var collider=panel.GetComponent<Collider>();
        collider.enabled=false;
        Release(collider);
        panel.transform.SetParent(head,false);
        panel.transform.localPosition=Vector3.forward*1.5f;
        panel.transform.localScale=Vector3.one*6;
        var renderer=panel.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=ink;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.allowOcclusionWhenDynamic=false;
    }

#if PIG_STEAMVR
    public void Waiting()=>ink.mainTexture=SteamLanguage.Texture("Waiting");
#endif
    public void Fade(float progress){
        ink.SetFloat("_Fade",progress);
    }
    static void Release(Object obj){
        if(Application.isPlaying)Object.Destroy(obj);else Object.DestroyImmediate(obj);
    }
    public void Dispose(){
        Release(panel);
        Release(ink);
    }
}
}
