using System.Collections.Generic;
using UnityEngine;
using PachinkoVR.Core;

namespace PachinkoVR {
public sealed class ShopArt {
    readonly Shader shader=Resources.Load<Shader>("Gift");
    readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
    readonly Dictionary<Renderer,Material> original=new Dictionary<Renderer,Material>();
    readonly Dictionary<Renderer,Material> holiday=new Dictionary<Renderer,Material>();
    Renderer playBall;
    Material defaultBall;
    Transform snow;

    Material Paint(string id,int mode,Color color,Texture image=null){
        if(materials.TryGetValue(id,out var existing))return existing;
        var mat=new Material(shader){name=id,color=color};
        mat.SetFloat("_Mode",mode);
        if(image)mat.mainTexture=image;
        materials.Add(id,mat);
        return mat;
    }
    public Material Atlas()=>Paint("Atlas",0,Color.white,Resources.Load<Texture2D>("Gifts/Shop"));
    public void Dispose(){
        foreach(var m in materials.Values) {
            if(Application.isPlaying)Object.Destroy(m);else Object.DestroyImmediate(m);
        }
    }
    Material Ball(Good id)=>Paint(id.ToString(),id>=Good.Melon?(int)id-1:(int)id+2,Color.white);
    public Transform Model(string id,Transform parent){
        var obj=Object.Instantiate(Resources.Load<GameObject>("Gifts/"+id),parent,false).transform;
        var vinyl=Paint("Vinyl",1,Color.white);
        foreach(var r in obj.GetComponentsInChildren<MeshRenderer>())r.sharedMaterial=vinyl;
        return obj;
    }
    // The reference frame never follows a moving handle, a lamp or a game ball.
    Material WinterMaterial(string name){
        if(name=="SidePrint_0")name="SidePrint";
        switch(name){
            case "Current":case "Dashboard":case "SidePrint":case "GrabHint":case "Hull":
                return Paint(name,2,Color.white,Resources.Load<Texture2D>("Gifts/"+name));
        }
        string hex;
        switch(name){
            case "Cabinet_fc3971":case "PanelSkin":case "ConsoleBack":
            case "Playfield_fc3971":hex="#DA2544";break;
            case "Cabinet_ff764d":case "BinFloor":case "BinFront":case "Bracket":case "Bracket_0":
            case "Playfield_7723af":case "Cabinet_7723af":case "RailGrip":case "Plinth_7723af":
            case "LiftColumn_7723af":case "Bezel":hex="#08745F";break;
            case "Cabinet_321052":case "Playfield_321052":case "Plinth_321052":case "LiftColumn_321052":hex="#073239";break;
            case "Cabinet_ffdf38":case "Playfield_ffdf38":hex="#FFC35B";break;
            case "Cabinet_50fff1":case "Playfield_50fff1":hex="#FFF3D9";break;
            default:return null;
        }
        ColorUtility.TryParseHtmlString(hex,out var tint);
        return Paint(hex,6,tint);
    }
    public void Bind(Transform stand,Transform upper,Transform ball){
        playBall=ball.GetComponent<MeshRenderer>();
        defaultBall=playBall.sharedMaterial;
        foreach(var r in stand.GetComponentsInChildren<MeshRenderer>(true)){
            var mat=WinterMaterial(r.name);
            if(!mat)continue;
            original[r]=r.sharedMaterial;
            holiday[r]=mat;
        }
        snow=Model("Snowcap",upper);
        snow.gameObject.SetActive(false);
    }
    public void Apply(Good ball,Good machine){
        playBall.sharedMaterial=ball==Good.Original?defaultBall:Ball(ball);
        bool xmas=machine==Good.Noel;
        if(snow.gameObject.activeSelf==xmas)return;
        snow.gameObject.SetActive(xmas);
        foreach(var pair in xmas?holiday:original)pair.Key.sharedMaterial=pair.Value;
    }
    // Previews use static meshes only. The miniature cabinet has no gameplay scripts.
    public Transform Preview(Good item,Transform parent){
        var pivot=new GameObject(item.ToString()).transform;
        pivot.SetParent(parent,false);
        if(item==Good.Noel){
            var model=Object.Instantiate(Resources.Load<GameObject>("Models/PachinkoV2"),pivot,false).transform;
            foreach(var r in model.GetComponentsInChildren<MeshRenderer>(true)){
                switch(r.name){
                    case "Wallet":case "Refill":case "Exchange":case "CollectExchange":
                    case "WalletHint":case "LowBalance":case "Glass":case "RewardBall":
                        r.enabled=false;break;
                    default:
                        var mat=WinterMaterial(r.name);
                        if(mat)r.sharedMaterial=mat;
                        break;
                }
            }
            Model("Snowcap",model);
            model.localPosition=Vector3.down*.743f;
        }else if(PachinkoSession.IsPrize(item)){
            var obj=Model(item.ToString(),pivot);
            obj.localPosition=Vector3.down*Height(item)*.5f;
        }else{
            var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.transform.SetParent(pivot,false);
            sphere.GetComponent<Collider>().enabled=false;
            sphere.GetComponent<Renderer>().sharedMaterial=Ball(item);
        }
        return pivot;
    }
    public static float Height(Good item){
        switch(item){
            case Good.Cocoa:return .092f;
            case Good.Comet:return .151f;
            case Good.Bunny:return .166f;
            case Good.Robot:return .131f;
            case Good.Penguin:return .155f;
            case Good.Orbit:return .137f;
            case Good.Gumball:return .144f;
            case Good.Train:return .112f;
            case Good.CrownPig:return .161f;
            case Good.Noel:return 1.51f;
            default:return 1;
        }
    }
    public static float Extent(Good item)=>item==Good.Cocoa?.136f:item==Good.Train?.172f:Height(item);
}
}
