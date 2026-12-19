using UnityEngine;
using UnityEngine.Rendering;

namespace PachinkoVR {
// Grip pose drives the cosmetic, while the native OpenXR aim pose drives the pointer.
sealed class PadView {
    readonly Transform grip,body,beam,cursor,trigger;
    readonly Material shell,accent,ink,lit;
    readonly Renderer dot;
    public readonly Transform Wrist;
    static Transform Node(string name,Transform parent){
        var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
    }
    public PadView(bool left,Transform parent){
        grip=Node(left?"Left grip":"Right grip",parent);
        body=Node("Arcade wand",grip);
        Wrist=Node("Wrist",grip);
        Wrist.localPosition=new Vector3(0,-.025f,-.073f);
        Wrist.localRotation=Quaternion.AngleAxis(left?-118:118,Vector3.forward)*Quaternion.Euler(90,0,0);
        var shader=Resources.Load<Shader>("Polished");
        Material Tint(Color c)=>new Material(shader){color=c};
        shell=Tint(new Color(.105f,.043f,.20f));
        accent=Tint(left?new Color(.18f,.96f,.8f):new Color(1,.27f,.49f));
        ink=Tint(new Color(.044f,.013f,.069f));
        lit=Tint(new Color(1,.77f,.19f));
        Transform Orb(Transform at,Material paint,Vector3 pos,Vector3 size,PrimitiveType type=PrimitiveType.Sphere){
            var g=GameObject.CreatePrimitive(type);
            var collider=g.GetComponent<Collider>();
            collider.enabled=false;Object.Destroy(collider);
            var mesh=g.GetComponent<Renderer>();
            mesh.shadowCastingMode=ShadowCastingMode.Off;
            mesh.receiveShadows=false;mesh.sharedMaterial=paint;
            var obj=g.transform;
            obj.SetParent(at,false);obj.localPosition=pos*.001f;obj.localScale=size*.001f;
            return obj;
        }
        Orb(body,shell,new Vector3(0,-14,-4),new Vector3(38,101,42)).localRotation=Quaternion.Euler(24,0,0);
        Orb(body,accent,new Vector3(0,26,16),new Vector3(54,39,55));
        Orb(body,shell,new Vector3(0,39,16),new Vector3(49,16,47));
        Orb(body,accent,new Vector3(0,46,12),new Vector3(29,8,18));
        foreach(int sign in new[]{-1,1}){
            Orb(body,ink,new Vector3(sign*6,50,12),new Vector3(4,2,6));
            Orb(body,accent,new Vector3(sign*17,40,31),new Vector3(13,16,14));
        }
        trigger=Orb(body,lit,new Vector3(0,3,26),new Vector3(18,25,15));
        beam=Orb(parent,accent,Vector3.zero,Vector3.one,PrimitiveType.Cylinder);
        cursor=Orb(parent,accent,Vector3.zero,Vector3.one*10);
        dot=cursor.GetComponent<Renderer>();
        Hide();
    }
    public void Hide(){
        grip.gameObject.SetActive(false);
        beam.gameObject.SetActive(false);cursor.gameObject.SetActive(false);
    }
    public void Pose(Vector3 position,Quaternion turn,Ray ray,float amount,bool unskinned){
        grip.SetPositionAndRotation(position,turn);
        if(!grip.gameObject.activeSelf)grip.gameObject.SetActive(true);
        if(body.gameObject.activeSelf!=unskinned)body.gameObject.SetActive(unskinned);
        trigger.localPosition=new Vector3(0,.003f,.026f-.009f*amount);
        Aim(ray,.085f,false);
    }
    public void Aim(Ray ray,float distance,bool active){
        bool show=distance>.09f||active;
        if(beam.gameObject.activeSelf!=show){
            beam.gameObject.SetActive(show);cursor.gameObject.SetActive(show);
        }
        if(!show)return;
        const float start=.038f;
        beam.SetPositionAndRotation(ray.GetPoint((distance+start)*.5f),Quaternion.FromToRotation(Vector3.up,ray.direction));
        beam.localScale=new Vector3(.0015f,Mathf.Max(.001f,(distance-start)*.5f),.0015f);
        cursor.position=ray.GetPoint(distance);
        cursor.localScale=Vector3.one*(active?.012f:.006f);
        dot.sharedMaterial=active?lit:accent;
    }
    public void Dispose(){
        Object.Destroy(shell);Object.Destroy(accent);Object.Destroy(ink);Object.Destroy(lit);
    }
}
}