using UnityEngine;
using ByteDance.PICO.XR;
namespace PachinkoVR {
public partial class PachinkoPrototype {
    class Hand {
        public PXR_Hand source;
        public HandJointLocations joints=new HandJointLocations();
        public bool down,edge,valid,touch,fist;
        public Vector3 tip,palm,normal;
        public void Read(){
            valid=source && source.isActiveAndEnabled &&
                PXR_HandTracking.GetJointLocations(source.handType,ref joints) && joints.isActive!=0;
            edge=false;
            if(!valid){down=touch=fist=false;return;}
            // The rendered skeleton is updated later, onBeforeRender, using bone rotations.
            // Use the current tracked positions for both pinch distance and palm direction.
            var space=source.Basemesh.parent;
            Vector3 Joint(HandJoint j)=>space.TransformPoint(joints.jointLocations[(int)j].pose.Position.ToVector3());
            tip=Joint(HandJoint.JointIndexTip);
            palm=Joint(HandJoint.JointPalm);
            Vector3 index=Joint(HandJoint.JointIndexProximal),little=Joint(HandJoint.JointLittleProximal);
            if((index-little).sqrMagnitude<.0001f){valid=down=touch=fist=false;return;}
            normal=Vector3.Cross((index+little)*.5f-Joint(HandJoint.JointWrist),little-index).normalized;
            float reach=Mathf.Clamp(Vector3.Distance(index,little),.044f,.073f)*(fist?1.33f:1.02f);
            int curled=0;
            if(Vector3.Distance(palm,Joint(HandJoint.JointMiddleTip))<reach)curled++;
            if(Vector3.Distance(palm,Joint(HandJoint.JointRingTip))<reach)curled++;
            if(Vector3.Distance(palm,Joint(HandJoint.JointLittleTip))<reach)curled++;
            fist=curled>=2;
            bool close=Vector3.Distance(tip,Joint(HandJoint.JointThumbTip))<(down?.036f:.022f);
            edge=close&&!down;
            down=close;
        }
    }
    readonly Hand[] hands={new Hand(),new Hand()};
    readonly Vector3[] targets={FeedRamp.Mouth,new Vector3(-.228f,.826f,.346f),
        new Vector3(-.267f,.734f,.516f),new Vector3(0,.564f,.43f)};
    Hand owner;
    int action=-1;
    float nextFeed,origin;
    bool grabbed,locked,eyes;

    void InitHands(){
        foreach(var h in FindObjectsOfType<PXR_Hand>()){
            hands[h.handType==HandType.HandLeft?0:1].source=h;
            foreach(var t in h.GetComponentsInChildren<Transform>(true))
                if(t.name=="DefaultRay"||t.name=="RayPose")
                    foreach(var renderer in t.GetComponentsInChildren<Renderer>(true)) renderer.forceRenderingOff=true;
        }
        Debug.Log($"CLUB hands={hands[0].source!=null}/{hands[1].source!=null}");
    }
    int Focus(){
        Vector3 dir=head.forward;
        eyes=false;
#if UNITY_ANDROID && !UNITY_EDITOR
        if(PXR_EyeTracking.GetEyeGazeStatus(out bool tracked) && tracked && PXR_EyeTracking.GetEyeGazeRotation(out var rot)){
            dir=(head.parent ? head.parent.rotation : Quaternion.identity)*rot*Vector3.forward;
            eyes=true;
        } else if(PXR_EyeTracking.GetCombineEyeGazeVector(out var eye) && eye.sqrMagnitude>1e-9f){
            dir=head.TransformDirection(eye.normalized);
            eyes=true;
        }
#endif
        gaze=dir;
        if(TicketUnderGaze(dir))return 4;
        var ray=new Ray(root.InverseTransformPoint(head.position),root.InverseTransformDirection(dir));
        float along=Vector3.Dot(ray.direction,FeedRamp.Normal);
        if(Mathf.Abs(along)>.001f){
            float t=(FeedRamp.Recess-FeedRamp.Panel(ray.origin).y)/along;
            if(t>0&&FeedRamp.Inside(FeedRamp.Panel(ray.GetPoint(t)),.008f))return 0;
        }
        if(Mathf.Abs(ray.direction.z)>.001f){
            float t=(.50f-ray.origin.z)/ray.direction.z;
            var pt=ray.GetPoint(t);
            if(t>0&&Mathf.Abs(pt.x)<.155f&&pt.y>.391f&&pt.y<.552f)return 3;
        }
        float best=.997f;
        int hit=-1;
        for(int i=0;i<targets.Length;i++){
            float dot=Vector3.Dot(dir,(root.TransformPoint(targets[i])-head.position).normalized);
            if(dot>best){hit=i;best=dot;}
        }
        return hit;
    }
    void Cancel(){owner=null;action=-1;pull=0;}
    void OnApplicationPause(bool paused){
        if(paused){ReleasePrize();PlayerPrefs.Save();Cancel();grabbed=false;locked=true;}
        else if(live&&menu.Visible)RecenterMenu();
    }
    void Controls(){
        var l=hands[0];var r=hands[1];
        l.Read();r.Read();
        int focus=Focus();
        if(MenuInput(l,r)||PrizeInput()){Highlight(-1);return;}
        if(MoveCabinet(l,r)){Highlight(-1);return;}
        if(WalletInput(l,r)){Highlight(-1);return;}
        Highlight(owner!=null?action:focus);
        foreach(var h in hands){
            if(!h.valid||AtHandle(h))continue;
            var pos=root.InverseTransformPoint(h.tip);
            var delta=FeedRamp.Panel(pos)-FeedRamp.Panel(targets[1]);
            bool contact=new Vector2(delta.x,delta.z).magnitude<.032f && delta.y<.004f && delta.y>-.024f;
            if(contact&&!h.touch&&owner==null)Press();
            h.touch=contact;
            if(!h.edge || owner!=null)continue;
            int hit=focus;
            float best=.063f;
            for(int i=0;i<targets.Length;i++){
                float d=(targets[i]-pos).magnitude;
                if(d<best){best=d;hit=i;}
            }
            if(FeedRamp.Above(pos)&&pos.y<1.18f)hit=0;
            if(Mathf.Abs(pos.x)<.15f&&Mathf.Abs(pos.y-.46f)<.074f&&Mathf.Abs(pos.z-.49f)<.083f)hit=3;
            if(NearTicket(h.tip))hit=4;
            if(hit<0)continue;
            owner=h;action=hit;
            origin=root.InverseTransformPoint(h.palm).z;
            if(hit==1&&!contact)Press();
            if(hit==3)Claim();
            if(hit==4)CollectSlips();
        }
        if(owner!=null){
            if(!owner.valid)Cancel();
            else if(!owner.down){if(action==2)Fire();Cancel();}
            else if(action==0 && Time.time>=nextFeed)Feed();
            else if(action==2 && Ready)pull=Mathf.Clamp01((root.InverseTransformPoint(owner.palm).z-origin)/.055f);
        }
        if(Input.GetKeyDown(KeyCode.S))Press();
        if(Input.GetKey(KeyCode.E)&&Time.time>=nextFeed)Feed();
        if(Input.GetKeyDown(KeyCode.C))Claim();
        if(Input.GetKeyDown(KeyCode.T))CollectSlips();
        if(Input.GetKey(KeyCode.Space)&&Ready)pull=Mathf.Clamp01(pull+Time.deltaTime);
        if(Input.GetKeyUp(KeyCode.Space)){Fire();pull=0;}
    }
}
}

