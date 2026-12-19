using UnityEngine;
#if !PIG_STEAMVR
using ByteDance.PICO.XR;
#endif
using PachinkoVR.Core;

namespace PachinkoVR {
// Hand cosmetics only consume a pose. Pinch, grip and menu hit tests stay in Hand.Read.
public abstract class HandView {
    public readonly Transform root;
    readonly Renderer[] originals;
    readonly bool[] hidden;
    protected bool equipped;
    protected HandView(string name,Transform space,Renderer[] originalRenderers){
        originals=originalRenderers??System.Array.Empty<Renderer>();
        hidden=new bool[originals.Length];
        root=new GameObject(name).transform;
        root.SetParent(space,false);
        root.gameObject.SetActive(false);
    }
    public static HandView Create(Good skin,ShopArt art,Transform space,Renderer[] originals=null){
        if(skin==Good.Hoof)return new HoofView(art,space,originals);
        return new FingerView(skin,art,space,originals);
    }
#if !PIG_STEAMVR
    public abstract void Track(HandJointLocations frame,bool left);
#endif
    public abstract void Display(bool left,float pinch);
    public void Equip(bool on){
        if(on==equipped)return;
        equipped=on;
        if(!on)Hide();
        for(int i=0;i<originals.Length;i++){
            var r=originals[i];
            if(!r)continue;
            if(on)hidden[i]=r.forceRenderingOff;
            r.forceRenderingOff=on||hidden[i];
        }
    }
    public void Hide(){
        if(root&&root.gameObject.activeSelf)root.gameObject.SetActive(false);
    }
}

public sealed class FingerView : HandView {
    // Joint IDs match PICO's wrist, then thumb, index, middle, ring and little finger.
    // A link ends at the next joint, so tips have no outbound bone.
    readonly Transform[] links=new Transform[26];
    readonly Vector3[] points=new Vector3[26];
    readonly Transform origin;
    const int wrist=1;
    static readonly int[] first={2,6,11,16,21};
    static readonly float[] girth={1,1,1,.94f,.84f};

    public FingerView(Good skin,ShopArt art,Transform space,Renderer[] originals=null)
        :base(skin.ToString(),space,originals){
        var mesh=art.HandModel(skin,root);
        foreach(var b in mesh.bones){
            if(b.name=="Carpus")origin=b;
            else if(b.name.StartsWith("Joint"))links[int.Parse(b.name.Substring(5))]=b;
        }
        if(!origin||!links[wrist])throw new System.InvalidOperationException("Missing hand rig "+skin);
        // All bones are siblings, with the tracking origin placed at the wrist.
        mesh.rootBone=origin;
        mesh.localBounds=new Bounds(Vector3.zero,Vector3.one*.55f);
        mesh.updateWhenOffscreen=false;
    }
#if !PIG_STEAMVR
    public override void Track(HandJointLocations frame,bool left){
        if(!equipped)return;
        var sample=frame.jointLocations;
        for(int i=wrist;i<points.Length;i++)points[i]=sample[i].pose.Position.ToVector3();
        Pose(left);
    }
#endif
    void Pose(bool left){
        Vector3 at=points[wrist],index=points[7],little=points[22];
        Vector3 across=little-index,up=(index+little)*.5f-at;
        Vector3 back=Vector3.Cross(up,across)*(left?-1:1);
        if(!(back.sqrMagnitude>.0000001f&&across.sqrMagnitude<.0225f&&up.sqrMagnitude<.04f)){
            Hide();return;
        }
        float size=Mathf.Clamp(across.magnitude/.058f,.76f,1.28f);
        var basis=Quaternion.LookRotation(back,up);
        origin.localPosition=at;
        var palm=links[wrist];
        palm.SetLocalPositionAndRotation(Vector3.zero,basis);
        palm.localScale=new Vector3(size,Mathf.Clamp(up.magnitude/.079f,.71f,1.35f),size);
        Vector3 right=basis*Vector3.right,normal=basis*Vector3.forward;
        for(int f=0;f<first.Length;f++){
            int start=first[f],tip=start+(f==0?3:4);
            float width=girth[f]*size;
            Vector3 side=f==0?basis*new Vector3(.65f,left?.75f:-.75f,0):right;
            for(int i=start;i<tip;i++){
                if(!links[i])continue; // the red glove covers the four metacarpals with one palm
                Vector3 delta=points[i+1]-points[i];
                float length=delta.magnitude;
                if(!(length>.002f&&length<.105f)){Hide();return;}
                Vector3 front=Vector3.Cross(side,delta);
                if(front.sqrMagnitude<.0000001f)front=Vector3.Cross(normal,delta);
                var turn=Quaternion.LookRotation(front,delta);
                links[i].SetLocalPositionAndRotation(points[i]-at,turn);
                links[i].localScale=new Vector3(width,length/.04f,width);
                side=turn*Vector3.right;
            }
        }
        if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
    }

    // Shop pose and tests go through exactly the same bone placement as live tracking.
    public override void Display(bool left,float pinch){
        Equip(true);
        Vector3 P(float x,float y,float z)=>new Vector3(left?x:-x,y,z)*.001f;
        Vector3 Blend(Vector3 p,Vector3 q)=>Vector3.Lerp(p,q,pinch);
        points[wrist]=Vector3.zero;
        points[2]=P(-20,17,-3);
        points[3]=Blend(P(-43,45,-9),P(-34,44,-21));
        points[4]=Blend(P(-59,68,-14),P(-41,69,-37));
        points[5]=Blend(P(-71,92,-20),P(-35,101,-54));
        for(int f=1;f<5;f++){
            float x=(f-2.5f)*19.4f;
            points[first[f]]=P(x*.63f,22,0);
        }
        points[7]=P(-29,81,0);
        points[8]=Blend(P(-36,120,-3),P(-33,115,-19));
        points[9]=Blend(P(-39,142,-7),P(-34,117,-43));
        points[10]=Blend(P(-41,162,-13),P(-35,103,-56));
        points[12]=P(-9,86,1);points[13]=P(-11,128,-2);points[14]=P(-11,154,-7);points[15]=P(-11,175,-14);
        points[17]=P(11,82,0);points[18]=P(15,121,-5);points[19]=P(17,145,-13);points[20]=P(19,164,-25);
        points[22]=P(29,74,-2);points[23]=P(37,105,-8);points[24]=P(42,122,-15);points[25]=P(47,137,-26);
        Pose(left);
    }
#if UNITY_EDITOR && !PIG_STEAMVR
    public Vector3 End(HandJoint tip)=>links[(int)tip-1].TransformPoint(Vector3.up*.04f);
    public void LoseTracking(){points[10]=points[9];Pose(true);}
#endif
}

public partial class PachinkoPrototype {
    void DressHands(){
        ReleaseHands();
        if(game.HandSkin==Good.Original)return;
        foreach(var hand in hands){
#if PIG_STEAMVR
            hand.view=HandView.Create(game.HandSkin,art,hand.wrist);
#else
            if(hand.padMode){hand.view=HandView.Create(game.HandSkin,art,hand.wrist);continue;}
            if(!hand.source||!hand.source.Basemesh)continue;
            if(hand.originals==null)hand.originals=hand.source.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            hand.view=HandView.Create(game.HandSkin,art,hand.source.Basemesh.parent,hand.originals);
            hand.view.Equip(true);
            if(hand.valid)hand.view.Track(hand.joints,hand.source.handType==HandType.HandLeft);
#endif
        }
    }
    void ReleaseHands(){
        foreach(var hand in hands){
            if(hand.view==null)continue;
            hand.view.Equip(false);
            if(hand.view.root&&Application.isPlaying)Destroy(hand.view.root.gameObject);
            hand.view=null;
        }
    }
}
}
