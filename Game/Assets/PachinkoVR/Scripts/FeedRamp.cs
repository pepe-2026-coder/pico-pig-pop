using UnityEngine;
namespace PachinkoVR {
// Metres. Body space is the tilted console with y=0 at the inlaid floor.
// Gravity is constant across the tray. Only the diagonal edge turns a rolling ball.
public sealed class FeedRamp {
    public const float Dt=.002f, Radius=.008f;
    public const int Capacity=20;
    public const float Tilt=.19f, Centre=.337f, PanelY=.8085f, Recess=.0095f;
    public const float Left=.038f, Right=-.174f, Rear=.282f, EdgeSlope=.28f;
    const float Corner=.019f, Bore=.01525f;
    static readonly float Sin=Mathf.Sin(Tilt), Cos=Mathf.Cos(Tilt);
    static readonly float EdgeLength=Mathf.Sqrt(1+EdgeSlope*EdgeSlope);
    static readonly Vector3 FrontNormal=new Vector3(-EdgeSlope,0,-1)/EdgeLength;
    static readonly Vector3 Gravity=new Vector3(0,-9.81f*Cos,9.81f*Sin);
    public static readonly Vector3 Normal=new Vector3(0,Cos,Sin);
    static readonly Vector3 Drain=new Vector3(Right+Corner,0,Front(Right+Corner)-Corner*EdgeLength);
    public static readonly Vector3 Mouth=Cabinet(Drain);
    public static float Front(float x)=>.340f+EdgeSlope*(Left-x);
    public static Vector3 Cabinet(Vector3 p){
        float z=p.z-Centre,y=p.y-Recess;
        return new Vector3(p.x,PanelY+Cos*y-Sin*z,Centre+Sin*y+Cos*z);
    }
    public static Vector3 Panel(Vector3 p){
        float z=p.z-Centre,y=p.y-PanelY;
        return new Vector3(p.x,Recess+Cos*y+Sin*z,Centre-Sin*y+Cos*z);
    }
    // The footprint below a fingertip follows world gravity, not the panel normal.
    static Vector3 Plumb(Vector3 p)=>new Vector3(p.x,0,Centre+(p.z-Centre+Sin*Recess)/Cos);
    static bool OnArc(Vector3 d)=>d.z>0&&d.x<EdgeSlope*d.z;
    public sealed class Bead {
        public Vector3 local,v,spin;
        public Vector3 pos=>Cabinet(local);
        public Quaternion orientation;
        public bool active,credit;
        public int count;
        public float age,impact;
    }
    public readonly Bead[] balls=new Bead[Capacity];
    public int Reserved{get;private set;}
    public int Active{get;private set;}
    public float Longest{get;private set;}
    public int Expired{get;private set;}
    public FeedRamp(){
        for(int i=0;i<balls.Length;i++)balls[i]=new Bead();
    }
    public static bool Inside(Vector3 p,float margin=0){
        if(p.x<Right-margin||p.x>Left+margin||p.z<Rear-margin||p.z>Front(p.x)+margin*EdgeLength)return false;
        Vector3 d=p-Drain;
        return !OnArc(d)||d.x*d.x+d.z*d.z<=(Corner+margin)*(Corner+margin);
    }
    public static bool Above(Vector3 tip)=>Inside(Plumb(tip))&&Panel(tip).y>=-.004f;
    public static Vector3 Spawn(Vector3? localTip,float u,float v,float h){
        if(localTip.HasValue&&Above(localTip.Value)){
            Vector3 tip=localTip.Value;
            Vector3 p=Plumb(tip);
            p.x=Mathf.Clamp(p.x,Right+Radius,Left-Radius);
            p.z=Mathf.Clamp(p.z,Rear+Radius,Front(p.x)-Radius*EdgeLength);
            Vector3 d=p-Drain;
            if(OnArc(d))p=Drain+Vector3.ClampMagnitude(d,Corner-Radius);
            Vector3 start=Cabinet(p);
            start.y=Mathf.Max(start.y+.009f,tip.y-.009f);
            return start;
        }
        var point=Cabinet(new Vector3(Mathf.Lerp(-.101f,.022f,u),0,Mathf.Lerp(.296f,.321f,v)));
        point.y=Mathf.Lerp(.915f,.967f,h);
        return point;
    }
    public int Drop(Vector3 position,int count=1){
        if(count<1||count>25)return -1;
        int first=-1;
        for(int i=0;i<balls.Length;i++){
            var b=balls[i];
            if(!b.active){if(first<0)first=i;continue;}
            if((position-b.pos).sqrMagnitude<4*Radius*Radius)return -1;
        }
        if(first<0)return -1;
        var bead=balls[first];
        bead.local=Panel(position);bead.v=bead.spin=Vector3.zero;
        bead.orientation=Quaternion.AngleAxis(Tilt*Mathf.Rad2Deg,Vector3.right);
        bead.active=bead.credit=true;bead.impact=bead.age=0;
        bead.count=count;Reserved+=count;Active++;
        return first;
    }
    // Once the channel trips, late balls finish rolling but cost nothing.
    public void CloseBet(){
        foreach(var b in balls)b.credit=false;
        Reserved=0;
    }
    static void Bounce(Bead b,Vector3 n,float depth,float restitution){
        if(depth<=0)return;
        b.local+=n*depth;
        float speed=-Vector3.Dot(b.v,n);
        if(speed<=0)return;
        b.impact=Mathf.Max(b.impact,speed);
        float impulse=speed*(speed>.115f?1+restitution:1);
        b.v+=n*impulse;
        // Coulomb friction at the contact point. Solid sphere I = 2/5 m r².
        Vector3 slip=Vector3.ProjectOnPlane(b.v-Radius*Vector3.Cross(b.spin,n),n);
        Vector3 friction=Vector3.ClampMagnitude(-slip*(2f/7f),.24f*impulse);
        b.v+=friction;
        b.spin-=(2.5f/Radius)*Vector3.Cross(n,friction);
    }
    static void Surface(Bead b){
        var d=b.local-Drain;
        float y=d.y;if(y>=Radius)return;
        d.y=0;
        if(d.sqrMagnitude>=Bore*Bore){
            Bounce(b,Vector3.up,Radius-y,.17f);
            b.v*=.99965f;b.spin*=.99965f;
            return;
        }
        // A straight cylindrical opening. Only its actual rim can deflect the sphere.
        float r=d.magnitude;
        if(r<Bore-Radius)return;
        Vector3 delta=d*((r-Bore)/r)+Vector3.up*Mathf.Max(0,y);
        float dist=delta.magnitude;
        if(dist>1e-7f)Bounce(b,delta/dist,Radius-dist,.17f);
    }
    static void Rails(Bead b){
        if(b.local.y>Recess+Radius)return;
        Bounce(b,Vector3.right,Right+Radius-b.local.x,.32f);
        Bounce(b,Vector3.left,b.local.x+Radius-Left,.32f);
        Bounce(b,Vector3.forward,Rear+Radius-b.local.z,.32f);
        Vector3 d=b.local-Drain;d.y=0;
        if(OnArc(d)){
            float r=d.magnitude;
            if(r>Corner-Radius)Bounce(b,-d/r,r+Radius-Corner,.26f);
        }else{
            Bounce(b,FrontNormal,Radius-(Front(b.local.x)-b.local.z)/EdgeLength,.28f);
        }
    }
    static void Pair(Bead a,Bead b){
        Vector3 n=a.local-b.local;
        if(n.sqrMagnitude>=4*Radius*Radius)return;
        float dist=n.magnitude;
        n=dist<1e-7f?Vector3.right:n/dist;
        var push=n*(Radius-.5f*dist);
        a.local+=push;b.local-=push;
        float speed=Vector3.Dot(b.v-a.v,n);
        if(speed<=0)return;
        var impulse=n*(speed*.79f);
        a.v+=impulse;b.v-=impulse;
        a.impact=Mathf.Max(a.impact,speed);
    }
    public int Step(){
        if(Active==0)return 0;
        int admitted=0;
        for(int i=0;i<balls.Length;i++){
            var b=balls[i];if(!b.active)continue;
            b.v+=Gravity*Dt;b.local+=b.v*Dt;b.age+=Dt;
        }
        for(int pass=0;pass<2;pass++)for(int i=0;i<balls.Length;i++){
            var b=balls[i];if(!b.active)continue;
            for(int j=0;j<i;j++)if(balls[j].active)Pair(b,balls[j]);
            Rails(b);Surface(b);
        }
        foreach(var b in balls){
            if(!b.active)continue;
            float speed=b.spin.magnitude;
            if(speed>.001f)b.orientation=Quaternion.AngleAxis(speed*Dt*Mathf.Rad2Deg,new Vector3(b.spin.x,Cos*b.spin.y-Sin*b.spin.z,Sin*b.spin.y+Cos*b.spin.z)/speed)*b.orientation;
            bool through=b.local.y<=-.010f;
            if(!through&&b.age<6)continue;
            Longest=Mathf.Max(Longest,b.age);
            if(!through){Expired++;Debug.LogWarning($"PIG timeout at {b.local.ToString("F4")} velocity={b.v.ToString("F3")}");}
            if(b.credit){Reserved-=b.count;if(through)admitted+=b.count;}
            Active--;b.active=b.credit=false;
        }
        return admitted;
    }
}
}
