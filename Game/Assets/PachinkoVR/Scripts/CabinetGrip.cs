using UnityEngine;
namespace PachinkoVR {
public partial class PachinkoPrototype {

    Transform stand,column;
    Vector3 handPivot,handLine,basePosition;
    Quaternion baseRotation;
    float lostSince=-1,baseLift,gripTime;
    const float MinLift=-.06f,MaxLift=.42f;

    void SetupStand(){
        var rig=head.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();
        float floor=rig&&rig.Origin?rig.Origin.transform.position.y:0;
        var forward=Vector3.ProjectOnPlane(head.forward,Vector3.up);
        if(forward.sqrMagnitude<.001f)forward=Vector3.Cross(head.right,Vector3.up);
        forward.Normalize();
        stand=new GameObject("Grounded machine").transform;
        Vector3 place=head.position+forward*.82f;
        place.y=floor;
        stand.SetPositionAndRotation(place,Quaternion.LookRotation(-forward,Vector3.up));
        var shoe=Node("Plinth");
        column=Node("LiftColumn");
        root.SetParent(stand,false);
        shoe.SetParent(stand,false);column.SetParent(stand,false);
        float defaultLift=Mathf.Clamp(head.position.y-floor-1.24f,MinLift,MaxLift);
        SetLift(PlayerPrefs.GetFloat("pig.lift",defaultLift));
        Debug.Log($"PIG stand origin={(rig?rig.CurrentTrackingOriginMode.ToString():"missing")} floor={stand.position.y:F3} lift={root.localPosition.y:F3} up={stand.up}");
    }
    void SetLift(float amount){
        float h=Mathf.Clamp(amount,MinLift,MaxLift);
        root.localPosition=Vector3.up*h;
        column.localScale=new Vector3(1,1+h/.105f,1);
    }
    // The hands define yaw and a horizontal pivot only. Height is a separate linear joint.
    public static Pose FloorPose(Pose start,Vector3 pivot,Vector3 begin,Vector3 center,Vector3 current){
        begin.y=0;current.y=0;
        var yaw=Quaternion.AngleAxis(Vector3.SignedAngle(begin,current,Vector3.up),Vector3.up);
        var pos=center+yaw*(start.position-pivot);
        pos.y=start.position.y;
        return new Pose(pos,yaw*start.rotation);
    }
    bool AtHandle(Hand h){
        if(!h.valid)return false;
        // Preserve direct contact with the start cap and the projecting plunger.
        Vector3 tip=root.InverseTransformPoint(h.tip);
        if((tip-targets[1]).sqrMagnitude<.0025f||(tip-targets[2]).sqrMagnitude<.0049f)return false;
        var local=root.InverseTransformPoint(h.palm);
        return Mathf.Abs(local.x)>.265f&&Mathf.Abs(local.x)<.435f&&
            Mathf.Abs(local.y-.76f)<.112f&&Mathf.Abs(local.z-.301f)<.145f;
    }
    public static bool SideZone(Vector3 p){
        return Mathf.Abs(p.x)>.122f&&Mathf.Abs(p.x)<.54f&&p.y>.39f&&p.y<1.19f&&p.z>-.46f&&p.z<.69f;
    }
#if PIG_STEAMVR
    static bool Holding(Hand h)=>h.valid&&h.fist;
#else
    static bool Holding(Hand h){return h.valid&&((!h.padMode&&h.down)||h.fist);}
#endif
    void CapturePose(Vector3 center,Vector3 line){
        handPivot=center;handLine=line;
        basePosition=stand.position;baseRotation=stand.rotation;
        baseLift=root.localPosition.y;
    }
    bool MoveCabinet(Hand a,Hand b){
        leftLit=rightLit=false;
        if(locked){
            locked=Holding(a)||Holding(b);
            return locked;
        }
        var center=(a.palm+b.palm)*.5f;
        var line=Vector3.ProjectOnPlane(b.palm-a.palm,Vector3.up);
        bool held=Holding(a)&&Holding(b)&&line.sqrMagnitude>.0225f;
        if(!grabbed){
            var l=root.InverseTransformPoint(a.palm);
            var r=root.InverseTransformPoint(b.palm);
            bool nearA=a.valid&&SideZone(l),nearB=b.valid&&SideZone(r);
            leftLit=(nearA&&l.x>0&&AtHandle(a))||(nearB&&r.x>0&&AtHandle(b));
            rightLit=(nearA&&l.x<0&&AtHandle(a))||(nearB&&r.x<0&&AtHandle(b));
            // Only a deliberate bilateral hold on the two actual handles starts movement.
            if(!held||!leftLit||!rightLit||owner!=null||wallet.gameObject.activeSelf){
                gripTime=0;return false;
            }
            gripTime+=Mathf.Min(.022f,Time.unscaledDeltaTime);
            if(gripTime<.115f)return true;
            gripTime=0;
            Cancel();
            grabbed=true;lostSince=-1;refillLit=false;
            wallet.gameObject.SetActive(false);dwell=linger=0;
            CapturePose(center,line);
            sound.Channel();
            Debug.Log("PIG two-hand grip");
        }
        leftLit=rightLit=true;
        if(!held){
            if(lostSince<0)lostSince=Time.unscaledTime;
            if(Time.unscaledTime-lostSince>.11f){
                grabbed=false;locked=true;leftLit=rightLit=false;
                PlayerPrefs.SetFloat("pig.lift",root.localPosition.y);
                PlayerPrefs.Save();
                Debug.Log($"PIG placed base={stand.position.ToString("F3")} lift={root.localPosition.y:F3} angles={stand.eulerAngles.ToString("F2")}");
            }
            return true;
        }
        if(lostSince>=0){
            lostSince=-1;
            CapturePose(center,line);
        }
        var pose=FloorPose(new Pose(basePosition,baseRotation),handPivot,handLine,center,line);
        float follow=1-Mathf.Exp(-Time.unscaledDeltaTime*23);
        stand.SetPositionAndRotation(Vector3.Lerp(stand.position,pose.position,follow),
            Quaternion.Slerp(stand.rotation,pose.rotation,follow));
        float travel=center.y-handPivot.y;
        float desired=baseLift+Mathf.Sign(travel)*Mathf.Max(0,Mathf.Abs(travel)-.009f);
        SetLift(Mathf.Lerp(root.localPosition.y,Mathf.Clamp(desired,MinLift,MaxLift),follow));
        return true;
    }
}
}
