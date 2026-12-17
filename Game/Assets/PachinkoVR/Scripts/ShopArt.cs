using System.Collections.Generic;
using UnityEngine;
using PachinkoVR.Core;

namespace PachinkoVR {
public sealed class ShopArt {
    readonly Shader shader=Resources.Load<Shader>("Gift");
    readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
    readonly Dictionary<Renderer,Material> original=new Dictionary<Renderer,Material>();
    readonly Dictionary<Renderer,Material> holiday=new Dictionary<Renderer,Material>();
    readonly Dictionary<Renderer,Material> pirate=new Dictionary<Renderer,Material>();
    Transform baseStand,cabinet;
    readonly Dictionary<Good,HandView> displays=new Dictionary<Good,HandView>();
    internal HandView HandDisplay(Good skin)=>displays[skin];
    internal SkinnedMeshRenderer HandModel(Good skin,Transform parent){
        var asset=Resources.Load<GameObject>("Gifts/Hand"+skin);
        var obj=Object.Instantiate(asset,parent,false);
        var mesh=obj.GetComponentInChildren<SkinnedMeshRenderer>(true);
        mesh.sharedMaterial=Paint(skin.ToString(),skin==Good.SantaGlove?12:13,Color.white);
        mesh.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return mesh;
    }
    internal PirateRig Crew{get;private set;}
    Renderer playBall;
    Material defaultBall;
    Transform snow,skin;
    readonly Dictionary<Good,Transform> sculptures=new Dictionary<Good,Transform>();
    static bool Sculpted(Good id)=>id==Good.Skull||id==Good.Snowball||id==Good.Honey||id==Good.Melon||id==Good.Sun||id==Good.Peppermint;
    Transform Sculpture(Good id,Transform parent){
        var obj=Model("Marble"+id,parent);
        obj.GetComponentInChildren<MeshRenderer>().sharedMaterial=Ball(id);
        return obj;
    }

    Material Paint(string id,int mode,Color color,Texture image=null){
        if(materials.TryGetValue(id,out var existing))return existing;
        var mat=new Material(shader){name=id,color=color};
        mat.SetFloat("_Mode",mode);
        if(image)mat.mainTexture=image;
        materials.Add(id,mat);
        return mat;
    }
    internal const string AtlasPath="Gifts/Shop";
    public Material Atlas()=>Paint("Atlas",0,Color.white,Resources.Load<Texture2D>(AtlasPath));
    // UI layers are already in painter's order within the same mesh. Depth-test
    // them against the scene but never against each other on a tilted VR panel.
    public Material PanelInk(){
        var mat=Paint("Panel ink",0,Color.white,Atlas().mainTexture);
        mat.SetInt("_WriteDepth",0);
        mat.renderQueue=(int)UnityEngine.Rendering.RenderQueue.AlphaTest+1;
        return mat;
    }
    public void Dispose(){
        foreach(var m in materials.Values) {
            if(Application.isPlaying)Object.Destroy(m);else Object.DestroyImmediate(m);
        }
    }
    Material Ball(Good id)=>Paint(id.ToString(),id==Good.Skull?11:id==Good.Snowball?10:id>=Good.Melon?(int)id-1:(int)id+2,Color.white);
    public Transform Model(string id,Transform parent){
        var obj=Object.Instantiate(Resources.Load<GameObject>("Gifts/"+id),parent,false).transform;
        var vinyl=Paint("Vinyl",1,Color.white);
        foreach(var r in obj.GetComponentsInChildren<MeshRenderer>(true))r.sharedMaterial=vinyl;
        return obj;
    }
    // The reference frame never follows a moving handle, a lamp or a game ball.
    Material CabinetMaterial(string name,bool ship){
        if(name=="SidePrint_0")name="SidePrint";
        switch(name){
            case "Current":case "Dashboard":case "SidePrint":case "GrabHint":case "Hull":
                if(ship)name="Pirate"+name;
                return Paint(name,2,Color.white,Resources.Load<Texture2D>("Gifts/"+name));
        }
        string hex;
        switch(name){
            case "Cabinet_fc3971":case "PanelSkin":case "ConsoleBack":
            case "Playfield_fc3971":hex=ship?"#984326":"#DA2544";break;
            case "Cabinet_ff764d":case "BinFloor":case "BinFront":case "Bracket":case "Bracket_0":
            case "Playfield_7723af":case "Cabinet_7723af":case "RailGrip":case "Plinth_7723af":
            case "LiftColumn_7723af":case "Bezel":hex=ship?"#123C59":"#08745F";break;
            case "Cabinet_321052":case "Playfield_321052":case "Plinth_321052":case "LiftColumn_321052":hex=ship?"#2E1727":"#073239";break;
            case "Cabinet_ffdf38":case "Playfield_ffdf38":hex=ship?"#FFAC25":"#FFC35B";break;
            case "Cabinet_50fff1":case "Playfield_50fff1":hex=ship?"#44D7CB":"#FFF3D9";break;
            default:return null;
        }
        ColorUtility.TryParseHtmlString(hex,out var tint);
        return Paint(hex,6,tint);
    }
    public void Bind(Transform stand,Transform upper,Transform ball){
        baseStand=stand;cabinet=upper;
        playBall=ball.GetComponent<MeshRenderer>();
        defaultBall=playBall.sharedMaterial;
        foreach(var r in stand.GetComponentsInChildren<MeshRenderer>(true)){
            var mat=CabinetMaterial(r.name,false);
            if(!mat)continue;
            original[r]=r.sharedMaterial;
            holiday[r]=mat;pirate[r]=CabinetMaterial(r.name,true);
        }
        snow=Model("Snowcap",upper);
        snow.gameObject.SetActive(false);
    }
    public void Apply(Good ball,Good machine){
        // Only a cosmetic child changes. The base transform and round Table sensor
        // continue to determine every rotation, bounce and pocket result.
        if(skin)skin.gameObject.SetActive(false);
        playBall.enabled=!Sculpted(ball);
        if(playBall.enabled)playBall.sharedMaterial=ball==Good.Original?defaultBall:Ball(ball);
        else{
            if(!sculptures.TryGetValue(ball,out skin))sculptures.Add(ball,skin=Sculpture(ball,playBall.transform));
            skin.gameObject.SetActive(true);
        }
        bool xmas=machine==Good.Noel,ship=machine==Good.Pirate;
        snow.gameObject.SetActive(xmas);
        if(ship&&Crew==null)Crew=new PirateRig(this,baseStand,cabinet);
        Crew?.Show(ship);
        foreach(var pair in ship?pirate:xmas?holiday:original)pair.Key.sharedMaterial=pair.Value;
    }
    // Let the grin settle towards the player at rest. Once launched, only the
    // ordinary rolling transform on the 11 mm ball drives it.
    public void FaceSkull(Vector3 eye,float dt){
        if(!skin||!skin.gameObject.activeSelf)return;
        Vector3 view=eye-skin.position;
        if(view.sqrMagnitude<.0001f)return;
        var wanted=Quaternion.LookRotation(view,Vector3.up);
        skin.rotation=Quaternion.Slerp(skin.rotation,wanted,1-Mathf.Exp(-12*dt));
    }
    // The miniature cabinet has no gameplay scripts.
    public Transform Preview(Good item,Transform parent){
        var pivot=new GameObject(item.ToString()).transform;
        pivot.SetParent(parent,false);
        if(System.Array.IndexOf(PachinkoSession.Shelves[(int)Shelf.Hands],item)>=0){
            var glove=HandView.Create(item,this,pivot);
            displays[item]=glove;
            glove.Display(true,0);
            glove.root.localPosition=Vector3.down*(item==Good.Hoof?.056f:.069f);
        }else if(item==Good.Noel||item==Good.Pirate){
            var model=Object.Instantiate(Resources.Load<GameObject>("Models/PachinkoV2"),pivot,false).transform;
            foreach(var r in model.GetComponentsInChildren<MeshRenderer>(true)){
                switch(r.name){
                    case "Wallet":case "Refill":case "Exchange":case "CollectExchange":
                    case "WalletHint":case "LowBalance":case "Glass":case "RewardBall":
                        r.enabled=false;break;
                    default:
                        var mat=CabinetMaterial(r.name,item==Good.Pirate);
                        if(mat)r.sharedMaterial=mat;
                        break;
                }
            }
            if(item==Good.Pirate)new PirateRig(this,model,model);
            else Model("Snowcap",model);
            model.localPosition=Vector3.down*.743f;
        }else if(PachinkoSession.IsPrize(item)){
            var obj=Model(item.ToString(),pivot);
            obj.localPosition=Vector3.down*Height(item)*.5f;
        }else if(Sculpted(item)){
            var model=Sculpture(item,pivot);
            model.localScale=Vector3.one/.022f;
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
            case Good.SantaGlove:case Good.Skeleton:return .214f;
            case Good.Hoof:return .206f;
            case Good.Pirate:return 1.62f;
            case Good.Noel:return 1.51f;
            default:return 1;
        }
    }
    public static float Extent(Good item)=>item==Good.Cocoa?.136f:item==Good.Train?.172f:Height(item);
}
}
