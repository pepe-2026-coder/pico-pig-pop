#if UNITY_EDITOR
using UnityEngine;
using System.Linq;
#if !PIG_STEAMVR
using ByteDance.PICO.XR;
#endif
using PachinkoVR.Core;
namespace PachinkoVR {
public partial class PachinkoPrototype {
    static void TestSparkBirth(){
        var state=Random.state;
        var holder=new GameObject("Spark frame check");
        try{
            var view=holder.AddComponent<PachinkoPrototype>();
            view.ball=new GameObject("Ball").transform;
            view.ball.SetParent(holder.transform,false);
            view.ball.localPosition=new Vector3(.06f,.39f,-.08f);
            for(int i=0;i<view.sparks.Length;i++){
                var spark=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                spark.SetParent(holder.transform,false);
                view.InitSpark(i,spark);
                if(spark.gameObject.activeSelf||spark.localScale!=Vector3.zero)
                    throw new System.Exception("Uninitialized spark in pool");
            }
            void Spawn(int count){
                int start=view.nextSpark;
                view.Burst(count);
                // Check before the next tick, as the camera sees late impacts.
                for(int i=0;i<count;i++){
                    var spark=view.sparks[(start+i)%view.sparks.Length];
                    var size=spark.localScale;
                    float expected=count>10?.02526f:.011f;
                    if(!spark.gameObject.activeSelf||spark.localPosition!=view.ball.localPosition||
                        !(size.x>0&&size.x<.005f&&size.y==size.x&&Mathf.Abs(size.z-expected)<.0001f))
                        throw new System.Exception("Spark first frame "+count+" size="+size.ToString("F6"));
                }
            }
            Spawn(6);
            view.TickSparks(1f/72);
            Spawn(6);Spawn(6);Spawn(6);
            Spawn(20);Spawn(24);
            view.TickSparks(.35f);
            if(view.sparks.Any(s=>s.gameObject.activeSelf||s.localScale!=Vector3.zero))
                throw new System.Exception("Spark remained visible after expiry");
            Spawn(6);
            Debug.Log("PIG spark first frame OK launch, first pin, portal, prize, reuse");
        }finally{
            UnityEngine.Object.DestroyImmediate(holder);
            Random.state=state;
        }
    }
    public static void TestStarRun(){
        TestSparkBirth();
        void Check(bool pass,string message){if(!pass)throw new System.Exception("Stars: "+message);}
        Check(Hand.Extended(.102f,.06f,false)&&Hand.Extended(.073f,.06f,true)&&
            !Hand.Extended(.055f,.06f,true),"index vs fist");
        Check(!Hand.Curl(.048f,.065f,.48f,false)&&Hand.Curl(.048f,.065f,-.72f,false),"relaxed hand");
#if !PIG_STEAMVR
        Check(!Hand.Tracked(HandLocationStatus.PositionValid)&&
            Hand.Tracked(HandLocationStatus.PositionTracked|HandLocationStatus.PositionValid),"occlusion");
#endif
        foreach(int hz in new[]{60,72,90,120}){
            float dt=1f/hz;
            var pinch=new PinchLatch();
            int edges=0;
            void Gap(float distance,int frames){
                for(int i=0;i<frames;i++)if(pinch.Sample(distance,dt))edges++;
            }
            Gap(.014f,hz/2);
            Check(edges==0&&!pinch.Down,"tracking starts closed");
            Gap(.041f,hz/6);
            for(int n=0;n<hz/3;n++)Check(!pinch.Sample(.012f,dt,false),"unconfirmed close");
            Gap(.041f,hz/6);Gap(.016f,1);Gap(.028f,3);
            Check(edges==0&&!pinch.Down,"single frame brush");
            Gap(.014f,hz/8);
            Check(edges==1&&pinch.Down,"first press");
            Gap(.043f,1);
            Check(pinch.Releasing&&pinch.Down,"suppress feed on first open frame");
            Gap(.014f,hz/3);
            Check(edges==1&&pinch.Down&&!pinch.Releasing,"one frame loss");
            Gap(.041f,hz/6);
            Check(!pinch.Down&&pinch.Open,"released");
            Gap(.014f,hz/6);pinch.Reset();Gap(.014f,hz/6);
            Check(edges==2&&!pinch.Down,"no phantom press after tracking loss");
            var gate=new TouchGate();
            int taps=0;
            void Touch(int id,int frames){
                for(int j=0;j<frames;j++)if(gate.Sample(id,id<0,dt))taps++;
            }
            Touch(1,hz/4);
            Check(taps==0,"panel opens under fingertip");
            Touch(-1,hz/5);Touch(1,2);Touch(2,2);Touch(-1,hz/6);
            Check(taps==0,"swipe");
            Touch(1,hz/3);Touch(2,hz/3);
            Check(taps==1,"held finger and lateral slide");
            Touch(-1,hz/5);Touch(2,hz/3);
            Check(taps==2,"deliberate second tap");
            var finger=new GuideFinger();
            var main=ShopMenu.Button.Main;
            Check(finger.Sample(main,true,false,dt)==ShopMenu.Button.None,"guide brush");
            Check(finger.Sample(ShopMenu.Button.None,false,true,dt)==main,"near pinch independent of gaze");
            for(int i=0;i<hz/4;i++)finger.Sample(ShopMenu.Button.None,false,false,dt);
            Check(finger.Sample(ShopMenu.Button.None,false,true,dt)==ShopMenu.Button.None,"expired pinch");
            for(int i=0;i<hz/6;i++)finger.Sample(main,true,false,dt);
            Check(finger.Sample(main,true,false,dt)==main,"guide press from highlight");
            Check(finger.Sample(ShopMenu.Button.Check,true,true,dt)==ShopMenu.Button.None,"no skip toggle");
            var exit=new GuideExit();
            foreach(var button in new[]{ShopMenu.Button.Main,ShopMenu.Button.Close}){
                for(int i=0;i<hz*2;i++)Check(!exit.Sample(ShopMenu.Button.Check,dt),"never dwell checkbox");
                for(int i=0;i<hz;i++)Check(!exit.Sample(button,dt),"brief glance");
                Check(!exit.Sample(ShopMenu.Button.None,dt)&&exit.Progress==0,"look away");
                Check(!exit.Sample(button,.5f)&&exit.Progress==0,"dwell hitch");
                bool done=false;
                for(int i=0;i<hz*1.25f;i++)done|=exit.Sample(button,dt);
                Check(done&&exit.Target==button,"guide exit with no hands");
            }
            var aim=new SteadyTarget();
            for(int j=0;j<hz/3;j++)Check(!aim.Sample(j%2,dt,.09f),"wandering focus");
            Check(!aim.Sample(5,.8f,.09f),"frame hitch");
            for(int j=0;j<hz/5;j++)aim.Sample(5,dt,.09f);
            Check(aim.Sample(5,dt,.09f),"settled focus");
        }
        Debug.Log("PIG gestures OK 60/72/90/120 Hz");
        Check((DoorGuide)1==DoorGuide.Completed,"preserve old intro saves");
        int spawns=0;
        for(int i=0;i<100;i++){
            double chance=(i+.5)/100.0;
            Check(StarRun.RollDoor(chance,.42,DoorGuide.Fresh,50)==0,"first shot clear");
            Check(StarRun.RollDoor(chance,.42,DoorGuide.AwaitingHit,50)==30,"guarantee until hit");
            if(StarRun.RollDoor(chance,.42,DoorGuide.Completed,50)>0)spawns++;
        }
        Check(spawns==10&&StarRun.RollDoor(.10,0,DoorGuide.Completed,50)==0,"chance after tutorial");
        Check(!Through(new Vector2(.031f,0),Vector2.zero)&&Through(new Vector2(.029f,0),Vector2.zero),"actual contact");
        Check(StarRun.RollDoor(.01,.1,DoorGuide.Completed,50)==10&&StarRun.RollDoor(.02,.3,DoorGuide.Completed,50)==20&&
            StarRun.RollDoor(.03,.8,DoorGuide.Completed,50)==30,"tiers");
        var doorCue=Resources.Load<AudioClip>("Gifts/DoorChime");
        Check(doorCue&&Mathf.Abs(doorCue.length-.89f)<.025f,"door sound");
        var music=Resources.Load<AudioClip>("Gifts/PortalRush");
        Check(music&&Mathf.Abs(music.length-30)<.05f,"music length");
        var routes=new int[12];routes[5]=74;
        foreach(int length in new[]{10,20,30}){
            var test=new StarRun(length,6,5,routes);
            var wallet=new PachinkoSession();
            wallet.Restore(30,0);
            for(int i=0;i<5;i++)wallet.FeedChip();
            wallet.StartRound(new System.Random(5));wallet.Launch();
            int classic=wallet.Potential;
            wallet.ResolveChannel(System.Array.IndexOf(wallet.LitChannels,true));wallet.Returned();
            Check(wallet.PayoutTray==classic&&wallet.Chips==25,"classic won");
            Check(test.Ready&&test.Launch(.74f)>0&&test.Launch(.74f)==0,"instant free shot");
            Check(test.Land(5)&&!test.Land(5),"double credit");
            for(int n=0;n<4;n++){test.Launch(.74f);test.Land(5);}
            test.Tick(9.91f);
            Check(test.Phase==0&&test.Position==5,"fixed target");
            if(length>=20){
                test.Tick(.59f);Check(test.Phase==1&&test.Position>6,"moving");
                if(length==30){
                    test.Tick(10);Check(test.Phase==2,"fast");
                }
            }
            test.Tick(test.Remaining-.04f);
            test.Launch(.74f);test.Tick(.2f);
            Check(!test.Ready&&!test.Done&&!test.Settle(wallet),"wait for buzzer beater");
            Check(test.Land(5)&&test.Done&&test.Launch(.74f)==0,"count final ball");
            Check(test.Settle(wallet)&&!test.Settle(wallet),"single payment");
            Check(wallet.Chips==25&&wallet.PayoutTray==classic+180&&
                wallet.PendingTickets==PachinkoSession.TicketCount(classic)+5,"preserve stake and prize");
        }
        var extra=new PachinkoSession();
        for(int i=0;i<5;i++)extra.FeedChip();
        extra.StartRound(new System.Random(7));extra.Launch();
        extra.FeedChip();extra.FeedChip();
        var bonus=new StarRun(10,extra.Multiplier,extra.Bet,routes);
        extra.ResolveChannel(System.Array.IndexOf(extra.LitChannels,false));extra.Returned();
        bonus.Launch(.74f);bonus.Land(-1);
        Check(bonus.Reward==0&&bonus.Stake==7,"miss and added stake");
        for(int i=0;i<3;i++){bonus.Launch(.74f);bonus.Land(5);}
        bonus.Tick(10);
        Check(bonus.Settle(extra)&&extra.PayoutTray==21*bonus.Multiplier&&extra.Chips==23,"each hit pays full stake");
        Debug.Log("PIG portal OK 10/20/30 seconds, payouts, final shot, music");
    }
    public void PreviewRun(Transform machine,Transform eye,ShopMenu ui,ShopArt models,System.Action<string> save){
        root=machine;head=eye;menu=ui;art=models;
        ball=Node("GameBall");
        for(int i=0;i<12;i++)Node("Light_"+(i+1)).GetComponent<Renderer>().sharedMaterial=lamps[i]=Bright(DarkPocket);
        for(int i=0;i<9;i++)
            fields[i]=Label("Score",new Vector3((1-i%3)*.182f,i<3?1.199f:1.088f,-.345f),.043f);
        fields[9]=Label("Multiplier",Vector3.zero,.03f);
        meter=GameObject.CreatePrimitive(PrimitiveType.Quad).transform;meter.SetParent(root,false);
        meter.localPosition=new Vector3(-.18f,.799f,.535f);
        meter.localScale=new Vector3(.064f,.178f,1);
        gauge=new Material(Resources.Load<Shader>("Power"));
        if(UnityEditor.ShaderUtil.ShaderHasError(gauge.shader))throw new System.Exception("Power shader");
        meter.GetComponent<Renderer>().sharedMaterial=gauge;
        meter.gameObject.SetActive(false);
        powerValue=Label("Power %",Vector3.zero,.017f);
        powerValue.gameObject.SetActive(false);
        InitChallenge();
        var build=BuildRoutes();
        while(build.MoveNext()){}
        int passed=0,introHits=0;
        var intro=new Vector2(.17f,-.266f);
        var sim=new Table();
        for(int p=52;p<=94;p++){
            sim.Shoot(p*.01f);
            bool entered=false;
            int slot;
            do{
                slot=sim.Step();
                entered|=Through(sim.p,intro);
            }while(slot==-1);
            if(entered&&slot>=0)introHits++;
        }
        if(introHits==0||routesFound==0)throw new System.Exception("unreachable portal");
        for(int n=0;n<120;n++){
            var test=new StarRun(30,4,5,routes);
            test.Tick(n*.249f);
            float force=(test.Center+test.Width)*.01f;
            sim.Shoot(test.Launch(force));
            int slot;
            do{slot=sim.Step();}while(slot==-1);
            if(!test.Land(slot))throw new System.Exception("bad route");
            passed++;
        }
        Debug.Log("PIG trajectory OK bonus="+passed+" intro="+introHits+"/43 paths="+routesFound);
        head.localPosition=new Vector3(.05f,1.55f,-1.13f);
        void Look(float y,float z,float fov){
            head.LookAt(machine.TransformPoint(new Vector3(0,y,z)));
            head.GetComponent<Camera>().fieldOfView=fov;
        }
        art.Apply(Good.Original,Good.Aquarium);
        ReefChecks.Run();
        var tank=new ReefView(ball.parent,root);
        var water=new Reef{quality=3,lane=5};
        water.Advance(0,false);tank.Draw(water);
        Look(.847f,.02f,24);save("Aquarium");
        var priorPos=head.localPosition;
        var priorRotation=head.localRotation;
        var priorFov=head.GetComponent<Camera>().fieldOfView;
        var focusFish=ball.parent.Find("Aquarium/Clownfish");
        if(!focusFish)throw new System.Exception("reef fish model");
        head.position=focusFish.position+ball.parent.TransformVector(new Vector3(.01f,.10f,.075f));
        head.LookAt(focusFish.position);
        head.GetComponent<Camera>().fieldOfView=16;
        save("ReefFish");
        head.localPosition=priorPos;head.localRotation=priorRotation;
        head.GetComponent<Camera>().fieldOfView=priorFov;
        tank.Open(water,3,4,.88f);save("AquaLoot");
        tank.Draw(water);Look(.91f,.02f,72);save("AquaMR");
        tank.Dispose();
        // Inspect both wallet paths with the actual sticker geometry and changing VIP levels.
        SetupWallet();
        wallet.position=head.position+head.forward*.33f;
        wallet.rotation=Quaternion.LookRotation(-head.forward,head.up);
        wallet.gameObject.SetActive(true);
        head.GetComponent<Camera>().fieldOfView=37;
        game.Restore(30,2);WalletValues();
        save("PalmRegular");
        game.RestoreProgress(5,0);WalletValues();
        save("PalmCrown");
        game.Restore(30,0);game.SnowTicket();WalletValues();
        if(exchange.gameObject.activeSelf||!collectExchange.gameObject.activeSelf)
            throw new System.Exception("pending-only redemption");
        save("PalmCollectCrown");
        game.CollectTickets();game.RestoreProgress(0,0);
        wallet.gameObject.SetActive(false);
        game.Restore(30,PachinkoSession.Cost(Good.Snowball)+PachinkoSession.Cost(Good.Noel)+
            PachinkoSession.Cost(Good.Pirate)+PachinkoSession.Cost(Good.Sun));
        game.Unlock(Good.Pirate);game.Unlock(Good.Sun);
        game.Unlock(Good.Snowball);game.Unlock(Good.Noel);
        game.ToggleSkin(Good.Snowball);game.ToggleSkin(Good.Noel);
        art.Apply(game.BallSkin,game.CabinetSkin);
        tracks=new SnowTrack(ball.parent);
        Look(.834f,.018f,23);
        sim.Shoot(.75f);
        while(sim.age<6){
            int channel=sim.Step();
            tracks.Record(sim.p,sim.age);
            if(channel!=-1||sim.p.y>-.027f&&sim.p.x<.21f)break;
        }
        tracks.Draw(sim.age);
        ball.localPosition=new Vector3(-sim.p.x,.011f,sim.p.y);
        if(!tracks.Visible||ball.GetComponent<MeshRenderer>().enabled)throw new System.Exception("snow visual");
        save("Powder");
        tracks.Draw(sim.age+1);
        if(tracks.Visible)throw new System.Exception("snow trail lifetime");
        foreach(var id in PachinkoSession.Shelves[(int)Shelf.Ball]){
            art.Apply(id,Good.Noel);
            if(id==Good.Skull){
                var ballRotation=ball.localRotation;
                art.FaceSkull(head.position,1);
                var model=ball.GetComponentsInChildren<MeshRenderer>().Single(v=>v.enabled).transform;
                if(ballRotation!=ball.localRotation||Vector3.Dot(model.forward,(head.position-model.position).normalized)<.99f||
                   model.GetComponentInChildren<Collider>())throw new System.Exception("skull visual only");
            }
            if(ball.GetComponentsInChildren<MeshRenderer>().Length!=1+ (ball.GetComponent<MeshRenderer>().enabled?0:1))
                throw new System.Exception("Duplicate equipped mesh: "+id);
        }
        art.Apply(Good.Original,Good.Noel);
        if(!ball.GetComponent<MeshRenderer>().enabled)throw new System.Exception("Cannot restore ball");
        art.Apply(game.BallSkin,game.CabinetSkin);
        Debug.Log("PIG snow track OK expiry, 8 cosmetic balls, original restored");
        SnowFrame(0);
        var red=walkers[0];var green=walkers[1];
        red.Place(new Vector2(.111f,.010f));green.Place(new Vector2(-.132f,-.046f));
        var snowMeshes=snowStage.GetComponentsInChildren<MeshFilter>(true)
            .Select(m=>(part:m.transform,verts:m.sharedMesh.vertices)).ToArray();
        float lowest=1,highest=0;
        void CheckSnowClearance(){
            foreach(var w in walkers)
                if(w.Alive&&!board.ClearOfPegs(w.At,w.At,SnowFootprint))
                    throw new System.Exception("Walker crossed a pin");
            foreach(var mesh in snowMeshes){
                if(!mesh.part.gameObject.activeInHierarchy)continue;
                var matrix=ball.parent.worldToLocalMatrix*mesh.part.localToWorldMatrix;
                foreach(var v in mesh.verts){
                    float h=matrix.MultiplyPoint3x4(v).y;
                    lowest=Mathf.Min(lowest,h);highest=Mathf.Max(highest,h);
                    if(h<=.0002f||h>=.036f)throw new System.Exception("Snow clearance "+mesh.part.name+" y="+h);
                }
            }
        }
        var start=red.At;
        for(int i=0;i<180;i++){SnowFrame(1f/90);CheckSnowClearance();}
        if(red.At==start||red.At.x<.04f||green.At.x>-.04f)throw new System.Exception("Walker paths");
        red.Place(new Vector2(.111f,.010f));
        Look(.847f,.02f,24);
        ball.localPosition=new Vector3(-red.At.x+.046f,.011f,red.At.y+.04f);
        save("Snowmen");
        var spot=red.At;
        head.LookAt(ball.parent.TransformPoint(new Vector3(-spot.x+.019f,.012f,spot.y+.01f)));
        head.GetComponent<Camera>().fieldOfView=8;
        save("SnowClose");
        Look(.847f,.02f,24);
        // Drive the same collision and ticket code used by a live shot, with
        // a temporary physics scene in the batch editor and no player saves.
        var simulation=Physics.simulationMode;
        try{
            Physics.simulationMode=SimulationMode.Script;
            printer=new TicketPhysics(false);
            cards[0]=Node("Ticket");
            InitPrints();BindSlip(0);
            var cam=head.GetComponent<Camera>();
            var oldPose=head.position;var oldRot=head.rotation;float oldFov=cam.fieldOfView;
            var slip=cards[0];var savedPos=slip.localPosition;var savedRot=slip.localRotation;
            slip.gameObject.SetActive(true);
            slip.SetPositionAndRotation(Vector3.up*15,machine.rotation);
            head.SetPositionAndRotation(slip.position+Vector3.up*.155f,Quaternion.Euler(90,0,0));
            cam.fieldOfView=25;
            for(int variant=0;variant<6;variant++){
                Stamp(0,(PachinkoSession.Print)variant);
                save("Ticket"+variant);
            }
            head.SetPositionAndRotation(oldPose,oldRot);cam.fieldOfView=oldFov;
            slip.SetLocalPositionAndRotation(savedPos,savedRot);
            slip.gameObject.SetActive(false);
            board.v=Vector2.right;
            board.p=spot-Vector2.right*.020f;
            HitSnow();
            if(game.PendingTickets!=0||board.v!=Vector2.right)throw new System.Exception("Snow near miss");
            board.p=spot+Vector2.right*.017f;
            HitSnow();
            if(!red.Alive)throw new System.Exception("Hit while moving away");
            board.p=spot-new Vector2(.016f,.010f);
            board.Step();
            HitSnow();
            var deflected=board.v;
            if(deflected.y>=-.1f||deflected.x<=0||deflected.magnitude>=.99f)
                throw new System.Exception("No glancing deflection: "+deflected);
            HitSnow();
            if(board.v!=deflected)throw new System.Exception("Double impulse");
            if(red.Alive||game.PendingTickets!=1||cardCount!=1||!cards[0].gameObject.activeSelf)
                throw new System.Exception("Snow ticket credit");
            Physics.SyncTransforms();
            for(int step=0;step<55;step++)printer.Simulate();
            var rb=printer.bodies[0];
            cards[0].SetLocalPositionAndRotation(rb.position,rb.rotation);
            for(int frame=0;frame<58;frame++){
                SnowFrame(.01f);CheckSnowClearance();
                if(frame==21)save("SnowBurst");
            }
            if(!game.CollectTickets()||game.CollectTickets()||game.Tickets!=1)
                throw new System.Exception("Collect snow ticket once");
            cards[0].gameObject.SetActive(false);
        }finally{
            printer?.Dispose();printer=null;
            Physics.simulationMode=simulation;
        }
        SnowFrame(5);
        if(red.Alive||!green.Alive)throw new System.Exception("Early return");
        SnowFrame(5);
        if(!red.Alive||Vector2.Distance(red.At,spot)<.059f)throw new System.Exception("Snowman respawn");
        CheckSnowClearance();
        var direct=new Table{p=red.At-Vector2.up*.018f,v=Vector2.up};
        if(!red.Hit(direct)||direct.v.y<=.6f||direct.v.y>=.8f||Mathf.Abs(direct.v.x)>.0001f)
            throw new System.Exception("Snow head-on impulse");
        SnowFrame(11);
        if(highest<.025f)throw new System.Exception("Missing walker geometry");
        Debug.Log($"PIG snow clearance OK {lowest*1000:F2}..{highest*1000:F2} mm, miss, separating, glancing, direct, single impulse");
        board.p=board.v=Vector2.zero;
        game.ToggleSkin(Good.Noel);SnowFrame(0);
        if(snowStage.gameObject.activeSelf)throw new System.Exception("Wrong cabinet");
        game.ToggleSkin(Good.Noel);SnowFrame(0);
        Debug.Log("PIG snow OK two walkers, one drop, cooldown, respawn, cabinet");
        ball.localPosition=launch;
        Look(.88f,.045f,37);
        guide=DoorGuide.Fresh;
        for(int i=0;i<5;i++)game.FeedChip();
        game.StartRound(new System.Random(19));RollPortal();
        if(doorVisible||!game.Launch())throw new System.Exception("First shot must be clear");
        RecordClassicShot();game.Retry();
        if(!OfferOnRetry()||!TutorialDoor||seconds!=30||door!=intro||game.Bet!=5||game.Chips!=25)
            throw new System.Exception("Free door on second launch");
        game.Launch();RecordClassicShot();game.Retry();
        if(OfferOnRetry()||!TutorialDoor||!pointer.gameObject.activeSelf||!guideTip.gameObject.activeSelf)
            throw new System.Exception("Intro lost on retry or chime repeated");
        game.Launch();game.ResolveChannel(2);game.Returned();
        for(int i=0;i<7;i++)game.FeedChip();
        game.StartRound(new System.Random(25));RollPortal();
        if(!TutorialDoor||seconds!=30||door!=intro||factor!=game.Multiplier||game.Bet!=7)
            throw new System.Exception("Intro lost between rounds");
        save("Portal");
        RememberDoor(DoorGuide.Completed);
        if(OfferOnRetry())throw new System.Exception("Repeated tutorial");
        Debug.Log("PIG tutorial OK first shot clear, second free door, retry, new round, old save");
        doorVisible=false;run=new StarRun(30,6,5,routes);
        void Show(string name){
            for(int i=0;i<12;i++)lamps[i].color=Lit(i)?Gold:DarkPocket;
            ModeFaces();RunNumbers();Look(1.05f,0,43);save(name);
        }
        Show("FreeShots");
        if(pointer.gameObject.activeSelf||halo.gameObject.activeSelf||guideTip.gameObject.activeSelf)throw new System.Exception("Guide left on screen");
        for(int i=0;i<6;i++){run.Launch(run.Center*.01f);run.Land(run.Target);}
        run.Tick(13);Show("Moving");
        run.Tick(13.9f);Show("Turbo");
        pull=run.Center*.01f;inZone=true;
        head.localPosition=new Vector3(.08f,1.14f,-1.02f);
        head.LookAt(meter.position);head.GetComponent<Camera>().fieldOfView=32;
        Gauge();save("RushAim");pull=0;Gauge();
        head.localPosition=new Vector3(.05f,1.55f,-1.13f);
        run.Tick(5);run.Settle(new PachinkoSession());
        ModeFaces();RunNumbers();Look(1.16f,-.33f,23);save("RushEnd");
        run=null;
        foreach(var score in fields)score.text="";
        game.ToggleSkin(Good.Pirate);game.ToggleSkin(Good.Sun);
        art.Apply(game.BallSkin,game.CabinetSkin);
        ModeFaces();SnowFrame(0);PirateFrame(0);
        if(snowStage.gameObject.activeSelf||!art.Crew.deck.gameObject.activeSelf||landingCount==0)
            throw new System.Exception("Pirate cabinet switch");
        foreach(var id in new[]{"Wallet","WalletHint","LowBalance","Exchange","CollectExchange","Refill"})
            Node(id).gameObject.SetActive(false);
        head.localPosition=new Vector3(-.86f,1.45f,-2.28f);
        Look(.72f,.02f,48);save("Pirate");
        head.localPosition=new Vector3(-.72f,.43f,-1.22f);
        head.LookAt(machine.TransformPoint(new Vector3(.526f,.096f,.405f)));
        head.GetComponent<Camera>().fieldOfView=33;
        save("PirateCamp");
        PirateFrame(4.1f);PirateFrame(.61f);
        head.localPosition=new Vector3(-.05f,1.52f,-.49f);
        Look(1.44f,-.38f,28);save("Captain");
        PirateFrame(.18f);PirateFrame(.24f);
        if(!volley.Airborne)throw new System.Exception("Cannon not fired");
        head.localPosition=new Vector3(.38f,1.36f,-1.23f);
        Look(1.16f,-.12f,42);save("Cannon");
        PirateFrame(.21f);PirateFrame(.163f);
        if(!volley.Open)throw new System.Exception("No crater");
        head.localPosition=new Vector3(.03f,1.54f,-1.08f);
        Look(.856f,.012f,25);save("Impact");
        PirateFrame(.75f);save("Treasure");
        Vector2 bullseye=volley.Center;
        int oldBalls=game.PayoutTray,oldTickets=game.PendingTickets,won=game.Potential;
        if(!game.Launch()||TreasureSlot(bullseye+Vector2.right*.024f)!=-1)throw new System.Exception("Treasure near miss");
        int hit=TreasureSlot(bullseye);
        if(hit<0||TreasureSlot(bullseye)!=-1||!game.ResolveChannel(hit)||game.ResolveChannel(hit)||
           game.PayoutTray!=oldBalls+won||game.PendingTickets!=oldTickets+PachinkoSession.TicketCount(won))
            throw new System.Exception("Pirate prize must equal one lit channel");
        game.Returned();PirateFrame(.35f);PirateFrame(8);
        if(volley.Open)throw new System.Exception("Crater not consumed");
        PirateFrame(9);PirateFrame(.8f);PirateFrame(.5f);
        if(!volley.Open)throw new System.Exception("Cannon did not reload");
        game.ToggleSkin(Good.Pirate);art.Apply(game.BallSkin,game.CabinetSkin);PirateFrame(0);
        if(art.Crew.deck.gameObject.activeSelf||art.Crew.camp.gameObject.activeSelf)
            throw new System.Exception("Crew visible after changing cabinet");
        Debug.Log("PIG pirate OK paths="+landingCount+" flight, near miss, one payment, cooldown, unequip");
        menu=null;art=null;
    }
}
}
#endif
