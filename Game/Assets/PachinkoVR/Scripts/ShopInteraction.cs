using UnityEngine;
using PachinkoVR.Core;
using Button=PachinkoVR.ShopMenu.Button;

namespace PachinkoVR {
public partial class PachinkoPrototype {
    ShopMenu menu;
    ShopArt art;
    Transform shopLink,helpLink,shopHover,helpHover;
    bool menuDirty,touchHeld,menuReleased;
    float openedAt,revealAt,afterMenu;
    const string SkipKey="pig.guide.off";
    // The built-in TextMesh font draws through opaque surfaces (ZTest Always).
    // Keep updating scores while the menu is open, but hide the floating numbers.
    void ShowNumbers(bool visible){
        foreach(var field in fields)field.GetComponent<Renderer>().enabled=visible;
        pending.GetComponent<Renderer>().enabled=visible;
        pop.GetComponent<Renderer>().enabled=visible;
        powerValue.GetComponent<Renderer>().enabled=visible;
    }
    void InitShop(){
        game.RestoreShop(PlayerPrefs.GetInt("pig.owned"),(Good)PlayerPrefs.GetInt("pig.ballSkin"),
                         (Good)PlayerPrefs.GetInt("pig.cabinetSkin"));
        art=new ShopArt();
        art.Bind(stand,root,ball);
        art.Apply(game.BallSkin,game.CabinetSkin);
        menu=new ShopMenu(art,transform);
        menu.Skip=PlayerPrefs.GetInt(SkipKey)!=0;
        InitPrizes();
        menu.IsPlaced=IsPlaced;
        Transform Link(string sprite,float x){
            var obj=menu.Sticker(sprite,wallet);
            obj.localPosition=new Vector3(x,-.124f,.002f);
            obj.localRotation=Quaternion.Euler(0,180,0);
            return obj;
        }
        shopLink=Link("shop",.026f);
        helpLink=Link("help",-.105f);
        shopHover=Link("shopFocus",.026f);
        helpHover=Link("helpFocus",-.105f);
        shopHover.gameObject.SetActive(false);
        helpHover.gameObject.SetActive(false);
        if(!menu.Skip)OpenMenu(true);
    }
    void OpenMenu(bool guide){
        Cancel();
        leftLit=rightLit=refillLit=false;
        wallet.gameObject.SetActive(false);
        dwell=linger=0;
        menu.hint.gameObject.SetActive(false);
        menu.FromStore=false;
        menu.Guide=guide;
        menu.Revealing=false;
        menu.Hover=Button.None;
        menu.panel.gameObject.SetActive(true);
        ShowNumbers(false);
        RecenterMenu();
        menu.ShowModels();
        menuDirty=true;
        openedAt=Time.unscaledTime;
        menuReleased=false;
        touchHeld=true;
        Debug.Log(guide?"PIG guide open":"PIG shop open");
    }
    void RecenterMenu(){
        var forward=Vector3.ProjectOnPlane(head.forward,Vector3.up);
        if(forward.sqrMagnitude<.001f)forward=Vector3.Cross(head.right,Vector3.up);
        var rot=Quaternion.LookRotation(forward,Vector3.up)*Quaternion.Euler(7,0,0);
        menu.panel.SetPositionAndRotation(head.position+rot*Vector3.forward*.62f,rot);
    }
    void CloseMenu(){
        menu.panel.gameObject.SetActive(false);
        ShowNumbers(true);
        afterMenu=Time.unscaledTime+.26f;
        locked=true;
        dwell=linger=0;
        Debug.Log("PIG menu closed");
    }
    void MenuAction(Button button){
        if(button==Button.None)return;
        float now=Time.unscaledTime;
        menuDirty=true;
        if(button==Button.Close){CloseMenu();return;}
        if(button==Button.Check){
            menu.Skip=!menu.Skip;
            PlayerPrefs.SetInt(SkipKey,menu.Skip?1:0);
            PlayerPrefs.Save();
            sound.Plastic();
            Debug.Log("PIG guide skip="+menu.Skip);
            return;
        }
        if(button==Button.Main && !menu.Guide){
            if(menu.Revealing)return;
            Good item=menu.Selected;
            if(!game.Owned(item)){
                int pendingBefore=game.PendingTickets;
                if(!game.Unlock(item))return;
                PlayerPrefs.Save();
                if(game.PendingTickets<pendingBefore)ClearSlips();
                revealAt=now;menu.Revealing=true;
                sound.Unlock();
                Debug.Log($"PIG unlocked {item} tickets={game.TotalTickets}");
            }else if(menu.Tab==Shelf.Prize){
                if(IsPlaced(item))PutAway(item);
                else{TakeOut(item);CloseMenu();}
                sound.Card();
            }else if(game.ToggleSkin(item)){
                art.Apply(game.BallSkin,game.CabinetSkin);
                PlayerPrefs.Save();sound.Feed();
                Debug.Log($"PIG equipped {game.BallSkin} {game.CabinetSkin}");
            }
            return;
        }
        if(button==Button.Help){
            menu.FromStore=true;
            menu.Guide=true;
        }else if(menu.Guide){
            if(!menu.FromStore){CloseMenu();return;}
            menu.Guide=false;
        }else if(button>=Button.Balls && button<=Button.Prizes){
            menu.Tab=(Shelf)(button-Button.Balls);menu.Index=0;
        }else if(button>=Button.First && button<=Button.Third){
            menu.Index=menu.Page*3+(button-Button.First);
        }else if(button==Button.Prev||button==Button.Next){
            menu.ChangePage(button==Button.Prev?-1:1);
        }
        sound.Plastic();
        menu.Revealing=false;
        menu.ShowModels();
    }
    bool MenuInput(Hand l,Hand r){
        float now=Time.unscaledTime;
#if UNITY_EDITOR
        if(Input.GetKeyDown(KeyCode.M)){if(menu.Visible)CloseMenu();else OpenMenu(false);}
        if(Input.GetKeyDown(KeyCode.H))OpenMenu(true);
        if(menu.Visible&&Input.GetKeyDown(KeyCode.Escape))CloseMenu();
#endif
        if(!menu.Visible)return now<afterMenu;
        // World-locked while reading. Recover the panel if tracking or recentering puts it behind the user.
        var diff=menu.panel.position-head.position;
        if(diff.magnitude>1.25f || diff.magnitude<.28f || Vector3.Dot(diff.normalized,head.forward)<.28f)
            RecenterMenu();
        var p=menu.panel;
        Button GazeButton(Ray ray){
            var local=p.InverseTransformDirection(ray.direction);
            if(local.z<.01f)return Button.None;
            var start=p.InverseTransformPoint(ray.origin);
            return start.z>=0?Button.None:menu.Hit(start-local*(start.z/local.z));
        }
        Button target=GazeButton(new Ray(head.position,gaze));
        Button touch=Button.None;
        bool near=false;
        foreach(var hand in hands){
            if(!hand.valid)continue;
            var finger=p.InverseTransformPoint(hand.tip);
            if(Mathf.Abs(finger.z)>.04f)continue;
            var hit=menu.Hit(finger);
            if(hit==Button.None)continue;
            near=true;target=hit;
            if(Mathf.Abs(finger.z)<.019f){touch=hit;break;}
        }
        bool edge=l.edge||r.edge;
#if UNITY_EDITOR
        if(Camera.main && Input.mousePresent){
            target=GazeButton(Camera.main.ScreenPointToRay(Input.mousePosition));
            edge|=Input.GetMouseButtonDown(0);
        }
#endif
        if(!l.down&&!r.down)menuReleased=true;
        if(target!=menu.Hover){menu.Hover=target;menuDirty=true;}
        bool tap=touch!=Button.None&&!touchHeld;
        touchHeld=touch!=Button.None||near&&touchHeld;
        if(menuReleased && now-openedAt>.18f && (edge||tap)){
            Debug.Log($"PIG menu select={target} touch={tap} eye={eyes}");
            MenuAction(target);
            if(!menu.Visible)return true;
            menuReleased=false;
            openedAt=now;
        }
        float t=now-revealAt;
        if(menu.Revealing&&t>=1.12f){menu.Revealing=false;menuDirty=true;}
        if(menuDirty){menu.Draw(game);menuDirty=false;}
        menu.Animate(t,now);
        return true;
    }
}
}
