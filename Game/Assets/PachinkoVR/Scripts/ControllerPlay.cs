using UnityEngine;
using Button=PachinkoVR.ShopMenu.Button;

namespace PachinkoVR {
public partial class PachinkoPrototype {
    // Never accept a held input on connect, session resume or tracking recovery.
    // A trigger has separate press and release thresholds so slow motion is stable.
    internal sealed class PadLatch {
        bool armed,menuHeld;
        public bool Down{get;private set;}
        public bool Edge{get;private set;}
        public bool Grip{get;private set;}
        public bool Toggle{get;private set;}
        public void Reset(){armed=menuHeld=Down=Edge=Grip=Toggle=false;}
        public void Sample(float trigger,float grip,bool menu){
            Toggle=Edge=false;
            if(!armed){
                armed=trigger<.30f&&grip<.35f&&!menu;
                return;
            }
            Toggle=menu&&!menuHeld;
            menuHeld=menu;
            Grip=grip>=(Grip?.40f:.70f);
            Edge=!Down&&trigger>=.62f;
            Down=Edge||Down&&trigger>.32f;
        }
    }
    partial class Hand {
        public bool AimsAt(Vector3 point,float radius){
            var delta=point-ray.origin;
            var length=Vector3.Dot(ray.direction,delta);
            return valid&&length>0&&length<2.5f&&(point-ray.GetPoint(length)).sqrMagnitude<radius*radius;
        }
    }
    void ReturnStand(){
        var forward=Vector3.ProjectOnPlane(head.forward,Vector3.up);
        if(forward.sqrMagnitude<.001f)forward=Vector3.Cross(head.right,Vector3.up);
        forward.Normalize();
        var pos=head.position+forward*.82f;
        pos.y=stand.position.y;
        stand.SetPositionAndRotation(pos,Quaternion.LookRotation(-forward));
        SetLift(head.position.y-pos.y-1.24f);
        PlayerPrefs.SetFloat("pig.lift",root.localPosition.y);
        PlayerPrefs.Save();
        sound.Channel();
    }
    static Button PanelTarget(Transform panel,ShopMenu ui,Ray ray,out float distance){
        var origin=panel.InverseTransformPoint(ray.origin);
        var dir=panel.InverseTransformDirection(ray.direction);
        distance=.38f;
        if(origin.z>=0||dir.z<.01f)return Button.None;
        float t=-origin.z/dir.z;
        var p=origin+dir*t;
        if(t>2||Mathf.Abs(p.x)>.3f||Mathf.Abs(p.y)>.198f)return Button.None;
        distance=Mathf.Max(.01f,t-.006f);
        return ui.Hit(p);
    }
    bool PadMenu(){
        float now=Time.unscaledTime;
        if(ShopShortcut())return true;
        if(hands[0].menuEdge||hands[1].menuEdge){
            if(menu.Visible)CloseMenu();
            else{
                ReleasePrize();grabbed=locked=false;gripTime=0;
                OpenMenu(false);
            }
            return true;
        }
        if(!menu.Visible)return now<afterMenu;
        var diff=menu.panel.position-head.position;
        if(diff.magnitude>1.25f||diff.magnitude<.28f||Vector3.Dot(diff.normalized,head.forward)<.28f)
            RecenterMenu();
        Button hover=Button.None;
        Hand chosen=null;
        foreach(var h in hands){
            if(!h.valid)continue;
            Button hit=PanelTarget(menu.panel,menu,h.ray,out float distance);
            h.ShowRay(distance,hit!=Button.None);
            if(hit==Button.None||chosen!=null)continue;
            hover=hit;
            if(h.edge)chosen=h;
        }
        if(!hands[0].down&&!hands[1].down)menuReleased=true;
        if(menu.Hover!=hover){menu.Hover=hover;menuDirty=true;}
        if(chosen!=null&&menuReleased&&now-openedAt>.15f){
            menuReleased=false;
            MenuAction(hover);
            chosen.Pulse(.22f,.032f);
            if(!menu.Visible)return true;
        }
        if(menu.Home)SyncHome();
        float time=now-revealAt;
        if(menu.Revealing&&time>=1.12f){menu.Revealing=false;menuDirty=true;}
        if(menuDirty){menu.Draw(game);menuDirty=false;}
        menu.Animate(time,now);
        return true;
    }
#if PIG_STEAMVR
    bool lostHead;
#endif
    void PadControls(){
#if PIG_STEAMVR
        if(!SteamRig.HeadReady||!SteamRig.Focused){
            if(!lostHead){OnApplicationPause(true);lostHead=true;}
            BlockBoard();return;
        }
        if(lostHead){OnApplicationPause(false);lostHead=false;}
#endif
        if(paused)return;
        foreach(var hand in hands)hand.ReadPad(head.parent);
        if(PadMenu()||StoreInput(true)||GiftInput()||PrizeInput()||MoveCabinet(hands[0],hands[1])){
            BlockBoard();return;
        }
        int focus=-1;
        foreach(var h in hands){
            if(!h.valid)continue;
            if(owner!=null){
                if(owner==h)focus=action;
                continue;
            }
            if(storeHot.gameObject.activeSelf){
                var o=storeHot.InverseTransformPoint(h.ray.origin);
                var d=storeHot.InverseTransformDirection(h.ray.direction);
                if(d.z>.01f&&o.z<0){
                    var point=o-d*(o.z/d.z);
                    if(Mathf.Abs(point.x)<=.146f&&Mathf.Abs(point.y)<=.043f){
                        h.ShowRay(-o.z/d.z-.01f,true);continue;
                    }
                }
            }
            int hit=BoardTarget(h.ray);
            if(hit==2&&!Ready||hit==0&&run!=null)hit=-1;
            if(hit>=0)focus=hit;
            float distance=.16f;
            if(hit>=0&&hit<4)
                distance=Vector3.Dot(root.TransformPoint(targets[hit])-h.ray.origin,h.ray.direction);
            else if(hit==4)distance=Vector3.Distance(h.ray.origin,cards[0].position);
            h.ShowRay(Mathf.Clamp(distance-.01f,.06f,2.5f),hit>=0);
            if(!h.edge||h.fist)continue;
            BeginAction(h,hit);
            if(owner==h&&action!=0)h.Pulse(action==2?.18f:.26f,.033f);
        }
        Highlight(owner==null?focus:action);
        ContinueAction();
    }
}
}