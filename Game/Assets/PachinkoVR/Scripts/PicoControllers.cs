#if !PIG_STEAMVR
using ByteDance.PICO.XR;
using UnityEngine;
using UnityEngine.XR;

namespace PachinkoVR {
public partial class PachinkoPrototype {
    bool usingPads;
    partial class Hand {
        public bool padMode;
        bool left,pendingRelease=true,shopHeld;
        public bool shopEdge;
        readonly PadLatch latch=new PadLatch();
        InputDevice device;
        PadView wand;
        public Transform wrist=>wand.Wrist;
        public Ray ray;
        public bool menuEdge=>valid&&latch.Toggle;
        public void InitPad(bool isLeft,Transform parent){
            left=isLeft;
            wand=new PadView(left,parent);
        }
        public void ResetPad(){
            pendingRelease=true;
            shopEdge=shopHeld=false;
            latch.Reset();
            wand?.Hide();
        }
        public void DisposePad()=>wand?.Dispose();
        public void Pulse(float amount,float duration){
            if(padMode&&valid&&device.isValid)device.SendHapticImpulse(0,amount,duration);
        }
        public void ShowRay(float distance,bool hover)=>wand.Aim(ray,distance,hover);
        public void ReadPad(Transform space){
            var next=InputDevices.GetDeviceAtXRNode(left?XRNode.LeftHand:XRNode.RightHand);
            if(!next.Equals(device)){Reset();device=next;}
            if(!device.isValid||!device.TryGetFeatureValue(CommonUsages.isTracked,out bool tracked)||!tracked||
               !device.TryGetFeatureValue(CommonUsages.devicePosition,out var pos)||
               !device.TryGetFeatureValue(CommonUsages.deviceRotation,out var rot)||
               Quaternion.Dot(rot,rot)<.5f||!device.TryGetFeatureValue(CommonUsages.trigger,out float amount)){
                Reset();return;
            }
            device.TryGetFeatureValue(CommonUsages.grip,out float grip);
            device.TryGetFeatureValue(CommonUsages.gripButton,out bool held);
            device.TryGetFeatureValue(CommonUsages.primaryButton,out bool primary);
            device.TryGetFeatureValue(CommonUsages.secondaryButton,out bool secondary);
            if(held)grip=1;
            palm=space.TransformPoint(pos);
            var world=space.rotation*rot;
            ray=new Ray(palm,world*Vector3.forward);
            tip=ray.GetPoint(.055f);
            if(pendingRelease&&!secondary&&!primary&&amount<.30f&&grip<.35f)pendingRelease=false;
            latch.Sample(amount,grip,primary);
            shopEdge=!pendingRelease&&secondary&&!shopHeld;
            shopHeld=secondary;
            edge=latch.Edge;valid=true;fist=latch.Grip;
            wand.Pose(palm,world,ray,amount,view==null);
            view?.Display(left,amount);
        }
    }
    bool ControllerMode(){
#if UNITY_ANDROID && !UNITY_EDITOR
        var input=PXR_HandTracking.GetActiveInputDevice();
        bool pads=input==ActiveInputDevice.ControllerActive;
        if(pads!=usingPads){
            Cancel();ReleasePrize();grabbed=false;locked=true;gripTime=dwell=linger=0;
            wallet.gameObject.SetActive(false);
            panelTouch.Reset();panelAim.Clear();cabinetAim.Clear();palmAim.Clear();palmPress.Reset();
            menuReleased=false;ClearGuideInput();
            foreach(var hand in hands){hand.Reset();hand.padMode=pads;}
            usingPads=pads;DressHands();
        }
#endif
        return usingPads;
    }
}
}
#endif
