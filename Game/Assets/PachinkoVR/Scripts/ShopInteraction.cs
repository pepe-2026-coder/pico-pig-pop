using UnityEngine;
using PachinkoVR.Core;
using Button=PachinkoVR.ShopMenu.Button;

namespace PachinkoVR {
public partial class PachinkoPrototype {
    ShopMenu menu;
    ShopArt art;
    CabinetSpace space;
    Transform shopLink,helpLink,shopHover,helpHover;
    bool menuDirty,menuReleased;
    readonly TouchGate panelTouch=new TouchGate();
    readonly SteadyTarget panelAim=new SteadyTarget();
    float openedAt,revealAt,afterMenu;
    const string SkipKey="pig.guide.off";
    const string MRKey="pig.mr";
    // The built-in TextMesh font draws through opaque surfaces (ZTest Always).
    // Keep updating scores while the menu is open, but hide the floating numbers.
    void ShowNumbers(bool visible){
        foreach(var field in fields)field.GetComponent<Renderer>().enabled=visible;
        pending.GetComponent<Renderer>().enabled=visible;
        if(freeTime)freeTime.GetComponent<Renderer>().enabled=visible;
        pop.GetComponent<Renderer>().enabled=visible;
        powerValue.GetComponent<Renderer>().enabled=visible;
    }
    void InitShop(){
        game.RestoreShop(PlayerPrefs.GetInt("pig.owned"),(Good)PlayerPrefs.GetInt("pig.ballSkin"),
                         (Good)PlayerPrefs.GetInt("pig.cabinetSkin"),(Good)PlayerPrefs.GetInt("pig.handSkin"));
#if PIG_AQUARIUM_PREVIEW && UNITY_ANDROID && !UNITY_EDITOR
        // Grant only in the isolated playtest package, once per save.
        if(Application.identifier=="com.marbleclub.spatial.preview"&&PlayerPrefs.GetInt("pig.previewReef11")==0){
            game.RestoreShop(game.OwnedMask|(1<<(int)Good.Aquarium),game.BallSkin,Good.Aquarium,game.HandSkin);
            PlayerPrefs.SetInt("pig.owned",game.OwnedMask);
            PlayerPrefs.SetInt("pig.cabinetSkin",(int)game.CabinetSkin);
            PlayerPrefs.SetInt("pig.previewReef11",1);
            PlayerPrefs.Save();
        }
        Debug.Log("PIG preview aquarium owned="+game.Owned(Good.Aquarium)+" equipped="+game.CabinetSkin);
#endif
        art=new ShopArt();
        art.Bind(stand,root,ball);
        art.Apply(game.BallSkin,game.CabinetSkin);
        menu=new ShopMenu(art,transform);
        CreateStoreSign();
        menu.Skip=PlayerPrefs.GetInt(SkipKey)!=0;
        InitPrizes();
        space=new CabinetSpace(room,head.GetComponent<Camera>());
        menu.MixedReality=space.Apply(PlayerPrefs.GetInt(MRKey,1)!=0,game.CabinetSkin);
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
        SetSign(false,false);
        leftLit=rightLit=refillLit=false;
        wallet.gameObject.SetActive(false);
        dwell=linger=0;
        menu.hint.gameObject.SetActive(false);
        menu.Vip=menu.ConfirmUpgrade=false;
        menu.Home=!guide;
        menu.FromHome=menu.FromStore=false;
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
        panelTouch.Reset();panelAim.Clear();
        Debug.Log(guide?"PIG guide open":"PIG home open");
    }
    void RecenterMenu(){
        var forward=Vector3.ProjectOnPlane(head.forward,Vector3.up);
        if(forward.sqrMagnitude<.001f)forward=Vector3.Cross(head.right,Vector3.up);
        var rot=Quaternion.LookRotation(forward,Vector3.up)*Quaternion.Euler(7,0,0);
        panelTouch.Reset();panelAim.Clear();
        ClearGuideInput();
        menu.panel.SetPositionAndRotation(head.position+rot*Vector3.forward*.62f,rot);
    }
    void CloseMenu(){
        menu.Vip=menu.ConfirmUpgrade=false;
        menu.Codes=false;menu.Digits="";
        menu.panel.gameObject.SetActive(false);
        ShowNumbers(true);
        afterMenu=Time.unscaledTime+.26f;
        locked=true;
        dwell=linger=0;
        Debug.Log("PIG menu closed");
    }
    void SyncHome(){
        if(menu.Racing!=(run!=null))menuDirty=true;
        menu.Racing=run!=null;
        menu.MusicLevel=sound.MusicLevel;menu.FxLevel=sound.FxLevel;
    }
    VoucherBook vouchers;
    const string StampKey="pig.code.v1.";
    void ClaimGift(){
        if(menu.Digits.Length!=VoucherBook.Digits)return;
        if(vouchers==null){
            var asset=Resources.Load<TextAsset>("GiftCodes");
            if(asset)vouchers=new VoucherBook(asset.bytes);
        }
        menu.Result=game.RedeemCode(vouchers,menu.Digits,
            key=>PlayerPrefs.HasKey(StampKey+key),key=>PlayerPrefs.SetInt(StampKey+key,1),out menu.Reward);
        if(menu.Result==VoucherResult.Tickets||menu.Result==VoucherResult.Item){
            // Refresh wrote the inventory and balance into the same preferences snapshot.
            PlayerPrefs.Save();sound.Unlock();
            if(menu.Result==VoucherResult.Item){
                for(int t=0;t<PachinkoSession.Shelves.Length;t++){
                    int i=System.Array.IndexOf(PachinkoSession.Shelves[t],(Good)menu.Reward);
                    if(i<0)continue;
                    menu.Tab=(Shelf)t;menu.Index=i;break;
                }
            }
            menu.Digits="";
        }else{
            if(menu.Result==VoucherResult.Used||menu.Result==VoucherResult.Owned)menu.Digits="";
            sound.Plastic();
        }
    }
    void MenuAction(Button button){
        if(button==Button.None)return;
        float now=Time.unscaledTime;
        menuDirty=true;
#if PIG_STEAMVR
        if(button>=Button.Chinese&&button<=Button.English){
            SteamLanguage.Select(button-Button.Chinese);
            art.RefreshLanguage();sound.Plastic();return;
        }
#endif
        if(button==Button.Refill){UseWallet();return;}
        if(button==Button.Recenter){ReturnStand();CloseMenu();return;}
        if(button==Button.Close){CloseMenu();return;}
        if(menu.Vip){
            if(button==Button.Store){
                menu.Vip=menu.ConfirmUpgrade=false;menu.Hover=Button.None;
                menu.ShowModels();sound.Plastic();
            }else if(button==Button.Upgrade){
                int tier=game.VipLevel+1;
                if(tier>PachinkoSession.TopVip||game.TotalTickets<PachinkoSession.VipPrice(tier))return;
                if(!menu.ConfirmUpgrade){menu.ConfirmUpgrade=true;sound.Plastic();return;}
                menu.ConfirmUpgrade=false;
                int before=game.PendingTickets;
                if(game.UpgradeVip(tier)){
                    if(game.PendingTickets<before)ClearSlips();
                    PlayerPrefs.Save();sound.Unlock();
                }
            }
            return;
        }
        if(button==Button.Vip){
            menu.Vip=true;menu.ConfirmUpgrade=false;menu.Hover=Button.None;
            menu.ShowModels();sound.Plastic();return;
        }
        if(button==Button.Speed&&menu.Home){
            game.NextSpeed();PlayerPrefs.Save();sound.Plastic();return;
        }
        if(button==Button.Voucher){
            menu.CodePage(true);sound.Plastic();return;
        }
        if(menu.Codes){
            if(button==Button.Submit){ClaimGift();return;}
            if(button==Button.Store)menu.CodePage(false);
            else menu.TypeDigit(button);
            sound.Plastic();return;
        }
        if(button==Button.Home||button==Button.Store){
            menu.Home=button==Button.Home;
            menu.Guide=menu.FromHome=menu.FromStore=menu.Revealing=false;
            menu.Hover=Button.None;menu.ShowModels();sound.Plastic();
            return;
        }
        if(menu.Home){
            if(button==Button.Resume){CloseMenu();return;}
            if(button==Button.ToggleMR){
                menu.MixedReality=space.Apply(!menu.MixedReality,game.CabinetSkin);
                PlayerPrefs.SetInt(MRKey,menu.MixedReality?1:0);
                PlayerPrefs.Save();
                sound.Plastic();
                return;
            }
            if(button>=Button.MusicMute&&button<=Button.FxUp){
                int delta=button==Button.MusicDown||button==Button.FxDown?-1:
                    button==Button.MusicUp||button==Button.FxUp?1:0;
                sound.Adjust(button<=Button.MusicUp,delta);
                SyncHome();
                if(button>=Button.FxMute)sound.Bell(1);
                return;
            }
            if(button!=Button.Help)return;
        }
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
            }else if(menu.Tab==Shelf.Cabinet&&(revealing||returning||run!=null||game.CanLaunch||InFlight)){
                sound.Lose();return;
            }else if(game.ToggleSkin(item)){
                if(menu.Tab==Shelf.Hands)DressHands();
                else art.Apply(game.BallSkin,game.CabinetSkin);
                if(menu.Tab==Shelf.Cabinet)menu.MixedReality=space.Apply(menu.MixedReality,game.CabinetSkin);
                ModeFaces();
                PlayerPrefs.Save();sound.Feed();
                Debug.Log($"PIG equipped {game.BallSkin} {game.CabinetSkin} {game.HandSkin}");
            }
            return;
        }
        if(button==Button.Help){
            menu.FromHome=menu.Home;menu.FromStore=!menu.Home;menu.Home=false;
            menu.Guide=true;
        }else if(menu.Guide){
            if(!menu.FromStore&&!menu.FromHome){CloseMenu();return;}
            menu.Home=menu.FromHome;
            menu.Guide=false;
        }else if(button>=Button.Balls && button<=Button.Hands){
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
    // Head direction is independent of hand/eye tracking. Only the two tutorial
    // exits allow dwell. Store actions and "do not show again" always need a press.
    sealed class GuideExit {
        public Button Target{get;private set;}
        public float Progress{get;private set;}
        public void Reset(){Target=Button.None;Progress=0;}
        public bool Sample(Button hit,float dt){
            if(hit!=Button.Main&&hit!=Button.Close||dt<=0||dt>.15f){Reset();return false;}
            if(hit!=Target){Reset();Target=hit;}
            Progress=Mathf.Clamp01(Progress+Mathf.Min(dt,.034f)/1.2f);
            return Progress>=1;
        }
    }
    readonly GuideExit guideExit=new GuideExit();
    // For tutorial exits the illuminated fingertip region is the entire touch
    // target. Keep the most recent target through the closing motion of a pinch.
    sealed class GuideFinger {
        Button last;
        float grace,hold;
        public void Reset(){last=Button.None;grace=hold=0;}
        public Button Sample(Button hit,bool extended,bool pinch,float dt){
            if(dt>.15f||dt<=0||hit==Button.Check){Reset();return Button.None;}
            if(hit==Button.Main||hit==Button.Close){
                if(last!=hit)hold=0;
                last=hit;grace=.12f;
                hold=extended?hold+Mathf.Min(dt,.022f):0;
            }else{
                hold=0;grace-=dt;
                if(grace<=0)last=Button.None;
            }
            return pinch||hold>=.085f?last:Button.None;
        }
    }
    readonly GuideFinger[] guideFingers={new GuideFinger(),new GuideFinger()};
    void ClearGuideInput(){
        guideExit.Reset();
        foreach(var probe in guideFingers)probe.Reset();
        menu.AimGuide(Vector3.zero,false,0);
    }
#if !PIG_STEAMVR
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
        if(menu.Home)SyncHome();
        var p=menu.panel;
        Button GazeButton(Ray ray){
            var local=p.InverseTransformDirection(ray.direction);
            if(local.z<.01f)return Button.None;
            var start=p.InverseTransformPoint(ray.origin);
            return start.z>=0?Button.None:menu.Hit(start-local*(start.z/local.z));
        }
        Button aim=GazeButton(new Ray(head.position,gaze));
        Button target=aim;
        float dt=Time.unscaledDeltaTime;
        if(menu.Guide){
            var local=p.InverseTransformDirection(head.forward);
            var start=p.InverseTransformPoint(head.position);
            bool front=local.z>.01f&&start.z<0;
            var pos=front?start-local*(start.z/local.z):Vector3.zero;
            var hit=front?menu.GuideTarget(pos):Button.None;
            bool done=guideExit.Sample(!paused&&now-openedAt>.25f?hit:Button.None,dt);
            menu.AimGuide(pos,front,guideExit.Progress);
            if(done){
                // A held finger from the guide must never activate the next screen.
                MenuAction(guideExit.Target);
                ClearGuideInput();
                menuReleased=false;openedAt=now;panelTouch.Reset();panelAim.Clear();
                return true;
            }
            if(hit!=Button.None&&aim==Button.None)aim=target=hit;
        }
        bool stable=panelAim.Sample(aim==Button.None?-1:(int)aim,dt,.095f);
        Button touch=Button.None;
        bool near=false;
        Button guideTap=Button.None;
        for(int i=0;i<hands.Length;i++){
            var hand=hands[i];
            if(!hand.valid){guideFingers[i].Reset();continue;}
            var finger=p.InverseTransformPoint(hand.tip);
            var hit=Mathf.Abs(finger.z)<=.04f?menu.Hit(finger):Button.None;
            if(menu.Guide&&!paused&&now-openedAt>.18f){
                guideTap=guideFingers[i].Sample(hit,hand.indexOut&&!hand.down,hand.edge,dt);
                if(guideTap!=Button.None){target=guideTap;break;}
            }
            if(hit==Button.None)continue;
            near=true;target=hit;
            if(hand.pointing&&Mathf.Abs(finger.z)<.016f){touch=hit;break;}
        }
        bool edge=stable&&(l.edge||r.edge)&&(!near||target==aim);
        bool tap=panelTouch.Sample(touch==Button.None?-1:(int)touch,!near&&(l.valid||r.valid),dt)
            &&!l.down&&!r.down;
#if UNITY_EDITOR
        if(Camera.main && Input.mousePresent){
            target=GazeButton(Camera.main.ScreenPointToRay(Input.mousePosition));
            edge|=Input.GetMouseButtonDown(0);
        }
#endif
        if(!l.down&&!r.down)menuReleased=true;
        if(target!=menu.Hover){menu.Hover=target;menuDirty=true;}
        if(guideTap!=Button.None||(menuReleased && now-openedAt>.18f && (edge||tap))){
            if(!menu.Codes)Debug.Log($"PIG menu select={target} touch={tap} eye={eyes} guideFinger={guideTap!=Button.None}");
            ClearGuideInput();
            MenuAction(target);
            if(!menu.Visible)return true;
            menuReleased=false;panelTouch.Reset();panelAim.Clear();
            openedAt=now;
        }
        float t=now-revealAt;
        if(menu.Revealing&&t>=1.12f){menu.Revealing=false;menuDirty=true;}
        if(menu.Home)SyncHome();
        if(menuDirty){menu.Draw(game);menuDirty=false;}
        menu.Animate(t,now);
        return true;
    }
#endif
}
}
