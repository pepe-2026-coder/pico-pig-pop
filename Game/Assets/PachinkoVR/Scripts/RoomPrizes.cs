using System.Collections.Generic;
using UnityEngine;
using PachinkoVR.Core;

namespace PachinkoVR {
public partial class PachinkoPrototype {
    // Positions use the room's initial floor pose. Moving the cabinet never moves a placed prize.
    Transform room;
    readonly Dictionary<Good,Transform> prizes=new Dictionary<Good,Transform>();
    Hand holdingPrize;
    Good heldId;
    Vector3 holdOffset;
    float hideHint;
    bool IsPlaced(Good id)=>prizes.TryGetValue(id,out var obj)&&obj.gameObject.activeSelf;
    static string PlaceKey(Good item)=>"pig.place."+(int)item;
    void InitPrizes(){
        room=new GameObject("Prize collection").transform;
        room.SetParent(transform,false);
        room.SetPositionAndRotation(stand.position,stand.rotation);
        foreach(var id in PachinkoSession.Shelves[(int)Shelf.Prize]){
            string key=PlaceKey(id);
            if(!game.Owned(id)||!PlayerPrefs.HasKey(key))continue;
            var obj=GetPrize(id);
            obj.localPosition=JsonUtility.FromJson<Vector3>(PlayerPrefs.GetString(key));
            obj.localRotation=Quaternion.Euler(0,PlayerPrefs.GetFloat(key+".yaw"),0);
        }
    }
    Transform GetPrize(Good id){
        if(!prizes.TryGetValue(id,out var obj)){
            obj=art.Model(id.ToString(),room);
            prizes.Add(id,obj);
        }
        obj.gameObject.SetActive(true);
        return obj;
    }
    void SavePrize(Good id){
        var obj=prizes[id];
        string key=PlaceKey(id);
        PlayerPrefs.SetString(key,JsonUtility.ToJson(obj.localPosition));
        PlayerPrefs.SetFloat(key+".yaw",obj.localEulerAngles.y);
        PlayerPrefs.Save();
        Debug.Log($"PIG placed {id} {obj.localPosition:F3}");
    }
    void PutAway(Good id){
        prizes[id].gameObject.SetActive(false);
        string key=PlaceKey(id);
        PlayerPrefs.DeleteKey(key);PlayerPrefs.DeleteKey(key+".yaw");
        PlayerPrefs.Save();
        Debug.Log($"PIG returned {id}");
    }
    void FacePlayer(Transform obj){
        var dir=Vector3.ProjectOnPlane(head.position-obj.position,Vector3.up);
        if(dir.sqrMagnitude>.0025f)obj.rotation=Quaternion.LookRotation(dir);
    }
    void TakeOut(Good id){
        var obj=GetPrize(id);
        var forward=Vector3.ProjectOnPlane(head.forward,Vector3.up).normalized;
        var right=Vector3.Cross(Vector3.up,forward);
        int index=System.Array.IndexOf(PachinkoSession.Shelves[(int)Shelf.Prize],id);
        float rowOffset=index<3?0:index<6?.18f:-.18f;
        obj.position=head.position+forward*.385f+right*(index%3-1)*.18f
            -Vector3.up*(.143f+ShopArt.Height(id)*.5f+rowOffset);
        FacePlayer(obj);SavePrize(id);
        menu.hint.SetPositionAndRotation(head.position+forward*.46f+Vector3.up*.168f,Quaternion.LookRotation(forward));
        hideHint=Time.unscaledTime+4;
        menu.hint.gameObject.SetActive(true);
    }
    void ReleasePrize(){
        if(holdingPrize==null)return;
        SavePrize(heldId);
        toyTouch=true;
        holdingPrize=null;
        locked=true;
    }
    // Animate about an immutable saved pose. Pinching always takes precedence over play.
    Transform activeToy;
    Good toyKind;
    Vector3 toyHome;
    Quaternion toyFacing;
    float toyAge;
    bool toyTouch;
    void RestToy(){
        if(!activeToy)return;
        activeToy.SetPositionAndRotation(toyHome,toyFacing);
        activeToy=null;
    }
    void TapToy(){
        if(grabbed||owner!=null||locked||holdingPrize!=null||wallet.gameObject.activeSelf)return;
        Transform nearest=null;
        float best=float.MaxValue;
        Good pick=Good.Original;
        foreach(var hand in hands){
            if(!hand.pointing)continue;
            foreach(var pair in prizes){
                var obj=pair.Value;
                if(!obj.gameObject.activeSelf)continue;
                float h=ShopArt.Height(pair.Key);
                float d=Vector3.Distance(hand.tip,obj.position+Vector3.up*(h*.58f));
                if(d>Mathf.Min(.074f,h*.47f+.009f)||d>=best)continue;
                nearest=obj;pick=pair.Key;best=d;
            }
        }
        if(nearest&&!toyTouch&&!activeToy){
            activeToy=nearest;toyHome=nearest.position;toyFacing=nearest.rotation;
            toyKind=pick;toyAge=0;sound.Bell((int)pick%5);
        }
        toyTouch=nearest!=null;
    }
    void TickToy(float dt){
        if(!activeToy)return;
        toyAge+=dt;
        float u=toyAge/1.55f;
        if(u>=1||menu.Visible||!activeToy.gameObject.activeSelf){RestToy();return;}
        float wave=Mathf.Sin(4*Mathf.PI*u)*Arc(u);
        Vector3 travel=Vector3.zero;
        float yaw=0,roll=0;
        switch(toyKind){
            case Good.Train:
                travel.x=.19f*Mathf.Sin(Mathf.PI*u)*Mathf.Sin(Mathf.PI*u);
                travel.y=.003f*Mathf.Abs(Mathf.Sin(12*Mathf.PI*u));break;
            case Good.Comet:
                travel.y=.29f*Arc(u);yaw=u*360;break;
            case Good.Robot:
            case Good.Penguin:
                roll=wave*17;travel.z=.07f*Arc(u);travel.y=.018f*Mathf.Abs(wave);break;
            case Good.Bunny:
            case Good.CrownPig:
                travel.y=.12f*Mathf.Abs(wave);roll=wave*12;break;
            case Good.Orbit:
            case Good.Gumball:
                travel.y=.035f*Arc(u);yaw=Mathf.SmoothStep(0,360,u);break;
            default: roll=wave*19;travel.y=.033f*Arc(u);break;
        }
        activeToy.SetPositionAndRotation(toyHome+toyFacing*travel,toyFacing*Quaternion.Euler(0,yaw,roll));
    }

    bool PrizeInput(){
        TapToy();
        if(menu.hint.gameObject.activeSelf&&Time.unscaledTime>hideHint)menu.hint.gameObject.SetActive(false);
        if(holdingPrize!=null){
            if(!holdingPrize.valid||!holdingPrize.down){ReleasePrize();return true;}
            var obj=prizes[heldId];
            var pos=holdingPrize.tip+holdOffset;
            pos.y=Mathf.Max(room.position.y,pos.y);
            obj.position=Vector3.Lerp(obj.position,pos,1-Mathf.Exp(-Time.unscaledDeltaTime*26));
            FacePlayer(obj);
            return true;
        }
        if(grabbed||owner!=null||locked||wallet.gameObject.activeSelf)return false;
        foreach(var hand in hands){
            if(!hand.edge)continue;
            float best=float.MaxValue;
            foreach(var pair in prizes){
                if(!pair.Value.gameObject.activeSelf)continue;
                Vector3 center=pair.Value.position+Vector3.up*(ShopArt.Height(pair.Key)*.5f);
                float d=Vector3.Distance(hand.tip,center);
                if(d>ShopArt.Extent(pair.Key)*.5f+.04f||d>=best)continue;
                best=d;heldId=pair.Key;
            }
            if(best==float.MaxValue)continue;
            if(activeToy==prizes[heldId])activeToy=null;
            holdingPrize=hand;
            holdOffset=prizes[heldId].position-hand.tip;
            leftLit=rightLit=refillLit=false;
            menu.hint.gameObject.SetActive(false);
            sound.Plastic();
            return true;
        }
        return false;
    }
}
}
