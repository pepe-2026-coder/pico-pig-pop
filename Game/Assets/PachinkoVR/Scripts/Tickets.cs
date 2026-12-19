using UnityEngine;
using Print=PachinkoVR.Core.PachinkoSession.Print;
using UnityEngine.SceneManagement;
namespace PachinkoVR {
// Hidden physics proxies use cabinet-local metres. The visible card poses follow the
// cabinet even while both hands rotate it. No global fixed-step or gravity changes.
public sealed class TicketPhysics {
    public const int Capacity=10;
    public const float Step=.004f;
    public static readonly Quaternion Slope=Quaternion.Euler(.19f*Mathf.Rad2Deg,0,0);
    public static readonly Vector3 Origin=new Vector3(0,.803f,-.04f);
    public static Vector3 OnBoard(Vector3 point)=>Quaternion.Inverse(Slope)*(point-Origin);
    public static readonly Vector3 Exit=new Vector3(.166f,.953f,-.305f);
    public readonly Rigidbody[] bodies=new Rigidbody[Capacity];
    readonly Scene scene;
    readonly GameObject field;
    readonly PhysicMaterial plastic;
    readonly PhysicsScene physics;
    readonly bool dedicated;
    public TicketPhysics(bool isolated){
        dedicated=isolated;
        scene=isolated?SceneManager.CreateScene("PigPop glass cover",new CreateSceneParameters(LocalPhysicsMode.Physics3D)):SceneManager.GetActiveScene();
        physics=scene.GetPhysicsScene();
        field=new GameObject("Card physics");
        if(isolated)SceneManager.MoveGameObjectToScene(field,scene);
        plastic=new PhysicMaterial("ABS"){staticFriction=.26f,dynamicFriction=.117f,bounciness=.21f};
        // The only surfaces the card can touch are the continuous glass, its frame and other cards.
        // The play ball, pegs, guides and gates stay below the cover in Table.cs.
        void Panel(string id,Vector3 pos,Vector3 size){
            var collider=Box(id,Origin+Slope*pos,size);
            collider.transform.rotation=Slope;
        }
        Panel("Cover",new Vector3(0,.0385f,-.006f),new Vector3(.588f,.005f,.616f));
        Panel("Sill",new Vector3(0,.047f,.301f),new Vector3(.59f,.015f,.006f));
        Panel("Seal",new Vector3(0,.047f,-.314f),new Vector3(.59f,.015f,.006f));
        foreach(int sign in new[]{-1,1})Panel("Side trim",new Vector3(.295f*sign,.034f,-.006f),new Vector3(.007f,.04f,.622f));
        for(int i=0;i<Capacity;i++){
            var col=Box("Card",Exit,new Vector3(.086f,.003f,.054f));
            var rb=bodies[i]=col.gameObject.AddComponent<Rigidbody>();
            rb.mass=.014f;rb.drag=.06f;rb.angularDrag=.32f;
            rb.solverIterations=14;rb.solverVelocityIterations=6;
            rb.sleepThreshold=.001f;
            rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            rb.gameObject.SetActive(false);
        }
    }
    BoxCollider Box(string name,Vector3 pos,Vector3 size){
        var g=new GameObject(name);
        if(dedicated)SceneManager.MoveGameObjectToScene(g,scene);
        g.transform.SetParent(field.transform,false);g.transform.localPosition=pos;
        var box=g.AddComponent<BoxCollider>();box.size=size;box.contactOffset=.0004f;
        box.sharedMaterial=plastic;return box;
    }
    public void Drop(int index,int sequence){
        var body=bodies[index];
        body.transform.SetPositionAndRotation(Exit,Quaternion.identity);
        body.gameObject.SetActive(true);
        body.position=Exit;body.rotation=Quaternion.identity;
        float side=-.04f-.174f*(sequence%5);
        body.velocity=new Vector3(side,-.05f,.68f+.078f*((sequence*3)%5));
        body.angularVelocity=new Vector3(1.35f,side*2.4f,(sequence%2==0?1:-1)*.57f);
        body.WakeUp();
    }
    public void DropSnow(int index,Vector2 p){
        var rb=bodies[index];
        var start=Origin+Slope*new Vector3(-p.x,.104f,p.y);
        var rotation=Slope*Quaternion.Euler(0,p.x*90,0);
        rb.transform.SetPositionAndRotation(start,rotation);
        rb.gameObject.SetActive(true);
        rb.position=start;rb.rotation=rotation;
        rb.velocity=Slope*new Vector3(p.x*.4f,.44f,.10f);
        rb.angularVelocity=new Vector3(.55f,1.65f,-.16f);
        rb.WakeUp();
    }
    public void Simulate(){physics.Simulate(Step);}
    internal AsyncOperation Unload(){
        Object.Destroy(plastic);
        return scene.IsValid()&&scene.isLoaded&&Application.isPlaying?SceneManager.UnloadSceneAsync(scene):null;
    }
    public void Dispose(){
        if(dedicated){
            Unload();
        }else{
            Object.DestroyImmediate(field);Object.DestroyImmediate(plastic);
        }
    }
}

public partial class PachinkoPrototype {
    TicketPhysics printer;
    readonly Transform[] cards=new Transform[TicketPhysics.Capacity];
    readonly bool[] landed=new bool[TicketPhysics.Capacity];
    readonly Vector3[] pickupPos=new Vector3[TicketPhysics.Capacity];
    readonly Quaternion[] pickupRot=new Quaternion[TicketPhysics.Capacity];
    readonly Material[] prints=new Material[6];
    readonly Renderer[] fronts=new Renderer[TicketPhysics.Capacity],backs=new Renderer[TicketPhysics.Capacity];
    readonly System.Collections.Generic.List<Print> waiting=new System.Collections.Generic.List<Print>(TicketPhysics.Capacity);
    void InitPrints(){
        var sheet=Resources.Load<Texture2D>("TicketPrints");
        var shader=Resources.Load<Shader>("TicketPrint");
        if(!sheet||!shader)throw new System.Exception("Missing ticket prints");
        // Coordinates are measured from the top left of the approved 1322 x 1190 sheet.
        int[] top={49,419,789},bottom={373,746,1137};
        for(int i=0;i<6;i++){
            int row=i/2,x=i%2==0?31:679;
            var mat=prints[i]=new Material(shader){mainTexture=sheet,name="Ticket "+(Print)i};
            mat.SetVector("_Rect",new Vector4(x/1322f,1-bottom[row]/1190f,610/1322f,(bottom[row]-top[row])/1190f));
            mat.SetFloat("_Foil",Mathf.Max(0,i-3));
        }
    }
    void BindSlip(int i){
        foreach(var face in cards[i].GetComponentsInChildren<Renderer>(true)){
            if(face.name=="Face")fronts[i]=face;
            if(face.name=="Reverse")backs[i]=face;
        }
        if(!fronts[i]||!backs[i])throw new System.Exception("Ticket mesh faces");
    }
    void Stamp(int i,Print design){
        fronts[i].sharedMaterial=backs[i].sharedMaterial=prints[(int)design];
    }
    void QueuePrints(){
        for(int i=0;i<game.PrintCount;i++)EnqueuePrint(game.Printed(i));
    }
    void EnqueuePrint(Print design){
        // The authoritative balance already includes the full batch. Prefer rare designs in a full printer.
        if(waiting.Count<TicketPhysics.Capacity){waiting.Add(design);return;}
        if((int)design<4)return;
        int min=0;
        for(int j=1;j<waiting.Count;j++)if((int)waiting[j]<(int)waiting[min])min=j;
        if((int)waiting[min]<(int)design)waiting[min]=design;
    }
    int cardCount,feeding=-1,sequence;
    float feedElapsed,cardClock,nextCard,collectTime=-1;
    static readonly Vector3 slotStart=new Vector3(.166f,.953f,-.372f);
    void SetupCards(){
        Node("Glass").GetComponent<Renderer>().sharedMaterial=new Material(Resources.Load<Shader>("Cover"));
        printer=new TicketPhysics(true);
        InitPrints();
        var original=Node("Ticket");
        for(int i=0;i<cards.Length;i++){
            var card=cards[i]=i==0?original:Instantiate(original,original.parent);
            BindSlip(i);
            card.gameObject.SetActive(false);
        }
        // Clone before adding the transparent selection shells.
        foreach(var card in cards)
            foreach(var face in card.GetComponentsInChildren<Renderer>(true))
                if(face.name=="Face"||face.name=="Reverse")Cover(face,4);

        pending=Label("TicketCount",new Vector3(.06f,.953f,-.338f),.022f);
    }
    void OnDestroy(){
        reefView?.Dispose();
        if(printer!=null)printer.Dispose();
        foreach(var m in prints)if(m){if(Application.isPlaying)Destroy(m);else DestroyImmediate(m);}
        ReleaseHands();
#if PIG_STEAMVR
        Application.wantsToQuit-=FinishDesktop;
#endif
        foreach(var hand in hands)hand.DisposePad();
        tracks?.Dispose();
        if(ribbon)Destroy(ribbon);
        menu?.Dispose();
        space?.Dispose();
        art?.Dispose();
    }
    void DropSnowTicket(Vector2 p){
        // A pickup animation owns the entire display stack until it completes.
        var design=(Print)Random.Range(0,4);
        if(collectTime>=0){EnqueuePrint(design);return;}
        int i=cardCount<cards.Length?cardCount++:sequence++%cards.Length;
        if(i==feeding)i=(i+1)%cards.Length;
        Stamp(i,design);
        printer.DropSnow(i,p);
        var card=cards[i];var rb=printer.bodies[i];
        card.SetLocalPositionAndRotation(rb.position,rb.rotation);
        card.localScale=Vector3.one;card.gameObject.SetActive(true);
        landed[i]=false;
    }
    bool TicketUnderGaze(Ray aim){
        var dir=aim.direction;
        if(collectTime>=0||game.PendingTickets==0)return false;
        for(int i=0;i<cardCount;i++){
            var t=cards[i];
            var diff=t.position-aim.origin;
            if(Vector3.Dot(diff,dir)<0)continue;
            // Small angular tolerance in addition to the physical card bounds.
            var local=t.InverseTransformPoint(aim.origin);
            var direction=t.InverseTransformDirection(dir);
            if(new Bounds(Vector3.zero,new Vector3(.104f,.022f,.073f)).IntersectRay(new Ray(local,direction)))return true;
            if(Vector3.Dot(dir,diff.normalized)>.9986f)return true;
        }
        return false;
    }
    bool NearTicket(Vector3 tip){
        if(collectTime>=0||game.PendingTickets==0)return false;
        for(int i=0;i<cardCount;i++){
            Vector3 v=cards[i].InverseTransformPoint(tip);
            if(Mathf.Abs(v.x)<.057f&&Mathf.Abs(v.y)<.056f&&Mathf.Abs(v.z)<.043f)return true;
        }
        return false;
    }
    void CollectSlips(){
        if(collectTime>=0||!game.CollectTickets())return;
        ClearSlips();
    }
    void ClearSlips(){
        sound.Card();
        waiting.Clear();feeding=-1;collectTime=Time.time;
        for(int i=0;i<cardCount;i++){
            pickupPos[i]=cards[i].localPosition;
            pickupRot[i]=cards[i].localRotation;
            printer.bodies[i].gameObject.SetActive(false);
        }
        Debug.Log("PIG tickets collected "+game.Tickets);
    }
    void AnimateCards(float dt){
        if(collectTime>=0){
            float t=Mathf.Clamp01((Time.time-collectTime)/.42f);
            for(int i=0;i<cardCount;i++){
                var c=cards[i];
                c.localPosition=Vector3.Lerp(pickupPos[i],new Vector3(-.21f,1.034f,-.31f),t*t)+Vector3.up*(.09f*Mathf.Sin(t*Mathf.PI));
                c.localRotation=Quaternion.Slerp(pickupRot[i],Quaternion.Euler(40,0,0),t);
                c.localScale=Vector3.one*(1-t*t);
                if(t>=1)c.gameObject.SetActive(false);
            }
            if(t>=1){collectTime=-1;cardCount=0;}
            return;
        }
        if(waiting.Count>0&&feeding<0&&Time.time>=nextCard){
            // Reuse the oldest display card when the physical stack is full.
            feeding=cardCount<cards.Length?cardCount++:sequence%cards.Length;
            printer.bodies[feeding].gameObject.SetActive(false);
            var t=cards[feeding];
            t.localScale=Vector3.one;t.localRotation=Quaternion.identity;
            t.localPosition=slotStart;t.gameObject.SetActive(true);
            landed[feeding]=false;feedElapsed=0;
            var design=waiting[0];waiting.RemoveAt(0);
            Stamp(feeding,design);
            sound.Card();
            if(design==Print.Gold)sound.Bell(2);
            if(design==Print.Platinum){sound.Bell(1);sound.Bell(4);}
        }
        if(feeding>=0){
            feedElapsed+=dt;
            cards[feeding].localPosition=Vector3.Lerp(slotStart,TicketPhysics.Exit,feedElapsed/.126f);
            if(feedElapsed>=.126f){
                printer.Drop(feeding,sequence++);
                feeding=-1;nextCard=Time.time+.16f;
            }
        }
        if(cardCount==0)return;
        bool awake=false;
        for(int i=0;i<cardCount;i++)
            if(i!=feeding&&!printer.bodies[i].IsSleeping()){awake=true;break;}
        if(!awake)return;
        cardClock+=dt;
        while(cardClock>=TicketPhysics.Step){printer.Simulate();cardClock-=TicketPhysics.Step;}
        for(int i=0;i<cardCount;i++){
            if(i==feeding)continue;
            var rb=printer.bodies[i];
            cards[i].localPosition=rb.position;cards[i].localRotation=rb.rotation;
            if(!landed[i]&&TicketPhysics.OnBoard(rb.position).y<.077f&&(Quaternion.Inverse(TicketPhysics.Slope)*rb.velocity).y>-.08f){
                landed[i]=true;sound.Plastic();
                Debug.Log("PIG ticket landed "+rb.position.ToString("F3"));
            }
        }
    }
}
}
