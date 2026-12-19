using UnityEngine;
using PachinkoVR.Core;

namespace PachinkoVR {
public partial class PachinkoPrototype {
    StarRun run;
    readonly System.Random patterns=new System.Random();
    readonly Table forecast=new Table();
    readonly int[] routes=new int[12];
    readonly Vector2[] crossings=new Vector2[43];
    int routesFound,seconds,factor,displaySecond=-1,phaseShown=-1;
    const string FirstDoor="pig.portal.intro";
    DoorGuide guide;
    bool doorVisible,paused;
    Transform halo,pointer,guideTip;
    readonly Transform[] glints=new Transform[4];
    bool TutorialDoor=>doorVisible&&guide==DoorGuide.AwaitingHit;
    void RememberDoor(DoorGuide state){
        if(guide==state)return;
        guide=state;
        if(!Application.isPlaying)return;
        PlayerPrefs.SetInt(FirstDoor,(int)guide);
        PlayerPrefs.Save();
    }
    float resultTime;
    Transform ring,runner,freeBanner;
    TextMesh freeTime;
    readonly Transform[] doorLabel=new Transform[3],phaseLabel=new Transform[3];
    Vector2 door;
    bool PauseBonus=>live&&(paused||menu.Visible||grabbed||wallet.gameObject.activeSelf);
    const float Radius=.030f;
    bool inZone;
    float filteredPull;
    Transform classicTip,aimTip,retryTip,scoreboard,results,instructions;

    readonly Transform[] advice=new Transform[3];
    static readonly Color Gold=new Color(1,.72f,.07f);
    static readonly Color Mint=new Color(.22f,1,.76f);
    bool InFlight=>run!=null?run.Flying:game.Phase==RoundPhase.InPlay;
    bool Lit(int i)=>run!=null?!run.Paid&&run.Target==i:game.LitChannels[i];

    Transform Badge(string id,Vector3 pos,Transform parent=null){
        var badge=menu.Sticker(id,parent?parent:root);
        badge.localPosition=pos;
        badge.localRotation=Quaternion.Euler(0,180,0);
        return badge;
    }
    void InitChallenge(){

        guide=(DoorGuide)PlayerPrefs.GetInt(FirstDoor);
        instructions=Node("Instructions");
        Transform Note(string id,float height){
            var face=Badge(id,FeedRamp.Cabinet(new Vector3(.161f,FeedRamp.Recess+height,.337f)));
            face.localRotation=Quaternion.LookRotation(-FeedRamp.Normal,Vector3.up);
            return face;
        }
        classicTip=Note("classicTip",.002f);
        pirateNote=Note("pirateNote",.002f);
        guideTip=Note("guideTip",.002f);
        aimTip=Note("aimTip",.002f);
        retryTip=Note("retryTip",.002f);
        scoreboard=Badge("raceBoard",new Vector3(0,1.165f,-.346f));
        results=Badge("raceDone",scoreboard.localPosition);
        Transform OnGlass(string id){
            var o=menu.Sticker(id,ball.parent);
            o.localRotation=Quaternion.Euler(90,180,0);
            o.gameObject.SetActive(false);
            return o;
        }
        ring=OnGlass("portalRing");runner=OnGlass("catcher");
        ring.localScale=Vector3.one*.56f;
        halo=OnGlass("portalAura");pointer=OnGlass("doorPointer");
        for(int i=0;i<glints.Length;i++)glints[i]=OnGlass("star");
        for(int i=0;i<3;i++){
            doorLabel[i]=OnGlass("door"+i);
            doorLabel[i].localScale=Vector3.one*.71f;
        }
        for(int i=0;i<3;i++)phaseLabel[i]=Badge("rush"+i,new Vector3(-.14f,1.295f,-.341f));
        freeBanner=Note("freeBanner",.012f);
        freeBanner.localPosition=FeedRamp.Cabinet(new Vector3(-.070f,.027f,.334f));
        freeTime=Label("Rush countdown",Vector3.zero,.027f);
        freeTime.transform.SetParent(freeBanner,false);
        freeTime.transform.localRotation=Quaternion.identity;
        freeTime.transform.localPosition=new Vector3(-.065f,0,-.003f);
        var hints=new[]{"shotShort","readyShot","shotLong"};
        for(int i=0;i<advice.Length;i++){
            advice[i]=menu.Sticker(hints[i],meter);
            advice[i].localPosition=new Vector3(0,.66f,-.002f);
            advice[i].localScale=new Vector3(1/.064f,1/.178f,1);
            advice[i].gameObject.SetActive(false);
        }
        InitFestival();
#if PIG_STEAMVR
        if(pop){
            var miss=menu.Sticker("miss",pop.transform);
            miss.gameObject.SetActive(false);
        }
#endif
        if(Application.isPlaying)StartCoroutine(BuildRoutes());
        ModeFaces();
    }
    void ModeFaces(){
        bool summary=run!=null&&run.Paid;
        instructions.gameObject.SetActive(false);
        bool teach=TutorialDoor&&(game.CanLaunch||game.Phase==RoundPhase.InPlay||!Application.isPlaying);
        guideTip.gameObject.SetActive(teach);
        bool sailing=game.CabinetSkin==Good.Pirate;
        classicTip.gameObject.SetActive(run==null&&!teach&&!sailing);
        pirateNote.gameObject.SetActive(run==null&&!teach&&sailing);
        aimTip.gameObject.SetActive(run!=null&&!summary);
        retryTip.gameObject.SetActive(summary);
        scoreboard.gameObject.SetActive(run!=null&&!summary);
        results.gameObject.SetActive(summary);
        freeBanner.gameObject.SetActive(run!=null&&!summary);
        phaseShown=run==null||summary?-1:run.Phase;
        for(int i=0;i<3;i++)phaseLabel[i].gameObject.SetActive(i==phaseShown);
        DisplayGate();
    }
    // Calibrate once on this device so the guide points to a real trajectory,
    // including on ARM devices whose floating point results may differ from the editor.
    System.Collections.IEnumerator BuildRoutes(){
        int work=0;
        var quickest=new float[12];
        for(int p=52;p<=94;p++){
            forecast.Shoot(p*.01f);
            int result;
            Vector2 crossing=Vector2.zero,landing=Vector2.zero;
            float row=-.046f+.056f*(p%4);
            do{
                if(++work>350&&routesFound>0){work=0;yield return null;}
                result=forecast.Step();
                if(landing==Vector2.zero&&Landing(forecast.p,row))landing=forecast.p;
                if(crossing==Vector2.zero&&Mathf.Abs(forecast.p.x)<.212f&&forecast.p.y>-.16f&&forecast.p.y<-.12f&&forecast.v.y>0)
                    crossing=forecast.p;
            }while(result==-1&&forecast.age<6);
            if(result<0)continue;
            if(routes[result]==0||forecast.age<quickest[result]){
                routes[result]=p;quickest[result]=forecast.age;
            }
            if(landing!=Vector2.zero)landings[landingCount++]=landing;
            if(crossing!=Vector2.zero)crossings[routesFound++]=crossing;
        }

    }
    void RecordClassicShot(){
        if(guide==DoorGuide.Fresh)RememberDoor(DoorGuide.AwaitingHit);
    }
    bool OfferOnRetry(){
        if(guide!=DoorGuide.AwaitingHit||doorVisible)return false;
        RollPortal();
        return true;
    }
    double doorRoll,doorTier;
    void RollPortal(){
        doorRoll=patterns.NextDouble();doorTier=patterns.NextDouble();
        EvaluateDoor();
    }
    // Additional bets extend the threshold against the original draw. Never reroll per chip.
    void ExtraStake(){
        if(run!=null||doorVisible||guide!=DoorGuide.Completed||
           !(game.CanLaunch||game.Phase==RoundPhase.InPlay))return;
        EvaluateDoor();
        if(doorVisible)sound.PortalAppears();
    }
    void EvaluateDoor(){
        seconds=StarRun.RollDoor(doorRoll,doorTier,guide,game.Bet);
        factor=game.Multiplier;
        doorVisible=seconds>0;

        if(!doorVisible)return;
        // The introductory door lies on the upper rail. Later doors sample traversed paths.
        door=TutorialDoor||routesFound==0?new Vector2(.17f,-.266f):crossings[patterns.Next(routesFound)];
        ModeFaces();
    }
    static bool Through(Vector2 p,Vector2 center)=>(p-center).sqrMagnitude<=Radius*Radius;
    bool CheckPortal(){
        if(!Through(board.p,door))return false;
        doorVisible=false;
        ramp.CloseBet();
        Burst(20);sound.Unlock();
        // Hand the plunger to the player on the same frame. Finish the original
        // physics on its own board, outside the timed run's ball and payout.
        Table old=board;board=spare;spare=old;
        StartRun();
        StartCoroutine(ResolveOriginal(old));
        return true;
    }
    System.Collections.IEnumerator ResolveOriginal(Table original){
        int slot=-1;
        while(slot==-1){
            for(int k=0;k<175&&slot==-1;k++){slot=original.Step();ReefStep(original,slot==-1);}
            if(slot==-1)yield return null;
        }
        if(slot<0){game.Retry();yield break;}
        if(game.ResolveChannel(slot)){
            QueuePrize();
            Festival(factor>=6||PlayerPrefs.GetInt(FirstGift)==0);
        }
        if(diving)StartCoroutine(FinishReef());
        game.Returned();
        if(game.PayoutTray==0)ClearTray();
        PlayerPrefs.Save();
    }
    void DisplayGate(){
        if(ring.gameObject.activeSelf!=doorVisible)ring.gameObject.SetActive(doorVisible);
        if(halo.gameObject.activeSelf!=doorVisible){
            halo.gameObject.SetActive(doorVisible);
            foreach(var glint in glints)glint.gameObject.SetActive(doorVisible);
        }
        if(pointer.gameObject.activeSelf!=TutorialDoor)pointer.gameObject.SetActive(TutorialDoor);
        if(doorVisible){
            ring.localPosition=new Vector3(-door.x,.032f,door.y);
            // Only the light breathes. The printed edge and contact radius stay fixed.
            float time=Application.isPlaying?Time.unscaledTime:.27f;
            float pulse=.5f+.5f*Mathf.Sin(time*4.8f);
            ring.localRotation=Quaternion.Euler(90,180,time*54);
            halo.localPosition=ring.localPosition-Vector3.up*.001f;
            halo.localScale=Vector3.one*(.91f+.23f*pulse);
            for(int i=0;i<glints.Length;i++){
                float angle=time*.94f+i*Mathf.PI*.5f;
                float twinkle=.5f+.5f*Mathf.Sin(time*6+i*2.3f);
                glints[i].localPosition=ring.localPosition+new Vector3(.036f*Mathf.Cos(angle),.002f,.036f*Mathf.Sin(angle));
                glints[i].localScale=Vector3.one*(.12f+.52f*twinkle*twinkle);
            }
            if(TutorialDoor){
                pointer.localRotation=Quaternion.Euler(0,180,0);
                pointer.localPosition=ring.localPosition+Vector3.up*(.051f+.009f*pulse);
            }
        }
        for(int i=0;i<3;i++){
            bool show=doorVisible&&seconds==(i+1)*10;
            if(doorLabel[i].gameObject.activeSelf!=show)doorLabel[i].gameObject.SetActive(show);
            if(show)doorLabel[i].localPosition=ring.localPosition+Vector3.up*.001f;
        }
        bool moving=run!=null&&!run.Paid;
        if(runner.gameObject.activeSelf!=moving)runner.gameObject.SetActive(moving);
        if(moving)runner.localPosition=new Vector3(.246f-.042f*run.Position,.034f,.212f);
    }
    void StartRun(){
        doorVisible=false;
        RememberDoor(DoorGuide.Completed);
        Cancel();waitingStart=false;
        run=new StarRun(seconds,factor,game.Bet,routes);
        displaySecond=seconds;stage=0;clock=0;ball.localPosition=launch;
        trail.Clear();
        ModeFaces();UpdatePanel();sound.BeginRush();
        pop.text="+"+seconds+"s";popAt=new Vector3(0,.95f,.08f);
        popStart=Time.time;pop.gameObject.SetActive(true);
    }
    void ExitRun(){
        run=null;stage=0;ball.localPosition=game.CanLaunch?launch:wait;
        ModeFaces();Refresh();
    }
    void BonusFrame(){
        if(run==null){
            if(doorVisible)DisplayGate();
            return;
        }
        sound.PauseRush(PauseBonus);
        if(PauseBonus)return;
        float dt=Time.unscaledDeltaTime;
        if(run.Paid){
            resultTime-=dt;
            if(resultTime<=0)ExitRun();
            return;
        }
        run.Tick(dt,owner!=null&&owner.pinch.Releasing);
        if(run.Remaining<=0&&displaySecond!=0)sound.EndRush();
        if(run.Done&&!returning){FinishRush();return;}
        if(run.Remaining>0&&phaseShown!=run.Phase){
            ModeFaces();sound.Bell(2);
        }
        DisplayGate();
        int remaining=Mathf.CeilToInt(run.Remaining);
        if(remaining!=displaySecond){
            displaySecond=remaining;
            if(remaining>0&&remaining<=5)sound.Countdown(remaining);
            RunNumbers();
        }
    }
    void FinishRush(){
        Cancel();resultTime=5;ball.localPosition=wait;
        int ballsBefore=game.PayoutTray;
        if(!run.Settle(game))return;
        queued+=Mathf.Min(60,game.PayoutTray-ballsBefore); // Limit the animation only.
        QueuePrints();
        ModeFaces();UpdatePanel();
        if(run.Hits>0){sound.Unlock();Festival(false);boxAge=0;}
        else sound.Lose();
        PlayerPrefs.Save();
    }
    void RunNumbers(){
        if(run==null)return;
        bool done=run.Paid;
        fields[0].text=done?"":Mathf.CeilToInt(run.Remaining).ToString()+"s";
        fields[0].characterSize=.052f/8;
        fields[0].color=run.Remaining<=5?new Color(1,.42f,.47f):Mint;
        freeTime.text=fields[0].text;
        freeTime.color=run.Remaining<=5?new Color(1,.46f,.42f):Gold;
        fields[1].text=done?"":run.Hits.ToString();
        fields[2].text=done?"":"x"+run.Multiplier;
        fields[3].text=done?run.Hits.ToString():run.Stake.ToString();
        fields[4].text=done?run.Stake+"x"+run.Multiplier:run.Reward.ToString();
        fields[5].text=done?"+"+run.Reward:run.Duration+"s";
        for(int i=3;i<=5;i++)fields[i].characterSize=.043f/8*Mathf.Min(1,5f/fields[i].text.Length);
        for(int i=6;i<=9;i++)fields[i].text="";
    }
    void AimFeedback(bool show){
        bool active=show&&run!=null;
        float center=active?run.Center*.01f:-1;
        gauge.SetFloat("_Center",center);
        gauge.SetFloat("_Window",active?run.Width*.01f:0);
        int index=!active?-1:run.InBand(pull)?1:pull<center?0:2;
        gauge.SetFloat("_Signal",index==1?1:0);
        gauge.SetFloat("_Charge",1);
        if(index==1&&!inZone)sound.Bell(0);
        inZone=index==1;
        for(int i=0;i<advice.Length;i++)if(advice[i].gameObject.activeSelf!=(i==index))
            advice[i].gameObject.SetActive(i==index);
    }
    void ScoreShot(int slot){
        bool hit=run.Land(slot);
        if(hit){
            Celebrate(slot);pop.text="+"+run.WinValue;
            sound.Bell(Mathf.Min(4,run.Hits));Festival(false);
        }else{
            sound.Lose();popAt=new Vector3(0,.88f,.16f);
            popStart=Time.time;
#if PIG_STEAMVR
            pop.text="";
#else
            pop.text="MISS";
#endif
            pop.gameObject.SetActive(true);
        }
        RunNumbers();
    }
}
}
