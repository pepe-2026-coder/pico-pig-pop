#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEngine;
using PachinkoVR.Core;
using UnityEditor;
using ByteDance.PICO.XR;

namespace PachinkoVR.EditorTools {
public static class ShopChecks {
    static void Require(bool result,string message){
        if(!result)throw new System.Exception("Shop: "+message);
    }
    static void TestVouchers(){
        var goods=PachinkoSession.Shelves.SelectMany(x=>x).ToArray();
        Require(goods.Length==23&&goods.Distinct().Count()==goods.Length&&goods.All(id=>PachinkoSession.Cost(id)>0),"all goods have prices");
        foreach(var shelf in PachinkoSession.Shelves)Require(shelf.SequenceEqual(shelf.OrderBy(PachinkoSession.Cost)),"price order");
        Require(PachinkoSession.Shelves[(int)Shelf.Ball].Select(PachinkoSession.Cost)
            .SequenceEqual(new[]{5,10,20,30,45,60,80,100}),"ball ticket ladder");
        var real=new VoucherBook(Resources.Load<TextAsset>("GiftCodes").bytes);
        Require(!real.Find("0000000000000000",out _,out _),"no placeholder code");
        // Synthetic fixtures only. No production codes are stored in tests.
        var data=new MemoryStream();
        var writer=new BinaryWriter(data);
        writer.Write(System.Text.Encoding.ASCII.GetBytes(VoucherBook.Magic));
        string Code(int n)=>n.ToString("D16");
        void Add(int n,int reward){writer.Write(VoucherBook.Digest(Code(n)));writer.Write((short)reward);}
        Add(100,1000);
        foreach(var id in goods)Add((int)id,-(int)id);
        Add(101,-(int)Good.Hoof);Add(102,-63);
        var book=new VoucherBook(data.ToArray());
        var used=new System.Collections.Generic.HashSet<string>();
        var g=new PachinkoSession();g.Restore(30,5);g.SnowTicket();
        int value;
        VoucherResult Use(string text)=>g.RedeemCode(book,text,used.Contains,key=>used.Add(key),out value);
        Require(Use("bad")==VoucherResult.Invalid&&Use(Code(102))==VoucherResult.Invalid&&used.Count==0,"invalid claim");
        Require(Use(Code(100))==VoucherResult.Tickets&&g.Tickets==1005&&g.PendingTickets==1,"credit without sweeping glass");
        foreach(var id in goods)Require(Use(Code((int)id))==VoucherResult.Item&&g.Owned(id)&&!g.Wearing(id),"claim "+id);
        Require(Use(Code(101))==VoucherResult.Owned&&used.Count==24&&g.Tickets==1005,"duplicate item");
        var copy=new PachinkoSession();copy.RestoreShop(g.OwnedMask,g.BallSkin,g.CabinetSkin,g.HandSkin);
        copy.Restore(30,g.TotalTickets);g=copy;
        Require(Use(Code(100))==VoucherResult.Used&&Use(Code(1))==VoucherResult.Used&&g.TotalTickets==1006,"redeem after reload");
        used.Clear();g=new PachinkoSession();g.Restore(30,int.MaxValue-5);
        Require(Use(Code(100))==VoucherResult.Full&&used.Count==0,"overflow");
        g.Restore(30,0);Require(Use(Code(100))==VoucherResult.Tickets&&g.Tickets==1000,"independent save");
        Debug.Log("PIG redeem OK 23 goods, tickets, malformed, duplicate, restore, pending, overflow");
    }
    public static void Run(){
        TestVouchers();
        int count=0;
        var session=new PachinkoSession();
        Require(!session.Owned(Good.Noel)&&!session.ToggleSkin(Good.Noel),"not owned");
        Require(!session.Unlock(Good.Original)&&!session.Unlock((Good)123),"invalid");
        foreach(var tab in PachinkoSession.Shelves)foreach(var id in tab){
            int cost=PachinkoSession.Cost(id);
            var s=new PachinkoSession();
            if(cost>0){
                s.Restore(4,cost-1);
                Require(!s.Unlock(id)&&s.TotalTickets==cost-1&&!s.Owned(id),"insufficient");
            }
            s.Restore(4,cost);
            int changed=0;
            s.Changed+=()=>changed++;
            Require(s.Unlock(id)&&s.Owned(id)&&s.TotalTickets==0&&s.CanRefill,"single debit");
            Require(!s.Unlock(id)&&changed==1&&s.Chips==4,"duplicate");
            bool skin=!PachinkoSession.IsPrize(id);
            Require(s.ToggleSkin(id)==skin&&s.Wearing(id)==skin,"equip");
            var restored=new PachinkoSession();
            restored.RestoreShop(s.OwnedMask,s.BallSkin,s.CabinetSkin,s.HandSkin);
            Require(restored.Owned(id)&&restored.Wearing(id)==skin,"restore");
            Require(restored.ToggleSkin(id)==skin&&!restored.Wearing(id),"reset");
            count++;
        }
        session.RestoreShop(0,Good.Peppermint,Good.Noel);
        Require(session.BallSkin==Good.Original&&session.CabinetSkin==Good.Original,"unowned restore");
        int Cost(Good id)=>PachinkoSession.Cost(id);
        session.Restore(100,Cost(Good.Noel)+Cost(Good.Cocoa)+Cost(Good.Aurora)+Cost(Good.Hoof)-3);
        for(int i=0;i<75;i++)session.FeedChip();
        session.StartRound(new System.Random(7));session.Launch();
        Require(session.ResolveChannel(System.Array.IndexOf(session.LitChannels,true))&&session.PendingTickets==5,"fixture");
        Require(session.Unlock(Good.Noel)&&session.PendingTickets==5,"preserve tray");
        Require(session.Unlock(Good.Cocoa)&&session.PendingTickets==5,"preserve pending");
        Require(session.Unlock(Good.Aurora)&&session.PendingTickets==5,"spend wallet first");
        Require(session.ToggleSkin(Good.Noel)&&session.ToggleSkin(Good.Aurora)&&session.Wearing(Good.Noel),"independent skins");
        Require(session.Unlock(Good.Hoof)&&session.ToggleSkin(Good.Hoof)&&session.Wearing(Good.Hoof)&&
            session.Wearing(Good.Noel)&&session.Wearing(Good.Aurora)&&session.Tickets==2&&session.PendingTickets==0&&!session.CollectTickets(),"independent hand skin");
        session.RestoreShop(session.OwnedMask,session.BallSkin,session.CabinetSkin);
        Require(session.HandSkin==Good.Original&&session.Wearing(Good.Aurora),"older save without hand skin");
        Require(session.RedeemOne()&&session.Chips==35&&session.TotalTickets==1&&session.Phase==RoundPhase.Payout,"wallet coexistence");
        var collection=new PachinkoSession();
        collection.Restore(30,Cost(Good.Hoof)+Cost(Good.SantaGlove)+Cost(Good.Skull)+Cost(Good.Skeleton));
        foreach(var id in new[]{Good.Hoof,Good.SantaGlove,Good.Skull,Good.Skeleton}){
            Require(collection.Unlock(id)&&!collection.Wearing(id)&&collection.ToggleSkin(id),"opt-in "+id);
        }
        Require(collection.Wearing(Good.Skull)&&collection.Wearing(Good.Skeleton)&&
            !collection.Wearing(Good.Hoof)&&!collection.Wearing(Good.SantaGlove)&&collection.TotalTickets==0,"skin switch");
        Require(collection.ToggleSkin(Good.SantaGlove)&&collection.Wearing(Good.Skull)&&
            !collection.Wearing(Good.Skeleton),"switch back");
        Debug.Log("PIG shop OK "+count+" goods: positive prices, insufficient, duplicate, equip, restore, pending, wallet");
        ShopPace.Run();
        PachinkoPrototype.TestStarRun();
        Require(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("Gift")),"shader");
        Require(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("CabinetSpace")),"space shader");
        var splash=Resources.Load<Texture2D>("Loading");
        Require(splash&&splash.width==1024&&splash.height==1024&&PXR_Settings.GetSettings().systemSplashScreen==splash,"PICO splash");
        Require(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("LoadingOverlay")),"loading shader");
        if(Application.isBatchMode&&SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)Preview();
    }
    public static void Preview(){
        Directory.CreateDirectory("Build");
        var stage=new GameObject("Shop checks");
        var art=new ShopArt();
        var menu=new ShopMenu(art,stage.transform);
        var rt=RenderTexture.GetTemporary(1280,880,24,RenderTextureFormat.ARGB32);
        var prev=RenderTexture.active;
        try{
            var camera=new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(stage.transform,false);
            camera.targetTexture=rt;camera.enabled=false;camera.nearClipPlane=.015f;camera.farClipPlane=5;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.1f,.065f,.18f);
            camera.cullingMask=1<<29;camera.fieldOfView=41;
            var light=new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(stage.transform,false);light.type=LightType.Directional;
            light.transform.localRotation=Quaternion.Euler(47,12,0);light.intensity=1;light.cullingMask=1<<29;
            menu.panel.gameObject.SetActive(true);
            menu.panel.localPosition=Vector3.forward*.62f;
            stage.transform.position=Vector3.up*20;
            void Save(string id){
                foreach(var tr in stage.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=29;
                // Batch previews share one editor frame. Bake each pose explicitly so the
                // second Render() never reuses the first pose's skinning buffer.
                var skins=stage.GetComponentsInChildren<SkinnedMeshRenderer>().Where(v=>v.enabled&&v.sharedMesh).ToArray();
                var baked=new MeshFilter[skins.Length];
                try{
                    for(int i=0;i<skins.Length;i++){
                        var skin=skins[i];
                        var obj=new GameObject("Preview pose"){layer=29};
                        obj.transform.SetParent(skin.transform,false);
                        var filter=baked[i]=obj.AddComponent<MeshFilter>();
                        filter.sharedMesh=new Mesh();
                        skin.BakeMesh(filter.sharedMesh,false);
                        // BakeMesh already includes the uniformly scaled shop parent.
                        obj.transform.localScale=Vector3.one/skin.transform.lossyScale.x;
                        obj.AddComponent<MeshRenderer>().sharedMaterial=skin.sharedMaterial;
                        skin.enabled=false;
                    }
                    camera.Render();
                }finally{
                    for(int i=0;i<skins.Length;i++){
                        skins[i].enabled=true;
                        if(!baked[i])continue;
                        Object.DestroyImmediate(baked[i].sharedMesh);
                        Object.DestroyImmediate(baked[i].gameObject);
                    }
                }
                RenderTexture.active=rt;
                var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();
                File.WriteAllBytes("Build/"+id+".png",t.EncodeToPNG());
                Object.DestroyImmediate(t);
            }
            var s=new PachinkoSession();s.Restore(30,1500);
            menu.Guide=true;menu.Draw(s);Save("Guide");
            using(var loading=new LoadingScreen(camera.transform)){
                camera.fieldOfView=58;
                Save("Loading");
                loading.Fade(.5f);Save("LoadingFade");
                camera.fieldOfView=41;
            }
            var ink=menu.panel.Find("Panel controls");
            Require(ink.localPosition.z<-.001f&&ink.GetComponent<Renderer>().sharedMaterial.GetInt("_WriteDepth")==0
                &&menu.panel.GetComponent<Renderer>().sharedMaterial.GetInt("_WriteDepth")==1,"separate label depth");
            var headAim=ShopMenu.At(372,355);
            Require(menu.GuideTarget(headAim)==ShopMenu.Button.Main&&menu.GuideTarget(ShopMenu.At(560,35))==ShopMenu.Button.Close&&
                menu.GuideTarget(ShopMenu.At(110,355))==ShopMenu.Button.None,"head-only guide exits");
            var ring=menu.panel.Find("Guide ring");
            var cursor=menu.panel.Find("guideCursor");
            menu.AimGuide(ShopMenu.At(269,55),true,0);
            Require(cursor.gameObject.activeSelf&&!ring.gameObject.activeSelf,"reading pointer");
            Save("GuideRead");
            menu.Hover=ShopMenu.Button.Main;menu.Draw(s);
            menu.AimGuide(headAim,true,.68f);
            Require(!cursor.gameObject.activeSelf&&ring.gameObject.activeSelf&&ring.localPosition.x<.1f,"keep text clear");
            Save("GuideAim");
            var angle=ring.GetComponent<MeshFilter>().sharedMesh.triangles.Length;
            menu.AimGuide(ShopMenu.At(512,350),true,.92f);
            Require(ring.GetComponent<MeshFilter>().sharedMesh.triangles.Length>angle,"advancing ring");
            menu.Hover=ShopMenu.Button.Close;menu.Draw(s);
            menu.AimGuide(ShopMenu.At(560,35),true,.5f);Save("GuideClose");
            Require(ring.localPosition.x>.25f,"close button rim");
            menu.Hover=ShopMenu.Button.None;menu.AimGuide(Vector3.zero,false,0);
            Require(!cursor.gameObject.activeSelf&&!ring.gameObject.activeSelf,"hidden on exit");
            Require(menu.Hit(ShopMenu.At(48,354))==ShopMenu.Button.Check,"check");
            Require(menu.Hit(ShopMenu.At(342,35))==ShopMenu.Button.None,"no MR in guide");
            menu.Guide=false;
            menu.Home=true;menu.ShowModels();menu.Draw(s);Save("GameMenu");
            Require(menu.Hit(ShopMenu.At(300,123))==ShopMenu.Button.Speed,"feed speed target");
            menu.Home=false;
            Require(menu.Hit(ShopMenu.At(210,35))==ShopMenu.Button.Vip,"VIP entry");
            menu.Vip=true;menu.ShowModels();menu.Draw(s);Save("VipCards");
            Require(menu.Hit(ShopMenu.At(453,352))==ShopMenu.Button.Upgrade&&menu.Hit(ShopMenu.At(471,35))==ShopMenu.Button.Store,"VIP controls");
            s.RestoreProgress(5,3);menu.Draw(s);Save("VipCrown");
            menu.Vip=false;menu.Home=true;menu.Draw(s);Save("ExchangeCrown");
            s.RestoreProgress(0,0);menu.Draw(s);
            ShopMenu.Button Hit(float x,float y)=>menu.Hit(ShopMenu.At(x,y));
            Require(Hit(156,153)==ShopMenu.Button.None&&Hit(444,153)==ShopMenu.Button.None,"portal requires ball");
            Require(Hit(300,153)==ShopMenu.Button.Speed&&Hit(300,311)==ShopMenu.Button.None,"safe space");
            Require(Hit(102,311)==ShopMenu.Button.Store,"store link");
            Require(Hit(230,35)==ShopMenu.Button.ToggleMR&&Hit(435,35)==ShopMenu.Button.ToggleMR,"MR label and switch");
            Require(Hit(475,35)==ShopMenu.Button.None,"gap before help");
            menu.MixedReality=false;menu.Hover=ShopMenu.Button.ToggleMR;menu.Draw(s);Save("GameMenuVR");
            menu.MixedReality=true;menu.Hover=ShopMenu.Button.None;
            Require(Hit(242,277)==ShopMenu.Button.MusicMute&&Hit(324,277)==ShopMenu.Button.MusicDown&&Hit(547,277)==ShopMenu.Button.MusicUp,"music controls");
            Require(Hit(242,345)==ShopMenu.Button.FxMute&&Hit(324,345)==ShopMenu.Button.FxDown&&Hit(547,345)==ShopMenu.Button.FxUp,"effects controls");
            Require(PachinkoAudio.NextLevel(0,7,0)==7&&PachinkoAudio.NextLevel(7,7,0)==0,"mute restore");
            Require(PachinkoAudio.NextLevel(10,7,1)==10&&PachinkoAudio.NextLevel(0,7,-1)==0,"volume bounds");
            for(int k=0;k<=10;k++){menu.MusicLevel=k;menu.FxLevel=10-k;menu.Draw(s);}
            var loop=Resources.Load<AudioClip>("Gifts/ClassicSwing");
            Require(loop&&Mathf.Abs(loop.length-80)<.05f,"classic music");
            Debug.Log("PIG mixer OK levels 0-100, independent buttons, mute and restore, 80s loop");
            Require(Hit(510,35)==ShopMenu.Button.Help&&Hit(560,35)==ShopMenu.Button.Close,"home nav");
            menu.Racing=true;menu.FxLevel=0;menu.MusicLevel=10;menu.Draw(s);Save("RushPaused");
            Require(Hit(444,153)==ShopMenu.Button.None&&Hit(300,203)==ShopMenu.Button.Resume,"resume only");
            menu.Home=menu.Racing=false;menu.FxLevel=8;menu.MusicLevel=6;menu.Hover=ShopMenu.Button.None;
            Require(Hit(510,35)==ShopMenu.Button.Home,"shop back");
            Require(Hit(299,35)==ShopMenu.Button.Voucher,"code entry");
            menu.CodePage(true);menu.Draw(s);Save("GiftEntry");
            Require(Hit(445,346)==ShopMenu.Button.None&&Hit(452,35)==ShopMenu.Button.Store,"incomplete code");
            for(int k=0;k<16;k++){
                var b=Hit(96+102*(k%5),207+66*((k%10)/5));
                Require(b==ShopMenu.Button.Key0+(k+1)%10,"key "+k);
                menu.TypeDigit(b);
            }
            Require(menu.Digits=="1234567890123456"&&Hit(445,346)==ShopMenu.Button.Submit,"complete code");
            menu.Hover=ShopMenu.Button.Submit;menu.Draw(s);Save("GiftCode");
            menu.TypeDigit(Hit(241,346));Require(menu.Digits.Length==15,"erase");
            menu.TypeDigit(Hit(109,346));Require(menu.Digits.Length==0,"clear");
            menu.Hover=ShopMenu.Button.None;menu.Result=VoucherResult.Tickets;menu.Reward=1000;menu.Draw(s);Save("GiftTickets");
            menu.Result=VoucherResult.Item;menu.Reward=(int)Good.SantaGlove;menu.Draw(s);Save("GiftItem");
            foreach(VoucherResult result in System.Enum.GetValues(typeof(VoucherResult))){menu.Result=result;menu.Draw(s);}
            menu.CodePage(false);
            Require(Hit(342,35)==ShopMenu.Button.None,"no MR in shop");
            Require(menu.Hit(ShopMenu.At(151,343))==ShopMenu.Button.Main,"main");
            Require(menu.Hit(ShopMenu.At(561,35))==ShopMenu.Button.Close,"close");
            for(int tab=0;tab<PachinkoSession.Shelves.Length;tab++){
                Require(Hit(93+tab*138,89)==ShopMenu.Button.Balls+tab,"shop tab "+tab);
                menu.Tab=(Shelf)tab;
                menu.Index=0;
                if(menu.Items.Length>3){
                    Require(menu.Hit(ShopMenu.At(536,356))==ShopMenu.Button.Next,"next");
                    menu.ChangePage(-1);
                    Require(menu.Page==(menu.Items.Length-1)/3,"wrap prev");
                    menu.ChangePage(1);
                    Require(menu.Page==0,"wrap next");
                }
                for(int i=0;i<menu.Items.Length;i++){
                    menu.Index=i;menu.ShowModels();menu.Animate(0,1);
                    Require(menu.Hit(ShopMenu.At(410,158+70*(i%3)))==ShopMenu.Button.First+i%3,"hit row");
                    menu.Draw(s);Save("Shop"+menu.Selected);
                    if(menu.Selected==Good.Snowball){
                        menu.panel.localRotation=Quaternion.Euler(10,24,-3);
                        Save("ShopAngled");
                        menu.panel.localRotation=Quaternion.identity;
                    }
                    if(menu.Tab==Shelf.Hands){
                        menu.Animate(0,3);Save("Shop"+menu.Selected+"Pinch");
                        Require(Hit(440,233)==ShopMenu.Button.Second&&Hit(440,296)==ShopMenu.Button.Third,"hand rows");
                    }
                    if(menu.Selected!=Good.Comet)continue;
                    s.Unlock(menu.Selected);
                    menu.Revealing=true;menu.Draw(s);menu.Animate(.43f,1);Save("Unlock");
                    Require(menu.Hit(ShopMenu.At(151,343))==ShopMenu.Button.None,"unlock lockout");
                    menu.Revealing=false;
                }
            }
            menu.panel.gameObject.SetActive(false);
            var dummy=new GameObject("Test default").AddComponent<SkinnedMeshRenderer>();
            dummy.transform.SetParent(stage.transform,false);
            var l=new HoofView(art,stage.transform,new Renderer[]{dummy});
            var r=new HoofView(art,stage.transform);
            l.root.SetLocalPositionAndRotation(new Vector3(-.094f,-.054f,.409f),Quaternion.Euler(14,162,-14));
            r.root.SetLocalPositionAndRotation(new Vector3(.094f,-.054f,.409f),Quaternion.Euler(14,198,14));
            l.Display(true,0);r.Display(false,0);
            Require(dummy.forceRenderingOff&&!l.root.GetComponentInChildren<Collider>(),"cosmetic only");
            Save("Hooves");
            for(int k=0;k<=20;k++){
                float f=k/20f;
                r.Display(false,f);
                var intended=Vector3.Lerp(new Vector3(.014f,.155f,-.010f),new Vector3(.032f,.105f,-.052f),f);
                Require((r.root.InverseTransformPoint(r.Contact(0))-intended).sqrMagnitude<1e-9f,"index tip");
            }
            Require(Vector3.Distance(r.Contact(0),r.Contact(2))<.012f,"pinch contact");
            r.root.localRotation=Quaternion.Euler(-10,102,17);
            Save("HoofPinch");
            l.Pose(true,Vector3.zero,Vector3.zero,Vector3.zero,default,default,default);
            Require(!l.root.gameObject.activeSelf&&r.root.gameObject.activeSelf,"independent tracking loss");
            l.Display(true,0);l.Equip(false);r.Equip(false);
            Require(!dummy.forceRenderingOff&&!l.root.gameObject.activeSelf,"restore hand rendering");
            Debug.Log("PIG hoof OK both hands, fingertip, pinch, tracking loss, restore");
            foreach(var id in new[]{Good.SantaGlove,Good.Skeleton}){
                var a=new FingerView(id,art,stage.transform,new Renderer[]{dummy});
                var b=new FingerView(id,art,stage.transform);
                a.root.SetLocalPositionAndRotation(new Vector3(-.094f,-.062f,.379f),Quaternion.Euler(10,163,-12));
                b.root.SetLocalPositionAndRotation(new Vector3(.094f,-.062f,.379f),Quaternion.Euler(10,197,12));
                a.Display(true,0);b.Display(false,0);
                var skin=b.root.GetComponentInChildren<SkinnedMeshRenderer>();
                Require(skin&&skin.bones.Length==(id==Good.Skeleton?21:17),"hand bones "+id);
                var probe=new Mesh();
                Require(dummy.forceRenderingOff&&!a.root.GetComponentInChildren<Collider>(),"visual only "+id);
                Save(id.ToString());
                for(int k=0;k<=20;k++){
                    float f=k/20f;
                    b.Display(false,f);
                    Vector3 expected=Vector3.Lerp(new Vector3(.041f,.162f,-.013f),new Vector3(.035f,.103f,-.056f),f);
                    Require((b.root.InverseTransformPoint(b.End(HandJoint.JointIndexTip))-expected).sqrMagnitude<1e-9f,"point "+id);
                    if(k%5==0){
                        skin.BakeMesh(probe,false);
                        var vertices=probe.vertices;
                        foreach(var tip in new[]{HandJoint.JointThumbTip,HandJoint.JointIndexTip,HandJoint.JointLittleTip}){
                            var local=skin.transform.InverseTransformPoint(b.End(tip));
                            Require(vertices.Any(p=>(p-local).sqrMagnitude<.000001f),"skin contact "+tip+" "+id);
                        }
                    }
                }
                Object.DestroyImmediate(probe);
                Require(Vector3.Distance(b.End(HandJoint.JointIndexTip),b.End(HandJoint.JointThumbTip))<.004f,"pinch "+id);
                b.root.localRotation=Quaternion.Euler(-10,112,17);
                Save(id+"Pinch");
                a.LoseTracking();
                Require(!a.root.gameObject.activeSelf&&b.root.gameObject.activeSelf,"lost joint "+id);
                a.Display(true,0);Require(a.root.gameObject.activeSelf,"reacquired "+id);
                a.Equip(false);b.Equip(false);
                Require(!dummy.forceRenderingOff&&!b.root.gameObject.activeSelf,"default hands "+id);
                Debug.Log("PIG fingers OK "+id+" point, pinch, tracking loss, restore");
            }
            var skull=art.Preview(Good.Skull,stage.transform);
            skull.localPosition=new Vector3(0,0,.42f);
            skull.localRotation=Quaternion.Euler(-5,188,0);
            skull.localScale=Vector3.one*.218f;
            Save("Skull");
            skull.localRotation=Quaternion.Euler(0,29,-15);
            Save("SkullBack");
            skull.gameObject.SetActive(false);
            var normal=menu.Sticker("shop",stage.transform);
            var focus=menu.Sticker("shopFocus",stage.transform);
            normal.localPosition=new Vector3(0,.034f,.24f);
            focus.localPosition=new Vector3(0,-.034f,.24f);
            Save("WristFocus");
            normal.gameObject.SetActive(false);
            focus.gameObject.SetActive(false);
            var machine=Object.Instantiate(Resources.Load<GameObject>("Models/PachinkoV2"),stage.transform,false).transform;
            Transform Part(string id)=>machine.GetComponentsInChildren<Transform>(true).First(t=>t.name==id);
            var ball=Part("GameBall");
            var chip=Part("RewardBall").GetComponent<MeshRenderer>();
            var old=chip.sharedMaterial;
            var original=Part("Dashboard").GetComponent<MeshRenderer>().sharedMaterial;
            art.Bind(machine,machine,ball);
            var button=Part("StartButton").localPosition;
            art.Apply(Good.Peppermint,Good.Noel);
            Require(Part("StartButton").localPosition==button && old==chip.sharedMaterial,"controls");
            Part("Glass").GetComponent<Renderer>().sharedMaterial=new Material(Resources.Load<Shader>("Cover"));
            camera.transform.localPosition=new Vector3(.21f,1.64f,-1.99f);
            machine.localRotation=Quaternion.Euler(0,180,0);
            camera.transform.LookAt(stage.transform.position+Vector3.up*.86f);camera.fieldOfView=40;
            Save("Christmas");
            var satin=Resources.Load<Shader>("SatinMetal");
            Require(satin&&!ShaderUtil.ShaderHasError(satin),"metal shader");
            foreach(var theme in new[]{Good.Original,Good.Aquarium,Good.Pirate,Good.Noel}){
                art.Apply(Good.Original,theme);
                Require(Part("PanelSkin").GetComponent<Renderer>().sharedMaterial.shader==satin&&
                    Part("Grip").GetComponent<Renderer>().sharedMaterial.shader==satin&&
                    Part("Dashboard").GetComponent<Renderer>().sharedMaterial.shader!=satin&&
                    Part("Glass").GetComponent<Renderer>().sharedMaterial.shader!=satin&&
                    Part("StartButton").localPosition==button,"metal parts "+theme);
                Save("Satin"+theme);
            }
            CheckSpaces(stage.transform,camera,art,Save);
            stage.AddComponent<PachinkoPrototype>().PreviewRun(machine,camera.transform,menu,art,Save);
            art.Apply(Good.Original,Good.Original);
            Require(Part("Dashboard").GetComponent<MeshRenderer>().sharedMaterial==original,"revert");
            machine.gameObject.SetActive(false);
            camera.transform.localPosition=new Vector3(0,.19f,-.49f);
            camera.transform.LookAt(stage.transform.position+Vector3.up*.08f);
            for(int page=0;page<3;page++){
                var group=new GameObject("Toys");
                group.transform.SetParent(stage.transform,false);
                for(int i=0;i<3;i++){
                    var item=art.Model(PachinkoSession.Shelves[2][page*3+i].ToString(),group.transform);
                    item.localPosition=Vector3.right*(i-1)*.16f;
                    item.localRotation=Quaternion.Euler(0,180,0);
                }
                Save("Prizes"+(page+1));group.SetActive(false);
            }
            camera.targetTexture=null;
            Debug.Log("PIG shop render OK guide, all previews, pagination, reveal, cabinet, prizes");
        }finally{
            RenderTexture.active=prev;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(stage);menu.Dispose();art.Dispose();
        }
    }
    static void CheckSpaces(Transform stage,Camera camera,ShopArt art,System.Action<string> save){
        var anchor=new GameObject("Initial room").transform;
        anchor.SetParent(stage,false);
        anchor.localRotation=Quaternion.Euler(0,180,0);
        var space=new CabinetSpace(anchor,camera);
        var mesh=anchor.GetComponentInChildren<MeshFilter>();
        var renderer=mesh.GetComponent<MeshRenderer>();
        var oldColor=camera.backgroundColor;
        float far=camera.farClipPlane;
        try{
            Require(space.Apply(true,Good.Original)&&!mesh.sharedMesh&&!renderer.enabled&&
                camera.backgroundColor.a==0,"default passthrough without loading scenery");
            camera.farClipPlane=100;
            camera.fieldOfView=78;
            var seen=new System.Collections.Generic.List<Mesh>();
            foreach(var id in new[]{Good.Original}.Concat(PachinkoSession.Shelves[(int)Shelf.Cabinet])){
                art.Apply(Good.Original,id);
                Require(!space.Apply(false,id)&&camera.backgroundColor.a==1&&renderer.enabled,"immersive "+id);
                Require(mesh.sharedMesh&&!seen.Contains(mesh.sharedMesh)&&mesh.sharedMesh.subMeshCount==1,"unique room "+id);
                seen.Add(mesh.sharedMesh);
                Require(!anchor.GetComponentInChildren<Collider>()&&anchor.GetComponentsInChildren<Renderer>().Length==1,"visual only");
                camera.transform.localPosition=new Vector3(0,1.54f,-1.35f);
                camera.transform.localRotation=Quaternion.Euler(8,0,0);
                save("Space"+id);
                camera.transform.localPosition=new Vector3(0,1.55f,-.82f);
                camera.transform.localRotation=Quaternion.Euler(19,0,0);
                save("Space"+id+"Play");
                camera.transform.localRotation=Quaternion.Euler(6,180,0);
                save("Space"+id+"Back");
            }
            var previous=mesh.sharedMesh;
            Require(space.Apply(true,Good.Pirate)&&!renderer.enabled&&camera.backgroundColor.a==0,"return to MR");
            Require(space.Apply(true,Good.Noel)&&!renderer.enabled&&mesh.sharedMesh==previous,"switch cabinet in MR");
            Require(!space.Apply(false,Good.Original)&&mesh.sharedMesh==seen[0],"restore original room");
            Debug.Log("PIG spaces OK passthrough, immersive, cabinet swaps, reset");
        }finally{
            camera.farClipPlane=far;
            camera.backgroundColor=oldColor;
            art.Apply(Good.Peppermint,Good.Noel);
            space.Dispose();
            Object.DestroyImmediate(anchor.gameObject);
        }
    }
}
}
#endif
