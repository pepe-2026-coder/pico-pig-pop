using UnityEngine;
using PachinkoVR.Core;
namespace PachinkoVR {
public partial class PachinkoPrototype {
    // Local stamps remain on the sloping print when the whole cabinet is moved.
    // Recording the sensor path skips hand staging, returns and portal teleports.
    sealed class SnowTrack {
        const int Capacity=112;
        const float Lifetime=.86f;
        readonly Mesh mesh;
        readonly Material powder;
        readonly MeshRenderer renderer;
        readonly Vector3[] corners=new Vector3[Capacity*4];
        readonly Color32[] colors=new Color32[Capacity*4];
        readonly float[] birth=new float[Capacity];
        readonly Vector2[] uv=new Vector2[Capacity*4];
        readonly Vector3[] center=new Vector3[Capacity];
        int cursor;
        Vector3 last;
        public bool Visible=>renderer.enabled;
        public SnowTrack(Transform field){
            var obj=new GameObject("Settled powder");
            obj.transform.SetParent(field,false);
            mesh=new Mesh{name="Snowball footprints"};
            mesh.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=obj.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.sharedMaterial=powder=new Material(Resources.Load<Shader>("Powder"));
            var indices=new int[Capacity*6];
            for(int i=0;i<Capacity;i++){
                int k=i*4,j=i*6;
                indices[j]=k;indices[j+1]=k+1;indices[j+2]=k+2;
                indices[j+3]=k;indices[j+4]=k+2;indices[j+5]=k+3;
                uv[k]=Vector2.zero;uv[k+1]=Vector2.up;uv[k+2]=Vector2.one;uv[k+3]=Vector2.right;
            }
            mesh.vertices=corners;mesh.uv=uv;mesh.triangles=indices;
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(.64f,.1f,.72f));
            Clear();
        }
        public void Clear(){
            for(int i=0;i<Capacity;i++)birth[i]=-10;
            last=Vector3.down;renderer.enabled=false;
        }
        public void Record(Vector2 p,float now){
            var point=new Vector3(-p.x,.00089f,p.y);
            if((point-last).sqrMagnitude<.0049f*.0049f)return;
            last=center[cursor]=point;birth[cursor]=now;
            cursor=(cursor+1)%Capacity;
            renderer.enabled=true;
        }
        public void Draw(float now){
            if(!Visible)return;
            bool any=false;
            for(int i=0;i<Capacity;i++){
                int k=i*4;
                float life=1-(now-birth[i])/Lifetime;
                float fade=Mathf.Min(life,((i-cursor+Capacity)%Capacity+1)/22f);
                if(fade<=0){
                    corners[k]=corners[k+1]=corners[k+2]=corners[k+3]=Vector3.zero;
                    continue;
                }
                any=true;
                float a=2.4f*i;
                float r=(.010f+.002f*Mathf.Sin(i*3.87f))*(.45f+.55f*fade);
                var u=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*r;
                var v=new Vector3(u.z,0,-u.x);
                corners[k]=center[i]-u-v;corners[k+1]=center[i]-u+v;
                corners[k+2]=center[i]+u+v;corners[k+3]=center[i]+u-v;
                colors[k]=colors[k+1]=colors[k+2]=colors[k+3]=new Color32(255,255,255,(byte)(210*fade));
            }
            renderer.enabled=any;
            if(any){mesh.vertices=corners;mesh.colors32=colors;}
        }
        public void Dispose(){
            if(Application.isPlaying){Object.Destroy(mesh);Object.Destroy(powder);}
            else{Object.DestroyImmediate(mesh);Object.DestroyImmediate(powder);}
        }
    }
    SnowTrack tracks;
    Material basicTrail,ribbon;
    Good trailSkin;
    void TrailFrame(bool play){
        Good id=game.BallSkin;
        if(id!=trailSkin){
            if(!basicTrail)basicTrail=trail.sharedMaterial;
            trail.Clear();tracks?.Clear();trailSkin=id;
            if(id==Good.Snowball&&tracks==null)tracks=new SnowTrack(ball.parent);
            if(id==Good.Original||id==Good.Snowball)trail.sharedMaterial=basicTrail;
            else{
                if(!ribbon)ribbon=new Material(Resources.Load<Shader>("Powder"));
                ribbon.SetFloat("_Ribbon",1);
                void Tint(Color32 from,Color32 to){ribbon.color=from;ribbon.SetColor("_Tail",to);}
                switch(id){
                    case Good.Peppermint:Tint(new Color32(255,241,181,255),new Color32(236,19,68,255));break;
                    case Good.Aurora:Tint(new Color32(83,255,205,255),new Color32(62,88,246,255));break;
                    case Good.Sun:Tint(new Color32(255,239,106,255),new Color32(255,73,13,255));break;
                    case Good.Melon:Tint(new Color32(255,79,101,255),new Color32(89,220,46,255));break;
                    case Good.Honey:Tint(new Color32(255,251,186,255),new Color32(255,165,10,255));break;
                    case Good.Skull:Tint(new Color32(101,255,230,255),new Color32(96,44,205,255));break;
                    case Good.Galaxy:Tint(new Color32(247,133,255,255),new Color32(81,33,237,255));break;
                }
                trail.sharedMaterial=ribbon;
            }
        }
        if(id==Good.Skull&&!InFlight&&!returning)art.FaceSkull(head.position,Time.deltaTime);
        trail.emitting=play&&id!=Good.Snowball;
        if(id==Good.Original)trail.sharedMaterial.color=Color.Lerp(new Color(1,.16f,.04f),new Color(1,.69f,.12f),tension);
    }
}
}
