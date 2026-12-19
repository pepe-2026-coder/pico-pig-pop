using UnityEngine;
#if !PIG_STEAMVR
using ByteDance.PICO.XR;
#endif
namespace PachinkoVR {
public partial class PachinkoPrototype {
    // All intervals use real seconds. A slow or stalled frame alone never confirms a gesture.
    sealed class PinchLatch {
        float closedFor,openFor;
        bool armed;
        public bool Down{get;private set;}
        public bool Releasing=>Down&&openFor>0;
        public bool Open=>armed&&!Down&&closedFor==0;
        public void Reset(){armed=Down=false;closedFor=openFor=0;}
        public bool Sample(float gap,float dt,bool confirmed=true){
            dt=Mathf.Min(.022f,dt);
            if(gap>=.035f){
                closedFor=0;
                openFor+=dt;
                if(openFor>=.026f)Down=false;
                if(openFor>=.062f)armed=true;
                return false;
            }
            openFor=0;
            if(!armed||Down)return false;
            closedFor=confirmed&&gap<=.0195f?closedFor+dt:0;
            if(closedFor<.042f)return false;
            Down=true;armed=false;closedFor=0;
            return true;
        }
    }
    sealed class SteadyTarget {
        int key=-1;
        float age;
        public void Clear(){key=-1;age=0;}
        public bool Sample(int id,float dt,float duration){
            if(id<0){Clear();return false;}
            if(key!=id){key=id;age=0;}
            age+=Mathf.Min(.022f,dt);
            return age>=duration;
        }
    }
    // A button must see a clear approach between touches. Moving sideways across a
    // surface or opening a second page underneath a finger cannot create another tap.
    sealed class TouchGate {
        readonly SteadyTarget contact=new SteadyTarget();
        float away;
        bool ready;
        public void Reset(){away=0;ready=false;contact.Clear();}
        public bool Sample(int target,bool clear,float dt,float duration=.078f){
            if(clear){
                away+=Mathf.Min(.022f,dt);
                if(away>=.06f)ready=true;
            }else away=0;
            if(!ready||!contact.Sample(target,dt,duration))return false;
            Reset();return true;
        }
    }
    partial class Hand {
#if !PIG_STEAMVR
        public PXR_Hand source;
        public Renderer[] originals;
        public HandJointLocations joints=new HandJointLocations();
        HandAimState aim;
        public static bool Tracked(HandLocationStatus status){
            const HandLocationStatus flags=HandLocationStatus.PositionValid|HandLocationStatus.PositionTracked;
            return (status&flags)==flags;
        }
#endif
        public HandView view;
        public bool edge,valid,fist,indexOut;
        public static bool Curl(float distance,float limit,float bend,bool holding){
            return distance<limit&&bend<(holding?.28f:-.08f);
        }
        public readonly PinchLatch pinch=new PinchLatch();
        public readonly TouchGate startButton=new TouchGate();
#if !PIG_STEAMVR
        public bool down=>padMode?latch.Down:pinch.Down;
        public bool pointing=>valid&&(padMode?!down&&!fist:indexOut&&pinch.Open);
#endif
        public static bool Extended(float distance,float width,bool wasExtended){
            return distance>Mathf.Clamp(width*1.28f,.073f,.091f)-(wasExtended?.009f:0);
        }
        public void Reset(){
            view?.Hide();
            ResetPad();
            valid=edge=fist=indexOut=false;pinch.Reset();startButton.Reset();
        }
        public Vector3 tip,palm,normal;
#if !PIG_STEAMVR
        public void Read(){
            valid=source && source.isActiveAndEnabled &&
                PXR_HandTracking.GetJointLocations(source.handType,ref joints) && joints.isActive!=0;
            edge=false;
            bool Seen(HandJoint j)=>Tracked(joints.jointLocations[(int)j].locationStatus);
            if(!valid||joints.jointLocations==null||joints.jointLocations.Length<26||
                !Seen(HandJoint.JointPalm)||!Seen(HandJoint.JointIndexTip)||!Seen(HandJoint.JointThumbTip)){
                Reset();return;
            }
            // The rendered skeleton is updated later, onBeforeRender, using bone rotations.
            // Use the current tracked positions for both pinch distance and palm direction.
            var space=source.Basemesh.parent;
            Vector3 Joint(HandJoint j)=>space.TransformPoint(joints.jointLocations[(int)j].pose.Position.ToVector3());
            tip=Joint(HandJoint.JointIndexTip);
            palm=Joint(HandJoint.JointPalm);
            Vector3 index=Joint(HandJoint.JointIndexProximal),little=Joint(HandJoint.JointLittleProximal);
            if((index-little).sqrMagnitude<.0001f){Reset();return;}
            normal=Vector3.Cross((index+little)*.5f-Joint(HandJoint.JointWrist),little-index).normalized;
            float width=Mathf.Clamp(Vector3.Distance(index,little),.044f,.073f);
            indexOut=Extended(Vector3.Distance(tip,palm),width,indexOut);
            // Relaxed fingers often sit near the palm. Require an actual fold of the
            // distal bone back toward the proximal one before counting a grip.
            float reach=width*(fist?1.28f:1.06f);
            bool Fold(HandJoint end){
                int id=(int)end;
                if(!Seen(end))return false;
                Vector3 last=Joint(end);
                Vector3 first=Joint((HandJoint)(id-2))-Joint((HandJoint)(id-3));
                Vector3 distal=last-Joint((HandJoint)(id-1));
                return Curl(Vector3.Distance(last,palm),reach,Vector3.Dot(first.normalized,distal.normalized),fist);
            }
            int curled=0;
            if(Fold(HandJoint.JointMiddleTip))curled++;
            if(Fold(HandJoint.JointRingTip))curled++;
            if(Fold(HandJoint.JointLittleTip))curled++;
            fist=curled>=2&&!indexOut;
            float gap=Vector3.Distance(tip,Joint(HandJoint.JointThumbTip));
            bool confirmed=true;
            if(gap<=.0195f&&!down&&PXR_HandTracking.GetAimState(source.handType,ref aim)&&
                (aim.aimStatus&HandAimStatus.AimComputed)!=0){
                confirmed=(aim.aimStatus&(HandAimStatus.AimIndexPinching|HandAimStatus.AimRayTouched))!=0
                    ||aim.touchStrengthRay>=.75f;
            }
            edge=pinch.Sample(gap,Time.unscaledDeltaTime,confirmed);
            view?.Track(joints,source.handType==HandType.HandLeft);
        }
#endif
    }
    readonly Hand[] hands={new Hand(),new Hand()};
    readonly Vector3[] targets={FeedRamp.Mouth,new Vector3(-.228f,.826f,.346f),
        new Vector3(-.267f,.734f,.516f),new Vector3(0,.564f,.43f)};
    Hand owner;
    int action=-1;
    float nextFeed,origin;
    bool grabbed,locked,eyes;

#if !PIG_STEAMVR
    void InitHands(){
        hands[0].InitPad(true,transform);hands[1].InitPad(false,transform);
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
        return BoardTarget(new Ray(head.position,dir));
    }
#endif
    int BoardTarget(Ray aim){
        var dir=aim.direction;
        if(TicketUnderGaze(aim))return 4;
        var ray=new Ray(root.InverseTransformPoint(aim.origin),root.InverseTransformDirection(dir));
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
            float dot=Vector3.Dot(dir,(root.TransformPoint(targets[i])-aim.origin).normalized);
            if(dot>best){hit=i;best=dot;}
        }
        return hit;
    }
    void Cancel(){owner=null;action=-1;pull=filteredPull=0;}
    void OnApplicationPause(bool paused){
        this.paused=paused;
        if(paused){
            foreach(var h in hands)h.Reset();
            gripTime=dwell=linger=0;
            panelTouch.Reset();panelAim.Clear();palmPress.Reset();palmAim.Clear();cabinetAim.Clear();
            if(wallet)wallet.gameObject.SetActive(false);
            ReleasePrize();SaveReef();PlayerPrefs.Save();Cancel();grabbed=false;locked=true;
        }
        else if(live&&menu.Visible)RecenterMenu();
    }
    readonly SteadyTarget cabinetAim=new SteadyTarget();
    void BlockBoard(){
        cabinetAim.Clear();
        foreach(var h in hands)h.startButton.Reset();
        Highlight(-1);
    }
    void Controls(){
#if PIG_STEAMVR
        PadControls();
#else
        if(ControllerMode()){PadControls();return;}
        var l=hands[0];var r=hands[1];
        l.Read();r.Read();
        int focus=Focus();
        if(MenuInput(l,r)||StoreInput(false)||GiftInput()||PrizeInput()||MoveCabinet(l,r)||WalletInput(l,r)){
            BlockBoard();return;
        }
        float dt=Time.unscaledDeltaTime;
        bool aimed=cabinetAim.Sample(focus,dt,.078f);
        Highlight(owner!=null?action:focus);
        foreach(var h in hands){
            if(!h.valid||AtHandle(h)||owner!=null){h.startButton.Reset();continue;}
            var pos=root.InverseTransformPoint(h.tip);
            var delta=FeedRamp.Panel(pos)-FeedRamp.Panel(targets[1]);
            float radius=delta.x*delta.x+delta.z*delta.z;
            bool contact=h.pointing&&radius<.028f*.028f&&delta.y<.004f&&delta.y>-.024f;
            bool clear=radius>.042f*.042f||delta.y>.018f||delta.y<-.045f;
            if(h.startButton.Sample(contact?1:-1,clear,dt,.054f)&&Time.time>=pressed)Press();
            if(!h.edge)continue;
            BeginAction(h,aimed?focus:-1);
        }
        ContinueAction();
        KeyboardTest();
#endif
    }
    void BeginAction(Hand h,int hit){
            var pos=root.InverseTransformPoint(h.tip);
            float best=.048f;
            for(int i=0;i<targets.Length;i++){
                float d=(targets[i]-pos).magnitude;
                if(d<best){best=d;hit=i;}
            }
            if(FeedRamp.Above(pos)&&pos.y<1.02f)hit=0;
            if(Mathf.Abs(pos.x)<.15f&&Mathf.Abs(pos.y-.46f)<.074f&&Mathf.Abs(pos.z-.49f)<.083f)hit=3;
            if(NearTicket(h.tip))hit=4;
            if(hit<0||(run!=null&&hit==0)||(hit==2&&!Ready))return;
            owner=h;action=hit;
            origin=root.InverseTransformPoint(h.palm).z;
            if(hit==1&&Time.time>=pressed)Press();
            if(hit==3)Claim();
            if(hit==4)CollectSlips();
    }
    void ContinueAction(){
        if(owner!=null){
            if(!owner.valid)Cancel();
            else if(!owner.down){if(action==2)Fire();Cancel();}
            else if(owner.pinch.Releasing)return; // Freeze the last pull and stop drops at first separation.
            else if(action==0 && Time.time>=nextFeed)Feed();
            else if(action==2 && Ready){
                float travel=root.InverseTransformPoint(owner.palm).z-origin;
                if(run==null)pull=Mathf.Clamp01(travel/.055f);
                else{
                    // More hand travel and a short low-pass filter ease fine aiming.
                    filteredPull=Mathf.Lerp(filteredPull,Mathf.Clamp01(travel/.095f),1-Mathf.Exp(-Time.deltaTime*34));
                    pull=filteredPull;
                }
            }
        }
    }
#if !PIG_STEAMVR
    void KeyboardTest(){
        if(Input.GetKeyDown(KeyCode.S))Press();
        if(Input.GetKey(KeyCode.E)&&Time.time>=nextFeed)Feed();
        if(Input.GetKeyDown(KeyCode.C))Claim();
        if(Input.GetKeyDown(KeyCode.T))CollectSlips();
        if(Input.GetKey(KeyCode.Space)&&Ready)pull=Mathf.Clamp01(pull+Time.deltaTime);
        if(Input.GetKeyUp(KeyCode.Space)){Fire();pull=0;}
    }
#endif
}
}
