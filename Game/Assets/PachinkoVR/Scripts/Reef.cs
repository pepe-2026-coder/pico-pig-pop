using System.Collections;
using UnityEngine;
using PachinkoVR.Core;

namespace PachinkoVR.Core {
public sealed partial class PachinkoSession {
    internal int ReefReward(int fish,int tickets){
        PayoutTray+=System.Math.Min(fish,int.MaxValue-TotalBalls);
        int n=System.Math.Min(tickets,int.MaxValue-TotalTickets);
        PendingTickets+=n;
        Changed?.Invoke();
        return n;
    }
}
}
namespace PachinkoVR {
internal sealed class Reef {
    internal readonly Vector2[] pos=new Vector2[5];
    internal readonly float[] vx=new float[5];
    internal int gone,quality,lane,miss;
    internal bool tagged;
    internal float cooldown=90,shell,time;
    float turtleClock;
    internal Vector2 Box=>new Vector2(-.225f+.042f*lane,.122f);
    static readonly int[,] thresholds={{55,82,93,98,99},{35,60,78,90,97},{15,30,50,70,88}};
    internal static int Loot(int q,int roll){
        for(int i=0;i<5;i++)if(roll<thresholds[q-1,i])return i;
        return 5;
    }
    internal void Begin(System.Random random){
        gone=0;
        if(quality!=0||cooldown>0||random.Next(100)>=20)return;
        int r=random.Next(100);
        quality=r<70?1:r<95?2:3;
        lane=random.Next(1,10);
    }
    internal void Advance(float dt,bool playing){
        if(playing)cooldown=Mathf.Max(0,cooldown-dt);
        time+=dt;
        shell=Mathf.Max(0,shell-dt);
        if(shell==0)turtleClock+=dt;
        for(int i=0;i<5;i++){
            bool turtle=i==4;
            float speed=turtle?.36f:.52f+i*.071f;
            float t=(turtle?turtleClock:time)*speed+i*2.34f+.38f;
            pos[i]=new Vector2(.21f*Mathf.Sin(t),-.158f+i*.056f);
            vx[i]=turtle&&shell>0?0:.21f*speed*Mathf.Cos(t);
        }
    }
    // Moving disks and a rounded rectangle use the table's own 2 ms time step.
    static bool Bounce(Table b,Vector2 delta,float radius,float speed){
        float r=Table.BallRadius+radius;
        if(delta.sqrMagnitude>=r*r)return false;
        float d=delta.magnitude;
        var n=d<1e-6f?Vector2.down:delta/d;
        b.p+=n*(r-d);
        float approach=-Vector2.Dot(b.v-new Vector2(speed,0),n);
        if(approach<=0)return false;
        b.impact=Mathf.Max(b.impact,approach);
        b.v+=n*(1.64f*approach);
        if(n.y<-.45f&&b.v.sqrMagnitude<.0324f){
            b.v.x+=n.x<0?-.23f:.23f;
            b.v.y=Mathf.Min(b.v.y,-.15f);
        }
        return true;
    }
    Vector2 anchor;
    float anchorAge;
    int nudges;
    internal int Touch(Table b){
        // A ball wedged among pins can oscillate without clearing a single row.
        // Apply a brief mechanical nudge only after sustained confinement.
        if(b.age<=.002f||b.age<anchorAge||(b.p-anchor).sqrMagnitude>.035f*.035f){
            anchor=b.p;anchorAge=b.age;nudges=0;
        }else if(b.age-anchorAge>1.35f&&b.p.x<.24f&&b.p.y>-.2f&&b.p.y<.18f){
            float side=b.p.x>0?-1:1;
            if((nudges++&1)!=0)side=-side;
            b.v=new Vector2(side*.32f,-.21f);
            anchorAge=b.age;anchor=b.p;
        }
        for(int i=0;i<5;i++){
            if((gone&(1<<i))!=0)continue;
            if(!Bounce(b,b.p-pos[i],i==4?.013f:.010f,vx[i]))continue;
            if(i==4){
                if(shell<=0){shell=3;vx[i]=0;}
            }else{
                gone|=1<<i;
                return 1;
            }
        }
        if(quality!=0){
            var d=b.p-Box;
            d.x-=Mathf.Clamp(d.x,-.008f,.008f);
            if(Bounce(b,d,.009f,0))tagged=true;
        }
        return 0;
    }
    // Only a valid channel consumes a miss or opens a tagged chest.
    internal int Settle(System.Random random){
        if(quality==0)return -1;
        if(!tagged&&++miss<3)return -1;
        int n=tagged?Loot(quality,random.Next(100)):-1;
        miss=quality=0;tagged=false;cooldown=90;
        return n;
    }
}

public partial class PachinkoPrototype {
    Reef reef;
    ReefView reefView;
    readonly System.Random reefRandom=new System.Random();
    bool diving,revealing;
    void SaveReef(){
        if(reef==null)return;
        PlayerPrefs.SetInt("pig.reef",reef.quality+4*reef.lane+64*reef.miss);
        PlayerPrefs.SetFloat("pig.reefDelay",reef.cooldown);
    }
    void ReefFrame(float dt){
        bool active=game.CabinetSkin==Good.Aquarium;
        if(!active){reefView?.Hide();return;}
        if(reef==null){
            int state=PlayerPrefs.GetInt("pig.reef");
            reef=new Reef{quality=state&3,lane=(state>>2)&15,miss=(state>>6)&3,
                cooldown=Mathf.Clamp(PlayerPrefs.GetFloat("pig.reefDelay",90),0,90)};
            reefView=new ReefView(ball.parent,root);
        }
        if(revealing)return;
        if(run!=null||TutorialDoor){reefView.HideBoard();return;}
        if(!PauseBonus&&!InFlight)reef.Advance(dt,false);
        reefView.Draw(reef);
    }
    void BeginReef(){
        diving=game.CabinetSkin==Good.Aquarium&&!TutorialDoor;
        if(!diving)return;
        ReefFrame(0);
        reef.Begin(reefRandom);SaveReef();
    }
    void ReefStep(Table table,bool flying){
        if(!diving)return;
        reef.Advance(.002f,!PauseBonus);
        if(flying&&reef.Touch(table)>0){
            game.ReefReward(1,0);queued++;sound.Card();
        }
    }
    IEnumerator FinishReef(){
        if(!diving)yield break;
        diving=false;
        int q=reef.quality,n=reef.Settle(reefRandom);
        SaveReef();
        if(n<0)yield break;
        revealing=true;
        int count=game.ReefReward(0,n);
        for(int i=0;i<count;i++)EnqueuePrint((PachinkoSession.Print)reefRandom.Next(4));
        PlayerPrefs.Save();
        while(run!=null||PauseBonus){reefView.HideBoard();yield return null;}
        sound.Unlock();
        for(float t=0;t<1.5f;t+=Time.deltaTime){
            while(PauseBonus)yield return null;
            reefView.Open(reef,q,n,t);
            yield return null;
        }
        reefView.Draw(reef);
        revealing=false;
    }
}
}
