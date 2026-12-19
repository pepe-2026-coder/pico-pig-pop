using UnityEngine;
namespace PachinkoVR {
public partial class PachinkoPrototype {
    readonly FeedRamp ramp=new FeedRamp();
    readonly Transform[] rolling=new Transform[FeedRamp.Capacity];
    readonly Transform[] contactShadows=new Transform[FeedRamp.Capacity];
    Material inletSteel,ballShadow;
    float feedClock,nextClink;
    bool waitingStart;
    void InitFeed(){
        inletSteel=Bright(Color.white);
        inletSteel.SetFloat("_Steel",2);
        ballShadow=new Material(Resources.Load<Shader>("BallShadow"));
    }
    void Feed(){
        if(run!=null||!game.CanFeed||game.Chips<=ramp.Reserved)return;
        Vector3? finger=null;
        if(owner!=null&&owner.valid&&action==0)
            finger=root.InverseTransformPoint(owner.tip);
        // Sample on every drop so the stream follows a moving fingertip.
        var p=FeedRamp.Spawn(finger,Random.value,Random.value,Random.value);
        int i=ramp.Drop(p,Mathf.Min(game.BatchSize,game.Chips-ramp.Reserved));
        if(i<0)return;
        nextFeed=Time.time+.17f;
        owner?.Pulse(.12f,.024f);
        if(!rolling[i]){
            var b=rolling[i]=Instantiate(chip,chip.parent);
            b.GetComponent<Renderer>().sharedMaterial=inletSteel;
            var shadow=GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(shadow.GetComponent<Collider>());
            contactShadows[i]=shadow.transform;
            shadow.transform.SetParent(root,false);
            shadow.GetComponent<Renderer>().sharedMaterial=ballShadow;
            shadow.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            shadow.SetActive(false);
        }
        rolling[i].localPosition=p;
        rolling[i].gameObject.SetActive(true);
        Debug.Log($"PIG drop source={(finger.HasValue&&FeedRamp.Above(finger.Value)?"hand":"remote")} p={p.ToString("F3")} active={ramp.Active}");
    }
    void FeedStep(){
        if(ramp.Active==0)return;
        int arrivals=ramp.Step();
        if(arrivals>0&&game.FeedChip(arrivals)){
            ExtraStake();
            sound.Feed();
            if(waitingStart&&game.CanStart)Press();
        }
        if(ramp.Reserved==0)waitingStart=false;
    }
    public static void PlaceShadow(Transform shadow,Vector3 pos){
        var p=FeedRamp.Panel(pos);
        float proximity=Mathf.Clamp01(1-(p.y-FeedRamp.Radius)/.046f);
        p.y=.00042f;
        var contact=FeedRamp.Cabinet(p);
        bool show=(contact-FeedRamp.Mouth).sqrMagnitude>.026f*.026f&&proximity>0&&FeedRamp.Inside(p);
        if(shadow.gameObject.activeSelf!=show)shadow.gameObject.SetActive(show);
        if(!show)return;
        shadow.localPosition=contact;
        shadow.localRotation=Quaternion.FromToRotation(Vector3.back,FeedRamp.Normal);
        shadow.localScale=Vector3.one*(.023f*proximity);
    }
    void DrawFeed(){
        float strongest=0;
        for(int i=0;i<rolling.Length;i++){
            var t=rolling[i];
            if(!t||!t.gameObject.activeSelf)continue;
            var b=ramp.balls[i];var shadow=contactShadows[i];
            if(!b.active){
                t.gameObject.SetActive(false);shadow.gameObject.SetActive(false);continue;
            }
            t.localPosition=b.pos;t.localRotation=b.orientation;
            strongest=Mathf.Max(strongest,b.impact);
            b.impact=0;
            PlaceShadow(shadow,b.pos);
        }
        if(strongest>.19f&&Time.time>=nextClink){
            sound.Inlet(strongest);nextClink=Time.time+.046f;
        }
    }
    // Keep chip admission and the channel sensor on one timeline.
    void AdvanceTable(){
        if(run!=null&&PauseBonus)return;
        feedClock+=Mathf.Min(Time.deltaTime,.05f);
        while(feedClock>=FeedRamp.Dt){
            feedClock-=FeedRamp.Dt;
            FeedStep();
            if(returning||!InFlight)continue;
            clock+=FeedRamp.Dt*(run!=null?3.5f:pace);
            while(clock>=.002f&&!returning&&InFlight){
                clock-=.002f;
                int result=board.Step();
                if(run==null)ReefStep(board,result==-1);
                if(trailSkin==Core.Good.Snowball)tracks.Record(board.p,Time.time);
                HitSnow();
                if(doorVisible&&run==null&&CheckPortal())break;
                var travel=new Vector3(-board.p.x,.011f,board.p.y)-ball.localPosition;
                if(travel.sqrMagnitude>1e-12f)
                    ball.localRotation=Quaternion.AngleAxis(travel.magnitude*Mathf.Rad2Deg/.011f,
                        Vector3.Cross(Vector3.up,travel))*ball.localRotation;
                ball.localPosition=new Vector3(-board.p.x,.011f,board.p.y);
                if(board.impact>.08f && Time.time>tick){sound.Pin(board.impact);Burst();tick=Time.time+.036f;}
                board.impact=0;
                int treasure=result==-1?TreasureSlot(board.p):-1;
                if(treasure>=0)result=treasure;
                if(result!=-1){
                    if(result>=0&&run==null)ramp.CloseBet();
                    StartCoroutine(Return(result,treasure>=0));
                }
            }
        }
        DrawFeed();
    }
}
}
