using System.Collections.Generic;
using UnityEngine;
namespace PachinkoVR {
// Local units are millimetres. Each moving part is one baked vertex-colour mesh.
internal sealed class ReefView {
    readonly Material material=new Material(Resources.Load<Shader>("CabinetSpace"));
    readonly List<Mesh> meshes=new List<Mesh>();
    readonly List<Vector3> points=new List<Vector3>();
    readonly List<Color> colors=new List<Color>();
    readonly List<int> indices=new List<int>();
    void Shape(int rgb,float x,float y,float z,float w,float h,float d,bool cube=false,float tilt=0){
        int start=points.Count,cols=cube?4:10,rows=cube?1:6;
        Color c=new Color((rgb>>16)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f).linear;
        var rot=Quaternion.Euler(0,tilt,0);
        for(int j=0;j<=rows;j++)for(int i=0;i<cols;i++){
            float a=2*Mathf.PI*(i+(cube?.5f:0))/cols,b=Mathf.PI*j/rows;
            float r=cube?1.414214f:Mathf.Sin(b);
            var n=new Vector3(r*Mathf.Cos(a),Mathf.Cos(b),r*Mathf.Sin(a));
            points.Add(new Vector3(x,y,z)+rot*Vector3.Scale(n,new Vector3(w,h,d)));
            colors.Add(c*(.68f+.32f*n.y-.12f*n.x));
            if(j==0)continue;
            int p=start+j*cols+i,q=start+j*cols+(i+1)%cols;
            indices.AddRange(new[]{p,q,p-cols,q,q-cols,p-cols});
        }
        if(cube)foreach(int i in new[]{start,start+4})indices.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
    }
    Transform Part(Transform parent,string name){
        var t=new GameObject(name).transform;t.SetParent(parent,false);
        if(points.Count==0)return t;
        var m=new Mesh{name=name};
        m.SetVertices(points);m.SetColors(colors);m.SetTriangles(indices,0);
        meshes.Add(m);points.Clear();colors.Clear();indices.Clear();
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
        var r=t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial=material;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
        return t;
    }
    readonly Transform board,edge,legs,lockLight,prize,junk;
    readonly Transform[] animal=new Transform[5],box=new Transform[3],lid=new Transform[3],tickets=new Transform[5],school=new Transform[6];
    const int White=0xffffff,Ink=0x092449,Lime=0xadf567,Gold=0xffc138;
    void Eyes(float x,float y,float z){
        foreach(int s in new[]{-1,1}){
            Shape(White,x,y,z*s,2,1.8f,1.8f);
            Shape(Ink,x+.46f,y+.88f,z*s,1.25f,1.17f,1.3f);
            Shape(White,x+.2f,y+1.96f,z*s,.43f,.32f,.42f);
        }
    }
    readonly Dictionary<string,Mesh> fishModels=new Dictionary<string,Mesh>();
    static readonly string[] species={"Clownfish","RoyalGramma","BlueTang","ButterflyFish","MandarinFish","YellowTang"};
    Transform Fish(Transform parent,int index){
        var name=species[index];
        var obj=Part(parent,name);
        obj.gameObject.AddComponent<MeshFilter>().sharedMesh=fishModels[name];
        var renderer=obj.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        return obj;
    }
    internal ReefView(Transform surface,Transform root){
        board=Part(surface,"Aquarium");edge=Part(root,"Reef fringe");
        board.localScale=edge.localScale=Vector3.one*.001f;
        int[] hues={0xff712d,0xff51ae,0x43f8ff,0xffdc31};
        // Imported meshes are shared by the playfield and the shoal outside the glass.
        foreach(var f in Resources.Load<GameObject>("ReefShoal").GetComponentsInChildren<MeshFilter>(true))
            fishModels.Add(f.name,f.sharedMesh);
        for(int i=0;i<4;i++)animal[i]=Fish(board,i);
        Shape(0xffdc6c,0,-2,0,14,5,12);
        Shape(0x0fa783,0,0,0,13,8,11);
        Shape(0x84ec65,0,6,0,6,2.4f,5);
        for(int i=0;i<6;i++)Shape(0x57cf69,8*Mathf.Cos(i*1.047f),4,7*Mathf.Sin(i*1.047f),3.5f,2.3f,3);
        animal[4]=Part(board,"Shell");
        Shape(Lime,14,1,0,6,5,5);Eyes(16,4,2.8f);
        for(int s=-1;s<=1;s+=2)for(int k=-1;k<=1;k+=2)Shape(Lime,7*k,-2,s*10,4,2,6,false,s*k*35);
        legs=Part(animal[4],"Turtle");
        for(int i=0;i<3;i++){
            int c=i==0?0xb85d27:i==1?0x789fc4:0xffa823,trim=i==0?0x633232:i==1?0xc2ecff:0xffef66;
            Shape(c,0,-2,0,16,6,9,true);
            Shape(Ink,0,4.9f,0,13,.35f,7,true);
            for(int s=-1;s<=1;s+=2)Shape(trim,s*11,-2,0,2,6.3f,9.4f,true);
            Shape(Ink,0,4,0,16,.8f,9,true);
            box[i]=Part(board,"Chest "+i);
            Shape(c,0,3,9,16,3,9,true);
            for(int s=-1;s<=1;s+=2)Shape(trim,s*11,3,9,2,3.4f,9.4f,true);
            Shape(Gold,0,4,16,4,3.4f,3,true);Shape(Ink,0,7.5f,16,1.4f,.4f,1.5f);
            lid[i]=Part(box[i],"Hinge");lid[i].localPosition=new Vector3(0,4,-9);
        }
        Shape(0x66ffff,0,14,6,4,3,3);lockLight=Part(board,"Unlocked");
        prize=Part(board,"Loot");
        for(int i=0;i<5;i++){
            Shape(0xffef91,0,0,0,10,1,5,true);
            Shape(0xff4371,0,1,0,5,1,4);
            Shape(White,-7,1,0,1,1,4,true);
            tickets[i]=Part(prize,"Ticket");
        }
        Shape(0x55334b,0,1,0,6,5,10,true);
        Shape(0x673446,6,1,6,8,5,5);
        Shape(Ink,0,6,0,4,1,6);junk=Part(prize,"Old boot");
        for(int s=-1;s<=1;s+=2)for(int i=0;i<9;i++){
            float x=s*(395+i*12),z=80+i*26,h=65+46*Mathf.Sin(8*i);
            int c=hues[i%4];
            Shape(0x196aa1,x,350,z,65,63,57);
            Shape(c,x,390+h, z,7,h,8);
            for(int j=-1;j<=1;j+=2){
                Shape(c,x+j*13,390+h,z,15,7,7);
                Shape(c,x+j*25,390+1.32f*h,z,6,.38f*h,6);
            }
            Shape(0x8befff,x,560+i*46,z,5,5,5);
        }
        Part(edge,"Coral");
        for(int i=0;i<6;i++){
            school[i]=Fish(edge,(i+4)%6);
            school[i].localScale=Vector3.one*(4+.48f*(i%3));
        }
    }
    static Vector3 At(Vector2 p)=>new Vector3(-1000*p.x,10,1000*p.y);
    internal void Hide(){HideBoard();edge.gameObject.SetActive(false);}
    internal void HideBoard()=>board.gameObject.SetActive(false);
    internal void Draw(Reef r){
        edge.gameObject.SetActive(true);board.gameObject.SetActive(true);
        for(int i=0;i<6;i++){
            float a=r.time*.55f+i*4.6f;
            school[i].localPosition=new Vector3((i%2==0?1:-1)*(525+86*Mathf.Cos(a)),720+i*90+36*Mathf.Sin(a),130+175*Mathf.Sin(a));
            school[i].localRotation=Quaternion.Euler(0,(i%2==0?-a:a+Mathf.PI)*Mathf.Rad2Deg-90,0);
        }
        for(int i=0;i<5;i++){
            var t=animal[i];t.gameObject.SetActive((r.gone&(1<<i))==0);
            t.localPosition=At(r.pos[i]);
            if(i<4){
                // Roll towards the viewer. Turn at the ends instead of flipping in one frame.
                float yaw=180*Mathf.SmoothStep(0,1,.5f+r.vx[i]/.046f);
                t.localRotation=Quaternion.Euler(-46,0,0)*Quaternion.Euler(0,yaw,0);
            }else if(r.vx[i]!=0)t.localRotation=Quaternion.Euler(0,r.vx[i]>0?180:0,0);
        }
        legs.localScale=Vector3.one*Mathf.Clamp01(r.shell>2.85f?(r.shell-2.85f)/.15f:1-r.shell/.38f);
        for(int i=0;i<3;i++){
            box[i].gameObject.SetActive(r.quality==i+1);
            box[i].localPosition=At(r.Box);box[i].localScale=Vector3.one;
            lid[i].localRotation=Quaternion.identity;
        }
        lockLight.gameObject.SetActive(r.tagged);
        lockLight.localPosition=At(r.Box);
        prize.gameObject.SetActive(false);
    }
    internal void Open(Reef r,int quality,int n,float t){
        Draw(r);
        float a=Mathf.SmoothStep(0,1,t/.35f),k=Mathf.Clamp01((1.5f-t)/.22f);
        var b=box[quality-1];b.gameObject.SetActive(true);
        b.localPosition=Vector3.Lerp(At(r.Box),new Vector3(0,80,14),a);
        b.localScale=Vector3.one*((1+2*a)*k);
        lid[quality-1].localRotation=Quaternion.Euler(-107*a,0,0);
        prize.gameObject.SetActive(true);
        float pop=Mathf.SmoothStep(0,1,(t-.24f)/.28f);
        prize.localPosition=b.localPosition+new Vector3(0,45,59)*pop;
        prize.localScale=Vector3.one*(pop*k*2.1f);
        junk.gameObject.SetActive(n==0);
        for(int i=0;i<5;i++){
            tickets[i].gameObject.SetActive(i<n);
            tickets[i].localPosition=Vector3.right*((i-(n-1)*.5f)*22);
        }
    }
    internal void Dispose(){
        void Free(Object o){if(Application.isPlaying)Object.Destroy(o);else Object.DestroyImmediate(o);}
        Free(board.gameObject);Free(edge.gameObject);Free(material);
        foreach(var m in meshes)Free(m);
    }
}
}
