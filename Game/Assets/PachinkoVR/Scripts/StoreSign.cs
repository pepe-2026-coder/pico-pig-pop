using UnityEngine;
namespace PachinkoVR {
public partial class PachinkoPrototype {
    Transform storeSign,storeHot;
    void CreateStoreSign(){
        storeSign=menu.Sticker("directShop",root);
        storeHot=menu.Sticker("directShopHot",root);
        foreach(var sign in new[]{storeSign,storeHot}){
            sign.localPosition=new Vector3(0,1.405f,-.298f);
            sign.localRotation=Quaternion.Euler(0,180,0);
        }
        SetSign(true,false);
    }
    void SetSign(bool visible,bool hot){
        storeSign.gameObject.SetActive(visible&&!hot);
        storeHot.gameObject.SetActive(visible&&hot);
    }
    bool ShopShortcut(){
#if !PIG_STEAMVR
        if(hands[0].shopEdge||hands[1].shopEdge){
            if(menu.Visible&&!menu.Guide&&!menu.Home)CloseMenu();
            else OpenStore();
            return true;
        }
#endif
        return false;
    }
    void OpenStore(){
        ReleasePrize();grabbed=locked=false;gripTime=0;
        menu.Codes=false;menu.Digits="";
        OpenMenu(false);
        MenuAction(ShopMenu.Button.Store);
        menu.Draw(game);menuDirty=false;
    }
    bool StoreInput(bool pads){
        if(owner!=null||grabbed||holdingPrize!=null){SetSign(true,false);return false;}
        bool hover=false;
        foreach(var h in hands){
            if(!h.valid)continue;
            var ray=pads?h.ray:new Ray(head.position,gaze);
            var o=storeSign.InverseTransformPoint(ray.origin);
            var d=storeSign.InverseTransformDirection(ray.direction);
            if(o.z>=0||d.z<.01f)continue;
            float distance=-o.z/d.z;
            var p=o+d*distance;
            if(distance>2.5f||Mathf.Abs(p.x)>.146f||Mathf.Abs(p.y)>.043f)continue;
            hover=true;
            if(!h.edge||h.fist)continue;
            if(pads)h.Pulse(.24f,.04f);
            OpenStore();return true;
        }
        SetSign(true,hover);
        return false;
    }
}
}
