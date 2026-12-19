#if UNITY_EDITOR
using UnityEngine;
using System;
namespace PachinkoVR {
internal static class ReefChecks {
    static void Check(bool ok){if(!ok)throw new Exception("Reef invariant");}
    public static void Run(){
        var rand=new System.Random(735);
        var b=new Table();
        var r=new Reef();
        r.Advance(0,false);
        void Strike(Vector2 p){
            b.p=p+Vector2.down*.019f;
            b.v=new Vector2(0,1);
        }
        for(int i=0;i<4;i++){
            Strike(r.pos[i]);Check(r.Touch(b)==1&&b.v.y<0);
            Strike(r.pos[i]);Check(r.Touch(b)==0&&b.v.y==1);
        }
        r.Begin(rand);Check(r.gone==0&&r.quality==0);
        var pos=r.pos[4];Strike(pos);Check(r.Touch(b)==0&&b.v.y<0);
        r.Advance(2,false);Check(r.shell>0&&(r.pos[4]-pos).sqrMagnitude==0);
        Strike(pos);Check(r.Touch(b)==0&&b.v.y<0);
        r.Advance(1.1f,false);Check(r.shell==0&&(r.pos[4]-pos).sqrMagnitude>0);
        r.quality=2;r.lane=4;
        for(int i=0;i<3;i++){
            Strike(r.Box);Check(r.Touch(b)==0&&b.v.y<0&&r.tagged&&r.quality==2);
        }
        Check(r.Settle(rand)>=0&&r.quality==0&&r.Settle(rand)==-1);
        Check(r.cooldown==90);r.Advance(90,true);Check(r.cooldown==0);
        r.quality=1;
        for(int i=0;i<3;i++){Check(r.quality==1);Check(r.Settle(rand)==-1);}
        Check(r.quality==0);
        for(int q=1;q<=3;q++){
            int[] counts=new int[6];
            for(int i=0;i<100;i++)counts[Reef.Loot(q,i)]++;
            Check(counts[0]==75-20*q);
            foreach(int n in counts)Check(n>0);
        }
        int hits=0,fish=0,stuck=0,baseline=0,channels=0;
        for(int j=0;j<900;j++){
            float f=.56f+(float)rand.NextDouble()*.44f;
            r=new Reef{quality=1,lane=1+j%9};r.Advance((float)rand.NextDouble()*20,false);
            b.Shoot(f);
            int slot;
            do{slot=b.Step();r.Advance(.002f,true);if(slot==-1)fish+=r.Touch(b);}while(slot==-1);
            if(r.tagged)hits++;
            if(slot>=0)channels++;
            if(b.age>=14)stuck++;
            b.Shoot(f);while(b.Step()==-1){}
            if(b.age>=14)baseline++;
        }
        Debug.Log("PIG reef samples=900 channels="+channels+" fish="+fish+" chests="+hits+" timedOut="+stuck+" original="+baseline);
        Check(hits>0&&fish>0&&stuck<=baseline+9);
    }
}
}
#endif
