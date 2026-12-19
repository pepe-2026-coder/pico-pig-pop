using UnityEngine;
using PachinkoVR.Core;
namespace PachinkoVR.EditorTools {
public static class Checks {
    // Run only in a clean batch scene. Restore the editor physics mode on every exit.
    static void CheckCards(){
        if(!Application.isBatchMode||Object.FindObjectsOfType<Rigidbody>().Length>0)return;
        var mode=Physics.simulationMode;
        TicketPhysics printer=null;
        try{
            Physics.simulationMode=SimulationMode.Script;
            printer=new TicketPhysics(false);
            for(int i=0;i<TicketPhysics.Capacity;i++){
                printer.Drop(i,i);
                Physics.SyncTransforms();
                for(int step=0;step<73;step++)printer.Simulate();
            }
            for(int step=0;step<1000;step++)printer.Simulate();
            foreach(var rb in printer.bodies){
                Vector3 pos=TicketPhysics.OnBoard(rb.position);
                Debug.Log("PIG card "+pos.ToString("F4")+" speed "+rb.velocity.magnitude);
                if(pos.y<.04f||pos.y>.087f||Mathf.Abs(pos.x)>.292f||pos.z<-.29f||pos.z>.32f||rb.velocity.magnitude>.055f)
                    throw new System.Exception("Card off playfield "+pos);
            }
            Debug.Log("PIG 10 drops on glass OK");
            printer.DropSnow(0,new Vector2(.197f,-.063f));
            printer.DropSnow(1,new Vector2(-.197f,.127f));
            Physics.SyncTransforms();
            for(int step=0;step<1000;step++)printer.Simulate();
            for(int i=0;i<2;i++){
                var p=TicketPhysics.OnBoard(printer.bodies[i].position);
                if(p.y<.04f||p.y>.09f||Mathf.Abs(p.x)>.292f||p.z<-.29f||p.z>.32f)
                    throw new System.Exception("Snow ticket off playfield "+p);
            }
            Debug.Log("PIG snow tickets OK on glass");
        } finally {
            if(printer!=null)printer.Dispose();
            Physics.simulationMode=mode;
        }
    }
    public static void CheckFeed(){
        var rng=new System.Random(517);
        float Next()=>(float)rng.NextDouble();
        for(int mode=0;mode<4;mode++){
            var tray=new FeedRamp();
            int accepted=0,launched=0,contacts=0,peak=0,maxWait=0;
            for(int n=0;n<300;n++){
                Vector3? tip=null;
                if(mode==1){
                    float x=Mathf.Lerp(-.174f,.038f,Next());
                    tip=FeedRamp.Cabinet(new Vector3(x,0,Mathf.Lerp(FeedRamp.Rear,FeedRamp.Front(x),Next())))+Vector3.up*(.022f+Next()*.32f);
                }
                if(mode==2)tip=new Vector3(FeedRamp.Mouth.x,.941f,FeedRamp.Mouth.z);
                if(mode==3)tip=new Vector3(.038f,.854f,.29f);
                Vector3 spawn=FeedRamp.Spawn(tip,Next(),Next(),Next());
                if(mode==0&&(Mathf.Abs(spawn.x-FeedRamp.Mouth.x)<.05f||spawn.z>.34f))throw new System.Exception("remote start");
                if(mode==2&&Mathf.Abs(spawn.y-.932f)>.0001f)throw new System.Exception("tip drop");
                // A very low fingertip can share the previous ball's space for a few frames.
                int retry=0;
                while(tray.Drop(spawn)<0){
                    if(++retry>100)throw new System.Exception($"blocked dispenser mode {mode} active={tray.Active} p={spawn}");
                    for(int k=0;k<6;k++)accepted+=tray.Step();
                }
                maxWait=Mathf.Max(retry,maxWait);
                launched++;
                peak=Mathf.Max(peak,tray.Active);
                for(int k=0;k<85;k++)
                    accepted+=tray.Step();
                foreach(var b in tray.balls)if(b.impact>.16f){contacts++;b.impact=0;}
            }
            for(int k=0;k<3100;k++)accepted+=tray.Step();
            Debug.Log($"PIG feed mode={mode} issued={launched} entered={accepted} expired={tray.Expired} peak={peak} contacts={contacts} waitMs={maxWait*12} slowest={tray.Longest:F3}s");
            if(accepted!=launched||tray.Expired!=0||tray.Reserved!=0||tray.Active!=0||launched!=300||mode==0&&contacts<270)throw new System.Exception("feed chute mode "+mode);
        }
        // A lone bead must first move straight downhill. The diagonal rail, not a
        // lateral attraction to the mouth, should then give it horizontal speed.
        var grid=new FeedRamp();
        int samples=0,turns=0;
        for(int ix=0;ix<=16;ix++){
            float x=Mathf.Lerp(FeedRamp.Right+.0001f,FeedRamp.Left-.0001f,ix/16f);
            for(int iz=0;iz<=8;iz++){
                float z=Mathf.Lerp(FeedRamp.Rear+.0001f,FeedRamp.Front(x)-.0001f,iz/8f);
                var surface=new Vector3(x,0,z);
                if(!FeedRamp.Inside(surface))continue;
                var tip=FeedRamp.Cabinet(surface)+Vector3.up*.077f;
                var spawn=FeedRamp.Spawn(tip,0,0,0);
                if(Mathf.Abs(spawn.x-tip.x)>.0082f||Mathf.Abs(spawn.z-tip.z)>.010f)throw new System.Exception("lost fingertip");
                var bead=grid.balls[grid.Drop(spawn)];
                bool front=false;
                int entered=0;
                for(int k=0;k<2000&&bead.active;k++){
                    entered+=grid.Step();
                    if(x<-.115f)continue;
                    if(bead.local.z>FeedRamp.Front(bead.local.x)-.009f)front=true;
                    if(!front&&Mathf.Abs(bead.pos.x-spawn.x)>.0001f)throw new System.Exception("side drift before contact");
                }
                if(entered!=1)throw new System.Exception($"missed single ball at {surface} end={bead.local}");
                if(x>=-.115f){
                    if(!front)throw new System.Exception("missed diagonal edge");
                    turns++;
                }
                samples++;
            }
        }
        Debug.Log($"PIG feed grid={samples} edge turns={turns} slowest={grid.Longest:F3}s");
        var closing=new FeedRamp();
        closing.Drop(FeedRamp.Spawn(null,.5f,.5f,.5f));
        for(int i=0;i<90;i++)if(closing.Step()!=0)throw new System.Exception("early debit");
        closing.CloseBet();
        for(int i=0;i<1600;i++)if(closing.Step()!=0)throw new System.Exception("late bet");
        if(closing.Active!=0||closing.Reserved!=0)throw new System.Exception("reservation");
        Debug.Log("PIG feed accounting OK");
    }
    public static void Run(){
#if PIG_STEAMVR
        PachinkoPrototype.TestStarRun();
#else
        ShopChecks.Run();
#endif
        CheckFeed();
        CheckCards();
        var foil=Resources.Load<Shader>("TicketPrint");
        if(!foil||UnityEditor.ShaderUtil.ShaderHasError(foil)||!Resources.Load<Texture2D>("TicketPrints"))
            throw new System.Exception("Ticket shader or atlas");
        int[] counts=new int[6];
        for(int i=0;i<200;i++)counts[(int)PachinkoSession.Design(i)]++;
        if(string.Join(",",counts)!="47,47,47,47,10,2"||PachinkoSession.TicketCount(29)!=0||PachinkoSession.TicketCount(30)!=1)
            throw new System.Exception("Ticket threshold or odds");
        Debug.Log("PIG ticket designs OK 47/47/47/47/10/2");
        if(!PachinkoPrototype.SideZone(new Vector3(.305f,.76f,.301f))||!PachinkoPrototype.SideZone(new Vector3(-.224f,.8f,.5f))||PachinkoPrototype.SideZone(Vector3.zero))throw new System.Exception("grip region");
        var first=new Pose(new Vector3(.12f,.15f,.8f),Quaternion.identity);
        var pivot=new Vector3(.12f,.91f,.49f);
        for(int i=-180;i<=180;i++){
            var heading=Quaternion.Euler(0,i,0);
            var pose=PachinkoPrototype.FloorPose(first,pivot,Vector3.right+Vector3.up*.35f,
                pivot+new Vector3(.28f,.48f,-.03f),heading*Vector3.right-Vector3.up*.27f);
            if(Mathf.Abs(pose.position.y-.15f)>.00001f||Vector3.Distance(pose.up,Vector3.up)>.00001f||
                Vector3.Distance(pose.forward,heading*Vector3.forward)>.001f)throw new System.Exception("floor lock "+i);
        }
        Debug.Log("PIG upright placement OK 361 yaws");
        var table=new Table();
        int[] slots=new int[13];
        for(int i=1;i<=500;i++){
            table.Shoot(i/500f);
            int result;
            do result=table.Step();while(result==-1);
            slots[result<0?12:result]++;
        }
        Debug.Log("CLUB shots "+string.Join(",",slots));
        var rng=new System.Random(42);
        for(int i=0;i<100;i++){
            var s=new PachinkoSession();
            for(int n=0;n<5;n++)s.FeedChip();
            if(!s.StartRound(rng)||!s.FeedChip()||!s.Launch()||!s.FeedChip())throw new System.Exception("stake");
            int payout=s.Multiplier*7;
            if(!s.ResolveChannel(System.Array.IndexOf(s.LitChannels,true))||s.Collect())throw new System.Exception("settle");
            s.Returned();
            if(s.PendingTickets!=System.Math.Min(5,payout/30)||s.LastReward!=payout||s.LastBet!=7)throw new System.Exception("tickets");
            for(int n=0;n<5;n++)if(!s.FeedChip())throw new System.Exception("pending stake");
            if(!s.StartRound(rng)||!s.Collect()||s.Collect()||s.Chips!=18+payout||!s.CanLaunch)throw new System.Exception("claim");
            int tickets=System.Math.Min(5,payout/30);
            if(s.PendingTickets!=tickets || s.CollectTickets()!=(tickets>0)||s.CollectTickets()||s.Tickets!=tickets)throw new System.Exception("ticket claim");
        }
        foreach(int count in new[]{29,30,59,60,90,120,149,150,180,999})
            if(PachinkoSession.TicketCount(count)!=System.Math.Min(5,count/30))throw new System.Exception("threshold");
        foreach(int amount in new[]{0,1,4,5,6,299,300,301})
        foreach(int count in new[]{0,1,3}){
            var wallet=new PachinkoSession();
            wallet.Restore(amount,count);
            bool free=count==0&&amount<5;
            if(wallet.CanRefill!=free||wallet.Refill()!=free||wallet.TotalBalls!=(free?30:amount)||wallet.Refill()||wallet.TotalTickets!=count)throw new System.Exception("free eligibility");
            for(int i=1;i<=count;i++){
                if(!wallet.RedeemOne()||wallet.Chips!=amount+i*10||wallet.TotalTickets!=count-i||!wallet.CanFeed||wallet.Refill())throw new System.Exception("ticket conversion");
            }
            if(wallet.RedeemOne())throw new System.Exception("negative tickets");
        }
        var rates=new[]{10,15,20,30,40,50};
        for(int tier=0;tier<rates.Length;tier++){
            int rate=rates[tier];
            var trader=new PachinkoSession();
            trader.RestoreProgress(tier,1);trader.Restore(0,2);
            if(trader.BallsPerTicket!=rate||!trader.RedeemOne()||trader.Chips!=rate||trader.Tickets!=1||
                !trader.CanFeed||!trader.RedeemOne()||trader.TotalBalls!=2*rate||trader.RedeemOne())
                throw new System.Exception("VIP exchange "+tier);
            trader.Restore(int.MaxValue-rate,2);
            if(!trader.RedeemOne()||trader.TotalBalls!=int.MaxValue||trader.CanExchange||trader.RedeemOne()||
                trader.Tickets!=1||!trader.FeedChip(5)||trader.CanExchange)
                throw new System.Exception("VIP exchange overflow "+tier);
            var tray=new PachinkoSession();
            tray.RestoreProgress(tier,0);tray.Restore(2,0);tray.SnowTicket();
            if(!tray.CanExchange||tray.CanRedeem||!tray.CollectTickets()||!tray.RedeemOne()||
                tray.Chips!=2+rate||tray.TotalTickets!=0)throw new System.Exception("VIP tray "+tier);
        }
        var member=new PachinkoSession();
        member.Restore(0,2180);
        for(int level=1;level<=5;level++){
            int cash=member.Tickets;
            if(member.UpgradeVip(level+1)||!member.UpgradeVip(level)||member.UpgradeVip(level)||
               member.Tickets!=cash-PachinkoSession.VipPrice(level)||member.BallsPerTicket!=rates[level]||
               member.EarnedTickets(100000)!=PachinkoSession.VipCap(level))throw new System.Exception("VIP upgrade");
            var saved=new PachinkoSession();
            saved.RestoreProgress(member.VipLevel,0);saved.Restore(4,0);
            if(!saved.Refill()||saved.Chips!=PachinkoSession.VipRefill(level)||saved.Refill())throw new System.Exception("VIP refill");
        }
        if(member.Tickets!=0||StarRun.DoorChance(49)!=0||StarRun.DoorChance(50)!=.1||
           StarRun.DoorChance(525)!=.45||StarRun.DoorChance(1000)!=.8||StarRun.DoorChance(1500)!=.8)
            throw new System.Exception("door thresholds");
        Debug.Log("PIG VIP checks OK upgrades, exchanges, caps, refills and portal thresholds");
        var boundary=new PachinkoSession();
        boundary.Restore(5,0);
        for(int n=0;n<5;n++){
            if(!boundary.FeedChip()||boundary.Refill())throw new System.Exception("free during betting");
        }
        if(!boundary.StartRound(rng)||boundary.Refill()||!boundary.Launch()||boundary.Refill())throw new System.Exception("free during play");
        boundary.ResolveChannel(System.Array.IndexOf(boundary.LitChannels,false));
        if(boundary.Refill())throw new System.Exception("free during return");
        boundary.Returned();
        if(!boundary.Refill()||boundary.TotalBalls!=30||!boundary.CanFeed)throw new System.Exception("out of chips");
        Debug.Log("PIG free refill, conversion, stake and settlement guards OK");
        foreach(int amount in new[]{0,1,4,5,6,7,15,30,200,300}){
            var test=new PachinkoSession();
            test.Restore(300,0);
            for(int j=0;j<amount;j++)if(!test.FeedChip())throw new System.Exception("early feed stop at "+j);
            if(test.CanStart!=(amount>=5)||test.StartRound(rng)!=(amount>=5)||test.Bet!=amount||test.Chips!=300-amount||test.StartRound(rng))throw new System.Exception("start threshold "+amount);
        }
        Debug.Log("PIG stake boundary and continuous feed OK");
        var prefab=Resources.Load<GameObject>("Models/PachinkoV2");
#if !PIG_STEAMVR
        PigPreview.Render(prefab);
#endif
        foreach(var t in prefab.GetComponentsInChildren<Transform>())Debug.Log("CLUB model "+t.name+" "+t.localPosition.ToString("F3"));
        Debug.Log("CLUB checks OK");
    }
}
}
