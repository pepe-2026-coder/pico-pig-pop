using UnityEngine;
using System.Collections;
using PachinkoVR.Core;
using ByteDance.PICO.XR;

namespace PachinkoVR {
public partial class PachinkoPrototype : MonoBehaviour {
    readonly PachinkoSession game=new PachinkoSession();
    readonly System.Random rng=new System.Random();
    readonly Table board=new Table();
    Transform root,head,ball,lever,spring,button,gate,chip;
    Vector3 lever0,button0,gate0;
    readonly Material[] lamps=new Material[12];
    readonly Transform[] rewards=new Transform[60];
    PachinkoAudio sound;
    int shown;
    float pull,pressed,stage,clock,tick;
    bool live,returning;
    bool Ready=>game.CanLaunch && Time.time>=stage;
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
        yield return new WaitForSeconds(.65f);
        var cam=Camera.main;
        head=cam.transform;
        cam.nearClipPlane=.03f;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(.06f,.04f,.13f,0);
#if UNITY_ANDROID && !UNITY_EDITOR
        PXR_Manager.EnableVideoSeeThrough=true;
#endif
        root=Instantiate(Resources.Load<GameObject>("Models/PachinkoV2")).transform;
        SetupStand();
        sound=root.gameObject.AddComponent<PachinkoAudio>();
        gameObject.AddComponent<PachinkoPerformanceProbe>();
        ball=Node("GameBall");ball.localPosition=wait;
        lever=Node("Plunger");lever0=lever.localPosition;
        button=Node("StartButton");button0=button.localPosition;
        gate=Node("GatePin");gate0=gate.localPosition;
        spring=Node("Spring");chip=Node("RewardBall");chip.gameObject.SetActive(false);
        for(int i=0;i<12;i++)lamps[i]=Node("Light_"+(i+1)).GetComponent<Renderer>().material;
        game.Restore(PlayerPrefs.GetInt("pig.balls",30),PlayerPrefs.GetInt("pig.tickets",0));
        SetupEffects();
        InitFeed();
        InitHands();
        InitShop();

        game.Changed+=Refresh;
        Refresh();live=true;
        Debug.Log("CLUB ready "+head.position+" "+root.position+" button "+root.InverseTransformPoint(button.position).ToString("F3"));
    }
    void Refresh(){
        PlayerPrefs.SetInt("pig.balls",game.TotalBalls+(game.Phase==RoundPhase.Betting||game.CanLaunch?game.Bet:0));
        PlayerPrefs.SetInt("pig.tickets",game.TotalTickets);
        PlayerPrefs.SetInt("pig.owned",game.OwnedMask);
        PlayerPrefs.SetInt("pig.ballSkin",(int)game.BallSkin);
        PlayerPrefs.SetInt("pig.cabinetSkin",(int)game.CabinetSkin);
        menuDirty=true;
        UpdatePanel();
        for(int i=0;i<12;i++)lamps[i].color=game.LitChannels[i]?new Color(1,0,0):new Color(.04f,.07f,.09f);
        Debug.Log($"CLUB {game.Phase} chips={game.Chips} bet={game.Bet} x{game.Multiplier} reward={game.PayoutTray}");
    }
    void Press(){
        pressed=Time.time+.12f;
        if(game.Phase==RoundPhase.GameOver)return;
        if(!game.CanStart){
            waitingStart=game.Bet+ramp.Reserved>=PachinkoSession.MinBet &&
                (game.Phase==RoundPhase.Idle||game.Phase==RoundPhase.Betting);
            return;
        }
        waitingStart=false;
        if(!game.StartRound(rng))return;
        stage=Time.time+.35f;sound.Channel();
    }
    void Claim(){
        if(game.Collect()){ClearTray();sound.Card();}
    }
    void Fire(){
        if(!Ready||pull<.04f||!game.Launch())return;
        board.Shoot(pull);Burst();trail.Clear();clock=0;sound.Launch(pull);
    }
    IEnumerator Return(int slot){
        returning=true;
        if(slot>=0){
            sound.Channel();
            if(game.ResolveChannel(slot)){sound.Win();QueuePrize();Celebrate(slot);}else sound.Lose();
        }
        var start=ball.localPosition;
        var bend=new Vector3(start.x,.011f,.26f+.033f*(.25f-start.x)/.52f);
        for(float f=0;f<1;f+=Time.deltaTime/.94f){
            if(slot>=0)ball.localPosition=f<.22f?Vector3.Lerp(start,bend,f/.22f):Vector3.Lerp(bend,wait,(f-.22f)/.78f);
            else ball.localPosition=Vector3.Lerp(start,launch,f);
            yield return null;
        }
        if(slot<0){ball.localPosition=launch;game.Retry();}
        else{ball.localPosition=wait;game.Returned();if(game.PayoutTray==0)ClearTray();}
        returning=false;
    }
    void Update(){
        if(!live)return;
        Controls();
        Effects();
        lever.localPosition=lever0+Vector3.forward*(pull*.055f);
        spring.localScale=new Vector3(1,1,1+pull*.055f/.068f);
        button.localPosition=button0-FeedRamp.Normal*(Time.time<pressed?.005f:0);
        gate.localPosition=gate0-Vector3.up*(Time.time<stage?.028f:0);
        if(game.CanLaunch)ball.localPosition=Vector3.Lerp(wait,launch,1-(stage-Time.time)/.35f);
        AdvanceTable();
    }
}
}
