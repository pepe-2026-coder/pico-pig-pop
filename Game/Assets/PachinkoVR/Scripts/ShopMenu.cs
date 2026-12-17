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
    readonly Mesh face;
    readonly Dictionary<Good,Transform> models=new Dictionary<Good,Transform>();
    readonly Transform[] sparks=new Transform[14];
    readonly Transform[] mini=new Transform[3];
    public readonly Transform panel;
    public readonly Transform hint;
    public enum Button { None, Close, Help, Check, Main, Balls, Machines, Prizes, First, Second, Third, Prev, Next }
    public bool Guide, FromStore, Skip, Revealing;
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
    public ShopMenu(ShopArt art,Transform parent){
        this.art=art;
        var layout=JsonUtility.FromJson<Layout>(Resources.Load<TextAsset>("Gifts/Layout").text);
        extent=layout.extent;
        foreach(var t in layout.items)tiles.Add(t.id,t);
        atlas=art.Atlas();
        panel=Surface("Ticket shop",parent,out face);
        panel.gameObject.SetActive(false);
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
        Quad(id,300,198);Flush(mesh);
        return obj;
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
        if(Guide){
            if(In(110,355,180,55))return Button.Check;
            return In(456,355,242,56)?Button.Main:Button.None;
        }
        if(In(510,35,48,50))return Button.Help;
        for(int i=0;i<3;i++)if(In(116+184*i,89,180,48))return Button.Balls+i;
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
        Quad(Guide?"guide":"panel",300,198);
        Aim(Button.Close,"close",560,35);
        if(Guide){
            Quad(Skip?"check1":"check0",110,355);
            if(Hover==Button.Check)Quad("hoverCheck",110,355);
            Quad(FromStore?"back":"play",456,355);
            if(Hover==Button.Main)Quad("actionOver",456,355);
        }else{
            Aim(Button.Help,"help",510,35);
            Count(game.TotalTickets,425,35);
            Count(game.Collected,256,35);
            Quad("slash",277,35);
            int total=0;
            foreach(var shelf in PachinkoSession.Shelves)total+=shelf.Length;
            Count(total,298,35);
            for(int i=0;i<3;i++){
                string style=(int)Tab==i?"on":Hover==Button.Balls+i?"over":"";
                Quad("tab"+i+style,116+i*184,89);
            }
            for(int i=0;i<Rows;i++){
                Good id=Row(i);float y=RowTop+i*RowGap;
                Quad("row"+(Index%3==i?"on":Hover==Button.First+i?"over":""),439,y);
                Quad("name"+(int)id,413,y);
                Quad(!game.Owned(id)?"price"+PachinkoSession.Cost(id):game.Wearing(id)?"worn":
                    IsPlaced(id)?"out":"owned",528,y);
            }
            if(Tab==Shelf.Cabinet)Quad("xmas",439,271);
            var good=Selected;int cost=PachinkoSession.Cost(good);
            bool locked=!game.Owned(good),shortage=locked && game.TotalTickets<cost;
            string key=Revealing?"success":shortage?"poor":locked?(cost==0?"free":"buy"+cost):
                Tab==Shelf.Prize?(IsPlaced(good)?"put":"take"):game.Wearing(good)?"reset":"equip";
            Quad("name"+(int)good,151,292);
            Quad(key,151,343);
            if(Hover==Button.Main&&!shortage&&!Revealing)Quad("actionOver",151,343);
            int tip=shortage?3:locked&&game.Tickets<cost?4:(int)Tab;
            if(PageCount>1){
                Quad(Hover==Button.Prev?"page01":"page00",339,359);
                Quad(Hover==Button.Next?"page11":"page10",537,359);
                Count(Page+1,416,359);Quad("slash",438,359);Count(PageCount,460,359);
            }else Quad("hint"+tip,439,367);
        }
        Flush(face);
    }
    public Func<Good,bool> IsPlaced=delegate{return false;};
    public void ShowModels(){
        foreach(var obj in models.Values)obj.gameObject.SetActive(false);
        foreach(var t in mini)if(t)t.gameObject.SetActive(false);
        foreach(var s in sparks)s.gameObject.SetActive(false);
        if(Guide)return;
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
        if(Guide)return;
        var item=models[Selected];
        float angle=Tab==Shelf.Ball?now*24:176+Mathf.Sin(now*.85f)*23;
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
        item.localRotation=Quaternion.Euler(Tab==Shelf.Ball?24:12,angle,0);
    }
}
}
