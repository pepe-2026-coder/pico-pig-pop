using UnityEngine;
using System.Collections;
using PachinkoVR.Core;

namespace PachinkoVR {
public partial class PachinkoPrototype : MonoBehaviour {
    readonly PachinkoSession game=new PachinkoSession();
    readonly System.Random rng=new System.Random();
    Table board=new Table(),spare=new Table();
    Transform root,head,ball,lever,spring,button,gate,chip;
    Vector3 lever0,button0,gate0;
    readonly Material[] lamps=new Material[12];
    readonly Transform[] rewards=new Transform[60];
    PachinkoAudio sound;
    int shown;
    float pull,pressed,stage,clock,tick;
    bool live,returning;
    bool Ready=>!returning && (run!=null?run.Ready&&!PauseBonus:game.CanLaunch) && Time.time>=stage;
    static readonly Vector3 wait=new Vector3(-.223f,.011f,.301f);
    static readonly Vector3 launch=new Vector3(-.267f,.011f,.308f);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){new GameObject("MarbleClub").AddComponent<PachinkoPrototype>();}
    Transform Node(string id){
        foreach(var n in root.GetComponentsInChildren<Transform>(true))if(n.name==id)return n;
        throw new System.Exception("Missing node "+id);
    }
    TextMesh Label(string id,Vector3 pos,float size){
        var text=new GameObject(id).AddComponent<TextMesh>();
        text.transform.SetParent(root,false);
        text.transform.localPosition=pos;
        text.transform.localRotation=Quaternion.Euler(0,180,0);
        text.anchor=TextAnchor.MiddleCenter;
        text.fontSize=80;text.characterSize=size/8;
        text.color=new Color(1,.92f,.36f);
        return text;
    }
    IEnumerator Start(){
        var cam=Camera.main;
#if PIG_STEAMVR
        SteamLanguage.Load();
#endif
        head=cam.transform;
        cam.nearClipPlane=.03f;
        using var loading=new LoadingScreen(head);
        // Present a frame before doing any heavy work. Overlap asset reads with
        // the existing tracking warmup so the stand still uses a settled pose.
        float placeAfter=Time.unscaledTime+.65f;
        yield return null;
        var model=Resources.LoadAsync<GameObject>("Models/PachinkoV2");
        var atlas=Resources.LoadAsync<Texture2D>(ShopArt.AtlasPath);
        while(!model.isDone||!atlas.isDone||Time.unscaledTime<placeAfter)yield return null;
#if PIG_STEAMVR
        while(!SteamRig.HeadReady&&Time.unscaledTime<placeAfter+5)yield return null;
        if(!SteamRig.HeadReady){
            loading.Waiting();
            while(!SteamRig.HeadReady)yield return null;
        }
#endif
        root=Instantiate((GameObject)model.asset).transform;
        SetupStand();
        yield return null;
        sound=root.gameObject.AddComponent<PachinkoAudio>();
        gameObject.AddComponent<PachinkoPerformanceProbe>();
        ball=Node("GameBall");ball.localPosition=wait;
        lever=Node("Plunger");lever0=lever.localPosition;
        button=Node("StartButton");button0=button.localPosition;
        gate=Node("GatePin");gate0=gate.localPosition;
        spring=Node("Spring");chip=Node("RewardBall");chip.gameObject.SetActive(false);
        for(int i=0;i<12;i++)lamps[i]=Node("Light_"+(i+1)).GetComponent<Renderer>().material;
        game.RestoreProgress(PlayerPrefs.GetInt("pig.vip"),PlayerPrefs.GetInt("pig.feedSpeed"));
        game.Restore(PlayerPrefs.GetInt("pig.balls",30),PlayerPrefs.GetInt("pig.tickets",0));
        game.EnablePrints(new System.Random());
        SetupEffects();
        InitFeed();
        InitHands();
        yield return null;
        InitShop();
        DressHands();
        InitChallenge();

        game.Changed+=Refresh;
        Refresh();
        // The guide normally draws on the first input tick. Draw it now so
        // the player never sees the bare machine or starts a hidden dwell.
        if(menu.Visible){menu.Draw(game);menuDirty=false;}
        yield return null;
        const float fadeTime=.22f;
        for(float elapsed=0;elapsed<fadeTime;elapsed+=Time.unscaledDeltaTime){
            loading.Fade(elapsed/fadeTime);
            yield return null;
        }
        if(menu.Visible)openedAt=Time.unscaledTime;
        live=true;
        Debug.Log("CLUB ready "+head.position+" "+root.position+" button "+root.InverseTransformPoint(button.position).ToString("F3"));
    }
    void Refresh(){
        PlayerPrefs.SetInt("pig.balls",game.TotalBalls+(game.Phase==RoundPhase.Betting||game.CanLaunch?game.Bet:0));
        PlayerPrefs.SetInt("pig.tickets",game.TotalTickets);
        PlayerPrefs.SetInt("pig.owned",game.OwnedMask);
        PlayerPrefs.SetInt("pig.vip",game.VipLevel);
        PlayerPrefs.SetInt("pig.feedSpeed",game.FeedSetting);
        PlayerPrefs.SetInt("pig.ballSkin",(int)game.BallSkin);
        PlayerPrefs.SetInt("pig.handSkin",(int)game.HandSkin);
        PlayerPrefs.SetInt("pig.cabinetSkin",(int)game.CabinetSkin);
        menuDirty=true;
        UpdatePanel();
        for(int i=0;i<12;i++)lamps[i].color=Lit(i)?(run==null?new Color(1,0,0):Gold):DarkPocket;
        Debug.Log($"CLUB {game.Phase} chips={game.Chips} bet={game.Bet} x{game.Multiplier} reward={game.PayoutTray}");
    }
    void Press(){
        pressed=Time.time+.12f;
        if(run!=null){if(run.Paid&&!returning)ExitRun();return;}
        if(revealing||game.Phase==RoundPhase.GameOver)return;
        if(!game.CanStart){
            waitingStart=game.Bet+ramp.Reserved>=PachinkoSession.MinBet &&
                (game.Phase==RoundPhase.Idle||game.Phase==RoundPhase.Betting);
            return;
        }
        waitingStart=false;
        if(!game.StartRound(rng))return;
        RollPortal();BeginReef();
        stage=Time.time+.35f;
        if(doorVisible)sound.PortalAppears();else sound.Channel();
    }
    void Claim(){
        if(game.Collect()){ClearTray();sound.Card();}
    }
    void Fire(){
        if(!Ready||pull<.04f)return;
        float force=pull;
        if(run!=null)force=run.Launch(pull);
        else if(!game.Launch())return;
        if(force<=0)return;
        // Count a real classic launch, never a grip, a cancelled pull or a free ball.
        if(run==null)RecordClassicShot();
        board.Shoot(force);Burst();trail.Clear();clock=0;sound.Launch(force);
        owner?.Pulse(.28f+.42f*force,.065f);
    }
    IEnumerator Return(int slot,bool treasure=false){
        returning=true;
        bool bonus=run!=null;
        if(bonus)ScoreShot(slot);
        else if(slot>=0){
            sound.Channel();
            if(game.ResolveChannel(slot)){sound.Win();QueuePrize();Celebrate(slot);Festival(game.Multiplier>=6||PlayerPrefs.GetInt("pig.firstGift")==0);}else sound.Lose();
        }
        var start=ball.localPosition;
        if(treasure){
            var center=volley.Center;
            popAt=root.InverseTransformPoint(ball.position)+Vector3.up*.025f;
            var scale=ball.localScale;
            trail.emitting=false;
            for(float t=0;t<1;t+=Time.deltaTime/.23f){
                ball.localPosition=Vector3.Lerp(start,new Vector3(-center.x,.001f,center.y),t);
                ball.localScale=scale*(1-t*t);
                yield return null;
            }
            ball.localScale=scale;
        }
        var bend=new Vector3(start.x,.011f,.26f+.033f*(.25f-start.x)/.52f);
        for(float f=0;!treasure&&f<1;f+=Time.deltaTime/(bonus?.16f:.94f)){
            if(slot>=0)ball.localPosition=f<.22f?Vector3.Lerp(start,bend,f/.22f):Vector3.Lerp(bend,wait,(f-.22f)/.78f);
            else ball.localPosition=Vector3.Lerp(start,launch,f);
            yield return null;
        }
        if(bonus)ball.localPosition=run.Done?wait:launch;
        else if(slot<0){
            ball.localPosition=launch;game.Retry();
            if(OfferOnRetry())sound.PortalAppears();
        }
        else{
            ball.localPosition=wait;
            if(diving)yield return FinishReef();
            game.Returned();
            if(game.PayoutTray==0)ClearTray();
            if(!TutorialDoor)doorVisible=false;
            ModeFaces();
        }
        returning=false;
    }
    void Update(){
        if(!live)return;
        Controls();
        BonusFrame();
        Effects();
        lever.localPosition=lever0+Vector3.forward*(pull*.055f);
        spring.localScale=new Vector3(1,1,1+pull*.055f/.068f);
        button.localPosition=button0-FeedRamp.Normal*(Time.time<pressed?.005f:0);
        gate.localPosition=gate0-Vector3.up*(Time.time<stage?.028f:0);
        if((run!=null?!run.Done&&!run.Flying&&!returning:game.CanLaunch))ball.localPosition=Vector3.Lerp(wait,launch,1-(stage-Time.time)/.35f);
        ReefFrame(Mathf.Min(Time.deltaTime,.05f));
        SnowFrame(Mathf.Min(Time.deltaTime,.05f));
        PirateFrame(Mathf.Min(Time.deltaTime,.05f));
        AdvanceTable();
        tracks?.Draw(Time.time);
        FestivalFrame();
    }
}
}
