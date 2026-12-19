using UnityEngine;
#if !PIG_STEAMVR
using ByteDance.PICO.XR;
#endif
using PachinkoVR.Core;

namespace PachinkoVR {
// All coordinates are in the tracking space shared with Hand.Read. None of
// the cosmetic pieces has a collider, a ray interactor or an input component.
public sealed class HoofView : HandView {
    readonly Transform palm;
    readonly Transform[] toes=new Transform[4],joints=new Transform[4];
    public HoofView(ShopArt art,Transform space,Renderer[] originalRenderers=null)
        :base("Piglet hoof",space,originalRenderers){
        palm=art.Model("HoofPalm",root);
        for(int i=0;i<4;i++){
            joints[i]=art.Model("HoofJoint",root);
            toes[i]=art.Model("HoofTip",root);
        }
    }
    // Keep the end of the 40 mm toe cap exactly on the measured fingertip.
    // A stable side vector avoids flipping the cap when a finger curls 90 degrees.
    static void Link(Transform part,Vector3 from,Vector3 to,Vector3 right,float width){
        Vector3 dir=to-from;
        Vector3 front=Vector3.Cross(right,dir);
        if(front.sqrMagnitude<.0000001f)front=Vector3.Cross(Vector3.forward,dir);
        if(front.sqrMagnitude<.0000001f)front=Vector3.Cross(Vector3.up,dir);
        part.SetLocalPositionAndRotation(from,Quaternion.LookRotation(front,dir));
        part.localScale=new Vector3(width,dir.magnitude/.04f,width);
    }
    public struct Digit {
        public Vector3 start,bend,end;
        public Digit(Vector3 start,Vector3 bend,Vector3 end){
            this.start=start;this.bend=bend;this.end=end;
        }
        public bool Reliable{
            get{
                float a=(start-bend).sqrMagnitude,b=(bend-end).sqrMagnitude;
                return a>.000025f&&b>.000025f&&a<.01f&&b<.01f;
            }
        }
    }
    void Finger(int n,Digit d,Vector3 side,float w,bool mirror){
        Link(joints[n],d.start,d.bend,side,w);
        Link(toes[n],d.bend,d.end,side,w);
        if(mirror){
            var axis=new Vector3(-1,1,1);
            joints[n].localScale=Vector3.Scale(joints[n].localScale,axis);
            toes[n].localScale=Vector3.Scale(toes[n].localScale,axis);
        }
    }
    public void Pose(bool left,Vector3 wrist,Vector3 index,Vector3 little,Digit first,Digit outer,Digit thumb){
        Vector3 across=little-index;
        Vector3 axis=(index+little)*.5f-wrist;
        Vector3 back=Vector3.Cross(axis,across)*(left?-1:1);
        if(!equipped||!first.Reliable||!outer.Reliable||!thumb.Reliable||
            !(back.sqrMagnitude>.0000001f&&axis.sqrMagnitude<.04f&&across.sqrMagnitude<.0225f)){
            Hide();return;
        }
        float size=Mathf.Clamp(across.magnitude/.058f,.76f,1.28f);
        var basis=Quaternion.LookRotation(back,axis);
        palm.SetLocalPositionAndRotation(wrist,basis);
        palm.localScale=new Vector3(size,Mathf.Clamp(axis.magnitude/.079f,.71f,1.35f),size);
        var right=basis*Vector3.right;
        float sign=left?1:-1;
        // Keep the two main claws together on a spread hand. The pointer
        // remains on the measured index tip and the outside claw follows the curl.
        float excess=Vector3.Dot(outer.end-first.end,right)*sign-.031f*size;
        if(excess>0)outer.end-=right*(sign*excess*.88f);
        first.bend=Vector3.Lerp(first.bend,first.start,.14f);
        outer.bend=Vector3.Lerp(outer.bend,outer.start,.14f);
        float open=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.030f,.083f,(first.end-thumb.end).magnitude));
        Finger(0,first,right,size*Mathf.Lerp(.73f,.96f,open),!left);
        Finger(1,outer,right,size*.97f,left);
        // Short paired dewclaws on the underside. Only the radial dewclaw
        // reaches forward with the thumb when the player pinches.
        Vector3 Local(float x,float y,float z)=>wrist+basis*new Vector3(x*sign,y,z)*(size*.001f);
        Digit Spur(int s)=>new Digit(Local(16*s,23,-9),Local(25*s,49,-17),Local(30*s,74,-26));
        var rest=Spur(-1);
        thumb.start=Vector3.Lerp(thumb.start,rest.start,open);
        thumb.bend=Vector3.Lerp(thumb.bend,rest.bend,open);
        thumb.end=Vector3.Lerp(thumb.end,rest.end,open);
        Finger(2,thumb,basis*new Vector3(.83f,sign*.52f,0),size*.51f,!left);
        Finger(3,Spur(1),right,size*.51f,left);
        if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
    }
#if !PIG_STEAMVR
    public override void Track(HandJointLocations frame,bool left){
        if(!equipped)return;
        var samples=frame.jointLocations;
        Vector3 At(HandJoint joint)=>samples[(int)joint].pose.Position.ToVector3();
        var index=At(HandJoint.JointIndexProximal);
        var little=At(HandJoint.JointLittleProximal);
        Vector3 Group(HandJoint middle,HandJoint ring,HandJoint pinky)=>
            At(middle)*.32f+At(ring)*.51f+At(pinky)*.17f;
        var first=new Digit(Vector3.Lerp(index,little,.15f),At(HandJoint.JointIndexIntermediate),At(HandJoint.JointIndexTip));
        var outer=new Digit(Vector3.Lerp(index,little,.81f),
            Group(HandJoint.JointMiddleIntermediate,HandJoint.JointRingIntermediate,HandJoint.JointLittleIntermediate),
            Group(HandJoint.JointMiddleTip,HandJoint.JointRingTip,HandJoint.JointLittleTip));
        var thumb=new Digit(At(HandJoint.JointThumbProximal),At(HandJoint.JointThumbDistal),At(HandJoint.JointThumbTip));
        Pose(left,At(HandJoint.JointWrist),index,little,first,outer,thumb);
    }

#endif
    // Display the actual articulated pieces on the shop turntable.
    public override void Display(bool left,float pinch){
        Equip(true);
        float x=left?1:-1;
        Vector3 P(float a,float b,float c)=>new Vector3(a*x,b,c)*.001f;
        Pose(left,P(0,0,0),P(-29,82,0),P(29,76,0),
            new Digit(P(-20,80,0),Vector3.Lerp(P(-18,116,-3),P(-24,110,-14),pinch),Vector3.Lerp(P(-14,155,-10),P(-32,105,-52),pinch)),
            new Digit(P(18,77,0),P(18,115,-2),P(14,153,-13)),
            new Digit(P(-33,35,-7),Vector3.Lerp(P(-51,61,-11),P(-44,65,-33),pinch),Vector3.Lerp(P(-57,92,-22),P(-33,95,-52),pinch)));
    }
#if UNITY_EDITOR
    public Vector3 Contact(int digit)=>toes[digit].TransformPoint(Vector3.up*.04f);
#endif
}
}
