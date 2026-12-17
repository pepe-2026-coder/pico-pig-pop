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
        holdingPrize=null;
        locked=true;
    }
    bool PrizeInput(){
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
