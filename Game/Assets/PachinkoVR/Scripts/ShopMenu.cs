using System;
using System.Collections.Generic;
using UnityEngine;
using PachinkoVR.Core;

namespace PachinkoVR {
// All authored coordinates are in mm, from the upper left. Only rebuild the mesh on a state change.
public sealed class ShopMenu {
    [Serializable] class Tile {public string id;public float x,y,w,h;}
    [Serializable] class Layout {public float extent;public Tile[] items;}
    readonly Dictionary<string,Tile> tiles=new Dictionary<string,Tile>();
    readonly List<Vector3> points=new List<Vector3>();
    readonly List<Vector2> coords=new List<Vector2>();
    readonly List<int> indices=new List<int>();
    readonly List<Mesh> meshes=new List<Mesh>();
    readonly Material atlas;
    readonly float extent;
    readonly ShopArt art;
    readonly Mesh plate,face;
    string drawnPlate;
    readonly Dictionary<Good,Transform> models=new Dictionary<Good,Transform>();
    readonly Transform[] sparks=new Transform[14];
    readonly Transform[] mini=new Transform[3];
    public readonly Transform panel;
    public readonly Transform hint;
    public enum Button { None, Close, Help, Check, Main, Balls, Machines, Prizes, Hands, First, Second, Third, Prev, Next, Home, Resume, Store, MusicMute, MusicDown, MusicUp, FxMute, FxDown, FxUp, ToggleMR, Voucher, Clear, Erase, Submit, Key0, Key1, Key2, Key3, Key4, Key5, Key6, Key7, Key8, Key9, Chinese, Japanese, English, Refill, Recenter, Vip, Upgrade, Speed }
    public bool Vip,ConfirmUpgrade;
    public bool Codes;
    public string Digits="";
    public VoucherResult Result;
    public int Reward;
    public void CodePage(bool show){
        Codes=show;Digits="";Result=VoucherResult.Enter;Reward=0;Hover=Button.None;
        Revealing=false;ShowModels();
    }
    static float KeyX(int i)=>96+i%5*102;
    static float KeyY(int i)=>207+i/5*66;
    Button CodeHit(float x,float y){
        bool In(float cx,float cy,float w,float h)=>Mathf.Abs(x-cx)<=w*.5f&&Mathf.Abs(y-cy)<=h*.5f;
        if(In(452,35,126,52))return Button.Store;
        if(Digits.Length<VoucherBook.Digits)
            for(int i=0;i<10;i++)if(In(KeyX(i),KeyY(i),89,58))return Button.Key0+(i+1)%10;
        if(Digits.Length>0&&In(109,346,112,52))return Button.Clear;
        if(Digits.Length>0&&In(241,346,128,52))return Button.Erase;
        return Digits.Length==VoucherBook.Digits&&In(445,346,202,52)?Button.Submit:Button.None;
    }
    public void TypeDigit(Button key){
        if(key==Button.Clear)Digits="";
        else if(key==Button.Erase&&Digits.Length>0)Digits=Digits.Substring(0,Digits.Length-1);
        else if(key>=Button.Key0&&key<=Button.Key9&&Digits.Length<VoucherBook.Digits)
            Digits+=(char)('0'+(key-Button.Key0));
        Result=VoucherResult.Enter;Reward=0;
    }
    void CodeDraw(){
        void Key(Button key,string name,float x,float y)=>Quad(name+(Hover==key?"Hot":""),x,y);
        Key(Button.Store,"codereturn",452,35);
        for(int i=0;i<Digits.Length;i++)Quad("d"+Digits[i],70+129*(i/4)+24*(i%4),99);
        Quad("claim"+Result,300,153);
        if(Result==VoucherResult.Tickets)Count(Reward,257,153);
        if(Result==VoucherResult.Item)Quad("name"+Reward,254,153);
        for(int i=0;i<10;i++){
            int n=(i+1)%10;
            Key(Button.Key0+n,"pad",KeyX(i),KeyY(i));
            Quad("d"+n,KeyX(i),KeyY(i));
        }
        Key(Button.Clear,"codeclear",109,346);Key(Button.Erase,"codeerase",241,346);
        if(Digits.Length==VoucherBook.Digits)Key(Button.Submit,"codesubmit",445,346);
        else Quad("codeOff",445,346);
    }
    public bool Guide, FromStore, FromHome, Skip, Revealing;
    public bool Home, Racing, MixedReality=true;
    public int MusicLevel=6,FxLevel=8;
    public Shelf Tab;
    public int Index;
    public Good[] Items=>PachinkoSession.Shelves[(int)Tab];
    public Good Selected=>Items[Index];
    public int Page=>Index/3;
    int PageCount=>(Items.Length+2)/3;
    int Rows=>Mathf.Min(3,Items.Length-Page*3);
    Good Row(int i)=>Items[Page*3+i];
    const int RowTop=158,RowGap=70;
    public Button Hover;
    public bool Visible=>panel.gameObject.activeSelf;
    readonly Transform guideCursor,guideProgress,guideGlint;
    readonly Mesh guideArc;
    public Button GuideTarget(Vector3 pos){
        float x=300+pos.x*1000,y=198-pos.y*1000;
        if(Mathf.Abs(x-560)<34&&Mathf.Abs(y-35)<34)return Button.Close;
        if(Mathf.Abs(x-456)<125&&Mathf.Abs(y-355)<33)return Button.Main;
        return Button.None;
    }
    // The pointer is small while reading. Dwell fills a ring on the button,
    // keeping the label legible as the wearer moves their head.
    public void AimGuide(Vector3 pos,bool front,float progress){
        bool visible=front&&Guide&&Mathf.Abs(pos.x)<.298f&&Mathf.Abs(pos.y)<.196f;
        var target=visible&&progress>0?GuideTarget(pos):Button.None;
        bool active=target!=Button.None;
        if(guideCursor.gameObject.activeSelf!=(visible&&!active))guideCursor.gameObject.SetActive(visible&&!active);
        if(guideProgress.gameObject.activeSelf!=active)guideProgress.gameObject.SetActive(active);
        if(!visible)return;
        if(!active){
            pos.z=-.0035f;guideCursor.localPosition=pos;
            return;
        }
        bool close=target==Button.Close;
        guideProgress.localPosition=close?At(560,35,3.5f):At(366,355,3.5f);
        float radius=close?.0226f:.0165f;
        float end=Mathf.Clamp01(progress)*2*Mathf.PI;
        var sprite=tiles["guideFoil"];
        float u=(sprite.x+sprite.w*.5f)/extent,v=1-(sprite.y+sprite.h*.5f)/extent;
        float span=radius*1.2f;
        points.Add(Vector3.zero);coords.Add(new Vector2(u,v));
        // Fan cut from a prepainted foil ring. Reuse the panel's vertex lists.
        int steps=Mathf.Max(1,Mathf.CeilToInt(progress*64));
        for(int i=0;i<=steps;i++){
            float angle=end*i/steps;
            float x=Mathf.Sin(angle),y=Mathf.Cos(angle);
            points.Add(new Vector3(span*x,span*y,0));
            coords.Add(new Vector2(u+x*sprite.w*.5f/extent,v+y*sprite.h*.5f/extent));
            if(i>0){indices.Add(0);indices.Add(i);indices.Add(i+1);}
        }
        Flush(guideArc);
        guideGlint.localPosition=new Vector3(radius*Mathf.Sin(end),radius*Mathf.Cos(end),-.001f);
        guideGlint.localScale=Vector3.one*(.58f+.15f*Mathf.SmoothStep(0,1,progress));
    }
    public ShopMenu(ShopArt art,Transform parent){
        this.art=art;
#if PIG_STEAMVR
        var layout=JsonUtility.FromJson<Layout>(Resources.Load<TextAsset>(SteamLanguage.Path("Layout")).text);
#else
        var layout=JsonUtility.FromJson<Layout>(Resources.Load<TextAsset>("Gifts/Layout").text);
#endif
        extent=layout.extent;
        foreach(var t in layout.items)tiles.Add(t.id,t);
        atlas=art.Atlas();
        panel=Surface("Ticket shop",parent,out plate);
        var labels=Surface("Panel controls",panel,out face);
        labels.localPosition=Vector3.back*.0015f;
        labels.GetComponent<MeshRenderer>().sharedMaterial=art.PanelInk();
        panel.gameObject.SetActive(false);
        guideCursor=Sticker("guideCursor",panel);
        guideCursor.localScale=Vector3.one*.34f;
        guideProgress=Surface("Guide ring",panel,out guideArc);
        guideArc.MarkDynamic();
        guideGlint=Sticker("guideGlint",guideProgress);
        AimGuide(Vector3.zero,false,0);
        hint=Sticker("move",parent);
        hint.gameObject.SetActive(false);
        for(int i=0;i<sparks.Length;i++){
            sparks[i]=Sticker("star",panel);
            sparks[i].gameObject.SetActive(false);
        }
    }
    public void Dispose(){
        foreach(var mesh in meshes){
            if(Application.isPlaying)UnityEngine.Object.Destroy(mesh);else UnityEngine.Object.DestroyImmediate(mesh);
        }
    }
    Transform Surface(string id,Transform parent,out Mesh mesh){
        var obj=new GameObject(id);
        obj.transform.SetParent(parent,false);
        mesh=new Mesh{name=id};
        meshes.Add(mesh);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=atlas;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return obj.transform;
    }
    public Transform Sticker(string id,Transform parent){
        var obj=Surface(id,parent,out var mesh);
        SetSticker(mesh,id);
        return obj;
    }
    internal void SetSticker(Mesh mesh,string id){
        Quad(id,300,198);Flush(mesh);
    }
    public static Vector3 At(float x,float y,float depth=0)=>new Vector3(x-300,198-y,-depth)*.001f;
    void Quad(string id,float x,float y){
        var s=tiles[id];int n=points.Count;
        float a=x-s.w/2,b=y-s.h/2;
        points.Add(At(a,b));points.Add(At(a+s.w,b));points.Add(At(a+s.w,b+s.h));points.Add(At(a,b+s.h));
        float u=s.x/extent,v=1-s.y/extent,r=u+s.w/extent,d=v-s.h/extent;
        coords.Add(new Vector2(u,v));coords.Add(new Vector2(r,v));coords.Add(new Vector2(r,d));coords.Add(new Vector2(u,d));
        indices.Add(n);indices.Add(n+1);indices.Add(n+2);indices.Add(n);indices.Add(n+2);indices.Add(n+3);
    }
    void Flush(Mesh mesh){
        mesh.Clear();mesh.SetVertices(points);mesh.SetUVs(0,coords);mesh.SetTriangles(indices,0);
        points.Clear();coords.Clear();indices.Clear();
    }
    public Button Hit(Vector3 pos){
        float x=300+pos.x*1000,y=198-pos.y*1000;
        bool In(float cx,float cy,float w,float h)=>Mathf.Abs(x-cx)<=w*.5f && Mathf.Abs(y-cy)<=h*.5f;
        if(In(560,35,48,50))return Button.Close;
        if(Vip){
            if(In(471,35,108,46))return Button.Store;
            if(In(453,352,245,58))return Button.Upgrade;
            return Button.None;
        }
        if(Codes)return CodeHit(x,y);
#if PIG_STEAMVR
        if(Home||Guide)for(int i=0;i<3;i++)if(In(262+i*80,35,76,46))return Button.Chinese+i;
#endif
        if(Guide){
            if(In(110,355,180,55))return Button.Check;
            return In(456,355,242,56)?Button.Main:Button.None;
        }
        if(In(510,35,48,50))return Home?Button.Help:Button.Home;
        if(Home){
            if(In(300,123,160,81))return Button.Speed;
            if(In(95,203,143,51))return Button.Refill;
            if(In(505,203,143,51))return Button.Recenter;
#if !PIG_STEAMVR
            if(In(342,35,244,50))return Button.ToggleMR;
#endif
            if(In(300,203,240,53))return Button.Resume;
            if(In(102,311,156,120))return Button.Store;
            for(int i=0;i<2;i++){
                int rowY=277+i*68;
                if(In(242,rowY,88,54))return i==0?Button.MusicMute:Button.FxMute;
                if(In(324,rowY,54,54))return i==0?Button.MusicDown:Button.FxDown;
                if(In(547,rowY,54,54))return i==0?Button.MusicUp:Button.FxUp;
            }
            return Button.None;
        }
        if(!Revealing&&In(210,35,80,48))return Button.Vip;
        if(!Revealing&&In(299,35,84,44))return Button.Voucher;
        for(int i=0;i<PachinkoSession.Shelves.Length;i++)if(In(93+138*i,89,134,48))return Button.Balls+i;
        for(int i=0;i<Rows;i++)if(In(439,RowTop+i*RowGap,285,68))return Button.First+i;
        if(PageCount>1){
            if(In(339,359,89,46))return Button.Prev;
            if(In(537,359,89,46))return Button.Next;
        }
        if(!Revealing && In(151,343,244,56))return Button.Main;
        return Button.None;
    }
    void Aim(Button b,string name,float x,float y){
        Quad(name,x,y);if(Hover==b)Quad("focus",x,y);
    }
    void Count(int value,float x,float y){
        string amount=value.ToString();
        float step=Mathf.Min(14,88f/amount.Length);
        for(int i=0;i<amount.Length;i++)Quad("d"+amount[i],x+(i-(amount.Length-1)*.5f)*step,y);
    }
    public void ChangePage(int step){
        Index=((Page+step+PageCount)%PageCount)*3;
    }
    public void Draw(PachinkoSession game){
        string background=Vip?"vipPanel":Codes?"codePanel":Guide?"guide":Home?"homePanel":"panel";
        if(drawnPlate!=background){
            Quad(background,300,198);Flush(plate);drawnPlate=background;
        }
        if(Guide)Quad("close",560,35);else Aim(Button.Close,"close",560,35);
        if(Vip){
            Count(game.TotalTickets,342,35);
            Quad(Hover==Button.Store?"vipBackHot":"vipBack",471,35);
            for(int i=1;i<=PachinkoSession.TopVip;i++){
                string state=i<game.VipLevel?"bought":i==game.VipLevel?"active":i==game.VipLevel+1?"next":"later";
                Quad("vip"+state,528,108+43*(i-1));
            }
            int next=game.VipLevel+1;
            bool max=next>PachinkoSession.TopVip;
            bool enough=!max&&game.TotalTickets>=PachinkoSession.VipPrice(next);
            string action=max?"max":!enough?"poor":ConfirmUpgrade?"confirm":"upgrade";
            Quad("vip"+action+(enough&&Hover==Button.Upgrade?"Hot":""),453,352);
            Quad("benefit"+game.VipLevel,164,352);
            Flush(face);return;
        }
        if(Codes){CodeDraw();Flush(face);return;}
#if PIG_STEAMVR
        if(Home||Guide)for(int i=0;i<3;i++)
            Quad("language"+i+(i==SteamLanguage.Index?"On":Hover==Button.Chinese+i?"Hot":""),262+i*80,35);
#endif
        if(Guide){
            Quad(Skip?"check1":"check0",110,355);
            if(Hover==Button.Check)Quad("hoverCheck",110,355);
            Quad(FromStore?"back":FromHome?"homeBack":"play",456,355);
            Quad("guideBadge",366,355);Quad("guideStars",551,355);
            if(Hover==Button.Main)Quad("guideOver",456,355);
        }else if(Home){
            Aim(Button.Help,"help",510,35);
            Quad("feed"+game.FeedSetting+(Hover==Button.Speed?"Hot":""),300,123);
            string credit=game.CanRefill?"free":game.CanExchange?"trade"+game.VipLevel:"empty";
            Quad(credit+(Hover==Button.Refill&&credit!="empty"?"Hot":""),95,203);
            Quad(Hover==Button.Recenter?"centerHot":"center",505,203);
#if !PIG_STEAMVR
            Quad(MixedReality?"mrOn":"mrOff",342,35);
            if(Hover==Button.ToggleMR)Quad("mrFocus",342,35);
#endif
            Count(game.TotalBalls,138,135);
            Count(game.TotalTickets,462,135);
            Quad(Racing?"rushResume":"resume",300,203);
            if(Hover==Button.Resume)Quad("actionOver",300,203);
            if(Hover==Button.Store)Quad("storeGlow",102,311);
            for(int i=0;i<2;i++){
                int y=277+i*68;
                var mute=i==0?Button.MusicMute:Button.FxMute;
                var down=i==0?Button.MusicDown:Button.FxDown;
                var up=i==0?Button.MusicUp:Button.FxUp;
                int level=i==0?MusicLevel:FxLevel;
                Quad((i==0?"bgm":"sfx")+(level==0?"Off":"On"),242,y);
                if(Hover==mute)Quad("muteGlow",242,y);
                Quad("volume"+level,435,y);
                Quad(Hover==down?"minusFocus":"minus",324,y);
                Quad(Hover==up?"plusFocus":"plus",547,y);
            }
        }else{
            Aim(Button.Home,"homeLink",510,35);
            Count(game.TotalTickets,425,35);
            Quad(Hover==Button.Voucher?"voucherHot":"voucher",299,35);
            Quad(Hover==Button.Vip?"vipLinkHot":"vipLink",210,35);
            for(int i=0;i<PachinkoSession.Shelves.Length;i++){
                string style=(int)Tab==i?"on":Hover==Button.Balls+i?"over":"";
                Quad("tab"+i+style,93+i*138,89);
            }
            for(int i=0;i<Rows;i++){
                Good id=Row(i);float y=RowTop+i*RowGap;
                Quad("row"+(Index%3==i?"on":Hover==Button.First+i?"over":""),439,y);
                Quad("name"+(int)id,413,y);
                Quad(!game.Owned(id)?"price"+PachinkoSession.Cost(id):game.Wearing(id)?"worn":
                    IsPlaced(id)?"out":"owned",528,y);
            }
            var good=Selected;int cost=PachinkoSession.Cost(good);
            bool locked=!game.Owned(good),shortage=locked && game.TotalTickets<cost;
            string key=Revealing?"success":shortage?"poor":locked?"buy"+cost:
                Tab==Shelf.Prize?(IsPlaced(good)?"put":"take"):game.Wearing(good)?"reset":"equip";
            Quad("name"+(int)good,151,292);
            Quad(key,151,343);
            if(Hover==Button.Main&&!shortage&&!Revealing)Quad("actionOver",151,343);
            int tip=shortage?3:locked&&game.Tickets<cost?4:(int)Tab;
            if(PageCount>1){
                Quad(Hover==Button.Prev?"page01":"page00",339,359);
                Quad(Hover==Button.Next?"page11":"page10",537,359);
                Count(Page+1,416,359);Quad("slash",438,359);Count(PageCount,460,359);
            }else Quad(Tab==Shelf.Hands?"handTip":Selected==Good.Aquarium?"reefTip":Selected==Good.Pirate?"lootTip":"hint"+tip,439,367);
        }
        Flush(face);
    }
    public Func<Good,bool> IsPlaced=delegate{return false;};
    public void ShowModels(){
        foreach(var obj in models.Values)obj.gameObject.SetActive(false);
        foreach(var t in mini)if(t)t.gameObject.SetActive(false);
        foreach(var s in sparks)s.gameObject.SetActive(false);
        if(Guide||Home||Codes||Vip)return;
        if(!models.TryGetValue(Selected,out var item)){
            item=art.Preview(Selected,panel);models.Add(Selected,item);
        }
        item.gameObject.SetActive(true);
        item.localPosition=At(168,202,74);
        for(int i=0;i<Rows;i++){
            Good id=Row(i);
            if(!models.TryGetValue(id,out var model)){
                model=art.Preview(id,panel);models.Add(id,model);model.gameObject.SetActive(false);
            }
            // The small row illustrations share their source meshes with the centrepiece.
            if(!thumbnails.TryGetValue(id,out var icon)){
                icon=UnityEngine.Object.Instantiate(model,panel,false);
                thumbnails.Add(id,icon);
            }
            mini[i]=icon;icon.gameObject.SetActive(true);
            icon.localPosition=At(329,RowTop+2+i*(RowGap-3),23);
            icon.localRotation=Quaternion.Euler(12,162,0);
            icon.localScale=Vector3.one*(.036f/ShopArt.Extent(id));
        }
        Animate(0,0);
    }
    readonly Dictionary<Good,Transform> thumbnails=new Dictionary<Good,Transform>();
    public void Animate(float elapsed,float now){
        if(Guide||Home||Codes||Vip)return;
        var item=models[Selected];
        float angle=Tab==Shelf.Ball?now*24:176+Mathf.Sin(now*.85f)*23;
        bool portrait=Selected==Good.Melon||Selected==Good.Honey||Selected==Good.Sun;
        bool glass=Selected==Good.Galaxy||Selected==Good.Aurora;
        if(Tab==Shelf.Hands){
            float demo=Mathf.Clamp01(1-Mathf.Abs(Mathf.Repeat(now,5)-3));
            float close=Mathf.SmoothStep(0,1,Mathf.Min(1,demo*1.5f));
            art.HandDisplay(Selected).Display(true,close);
            angle=179+Mathf.Sin(now*1.26f)*14+72*close;
        }
        if(portrait||glass)angle=180+Mathf.Sin(now*.83f)*(glass?13:24);
        if(Selected==Good.Skull){
            // Pause on each face so both the grin and the crossed bones can be seen.
            float step=now/4;
            angle=169+12*Mathf.Sin(now*1.4f)+180*(Mathf.Floor(step)+Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,1,Mathf.Repeat(step,1))));
        }
        float scale=1;
        if(Revealing){
            float t=Mathf.Clamp01((elapsed-.11f)/.58f)-1;
            float ease=1+2.70158f*t*t*t+1.70158f*t*t;
            scale=elapsed<.11f?1-.29f*elapsed/.11f:.71f+.29f*ease;
            angle+=360*(1-Mathf.Pow(1-Mathf.Clamp01(elapsed/.92f),3));
            for(int i=0;i<sparks.Length;i++){
                float u=Mathf.Clamp01((elapsed-.09f-.039f*(i%3))/.78f);
                var s=sparks[i];
                bool on=u>0 && u<1;
                if(s.gameObject.activeSelf!=on)s.gameObject.SetActive(on);
                if(!on)continue;
                float a=i*2*Mathf.PI/sparks.Length+.32f*u;
                float r=(1-(1-u)*(1-u))*(i%2==0?96:83);
                s.localPosition=At(174+r*Mathf.Cos(a),202+.75f*r*Mathf.Sin(a)+14*u*u,136);
                s.localRotation=Quaternion.Euler(0,0,125*u);
                s.localScale=Vector3.one*(.38f*Mathf.Sin(Mathf.PI*u));
            }
        }
        item.localScale=Vector3.one*(scale*.103f/ShopArt.Extent(Selected));
        item.localRotation=Quaternion.Euler(glass?0:portrait?-6:Tab==Shelf.Ball?24:12,angle,0);
    }
}
}
