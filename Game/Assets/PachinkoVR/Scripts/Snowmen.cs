using UnityEngine;
using PachinkoVR.Core;

namespace PachinkoVR {
public partial class PachinkoPrototype {
    const float SnowScale=.42f, SnowFootprint=.015f;
    public const float SnowContact=Table.BallRadius+.0176f*SnowScale;
    // All waypoints are in Table coordinates. Keep the launcher, the upper
    // portal paths and the bottom channel lights clear of both walkers.
    sealed class SnowWalker {
        const int SolidParts=5;
        const float ScatterTime=.56f,Deck=.00065f;
        readonly System.Random random;
        readonly Table table;
        readonly int side;
        readonly Transform anchor,print;
        readonly Transform[] pieces=new Transform[SolidParts+7];
        readonly Vector3[] origins=new Vector3[SolidParts+7];
        readonly Quaternion[] initial=new Quaternion[SolidParts+7];
        public Vector2 At{get;private set;}
        public bool Alive=>cooldown<=0;
        Vector2 goal,velocity;
        Vector3 kick;
        float stride,speed,cooldown,pause,age,yaw;
        public SnowWalker(Transform parent,ShopMenu menu,ShopArt art,Table table,System.Random random,int side){
            this.random=random;this.side=side;this.table=table;
            var style=side>0?"Red":"Mint";
            anchor=new GameObject("Snow "+style).transform;
            anchor.SetParent(parent,false);
            anchor.localScale=Vector3.one*SnowScale;
            print=menu.Sticker("snowPrint",anchor);
            print.localPosition=Vector3.down*.0004f;
            print.localRotation=Quaternion.Euler(90,180,0);
            pieces[0]=art.Model("SnowBody"+style,anchor);
            pieces[1]=art.Model("SnowHead",anchor);
            pieces[2]=art.Model("SnowHat"+style,anchor);
            for(int i=3;i<pieces.Length;i++)pieces[i]=art.Model(i<SolidParts?"SnowBoot":"SnowPuff",anchor);
            Place(Point());
        }
        float Range(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)random.NextDouble());
        Vector2 Point(){
            Vector2 p;
            do{p=new Vector2(side*Range(.045f,.197f),Range(-.063f,.127f));}
            while(!table.ClearOfPegs(p,p,SnowFootprint));
            return p;
        }
        void Turn(){
            speed=Range(.032f,.056f);
            // Try nearby destinations first. If boxed in, stop briefly and pick again.
            for(int i=0;i<32;i++){
                var p=At+new Vector2(Range(-.075f,.075f),Range(-.075f,.075f));
                if(p.x*side<.045f||p.x*side>.197f||p.y<-.063f||p.y>.127f)continue;
                if((p-At).sqrMagnitude<.018f*.018f||!table.ClearOfPegs(At,p,SnowFootprint))continue;
                goal=p;
                return;
            }
            goal=At;
        }
        public void Place(Vector2 p){
            At=p;velocity=Vector2.zero;cooldown=pause=age=0;stride=Range(0,6.28f);yaw=0;
            Turn();
            anchor.gameObject.SetActive(true);print.gameObject.SetActive(true);
            for(int i=0;i<pieces.Length;i++){
                pieces[i].gameObject.SetActive(i<SolidParts);
                pieces[i].localScale=Vector3.one;
            }
            Pose(0);
        }
        void Respawn(Vector2 ball){
            Vector2 p;
            do{p=Point();}while((p-At).sqrMagnitude<.06f*.06f||(p-ball).sqrMagnitude<.05f*.05f);
            Place(p);
        }
        void Pose(float step){
            anchor.localPosition=new Vector3(-At.x,Deck,At.y);
            float sway=Mathf.Sin(stride),lift=.0026f*Mathf.Abs(sway);
            var tilt=Quaternion.Euler(-16,yaw,8*sway);
            var neck=new Vector3(-.002f*sway,.0195f+lift,0);
            pieces[0].SetLocalPositionAndRotation(neck,tilt);
            var face=neck+tilt*Vector3.up*.024f;
            var nod=tilt*Quaternion.Euler(-6+3*Mathf.Cos(stride*2),0,sway*4);
            pieces[1].SetLocalPositionAndRotation(face,nod);
            pieces[2].SetLocalPositionAndRotation(face+nod*Vector3.up*.010f,nod*Quaternion.Euler(0,0,side*8));
            for(int i=3;i<5;i++){
                int s=i==3?-1:1;
                pieces[i].SetLocalPositionAndRotation(new Vector3(s*.008f,.0045f+Mathf.Max(0,step*s)*.005f,
                    .003f+s*.004f*Mathf.Cos(stride)),Quaternion.Euler(0,yaw+s*9,0));
            }
        }
        public void Tick(float dt,Vector2 ball){
            age+=dt;
            if(!Alive){
                cooldown-=dt;
                if(Alive)Respawn(ball);
                else if(age<ScatterTime)Scatter();
                else if(anchor.gameObject.activeSelf)anchor.gameObject.SetActive(false);
                return;
            }
            if(pause>0){pause-=dt;velocity=Vector2.zero;return;}
            var direction=(goal-At).normalized;
            velocity=direction*speed;
            yaw=Mathf.MoveTowards(yaw,-direction.x*30,dt*145);
            At=Vector2.MoveTowards(At,goal,dt*speed);
            stride+=dt*speed*305;
            Pose(Mathf.Sin(stride));
            if(At==goal){pause=Range(.12f,.65f);Turn();}
        }
        public bool Hit(Table shot){
            var delta=At-shot.p;
            if(!Alive||delta.sqrMagnitude>SnowContact*SnowContact)return false;
            // Soft, breakable target. Transfer normal momentum once, leaving the
            // tangential velocity intact. The marble continues through the debris.
            var relative=shot.v-velocity;
            var normal=delta.sqrMagnitude>1e-10f?delta.normalized:relative.normalized;
            float closing=Vector2.Dot(relative,normal);
            if(closing<=0)return false;
            const float massRatio=.35f,restitution=.25f;
            var impulse=normal*(closing*(1+restitution)*massRatio/(1+massRatio));
            shot.v-=impulse;
            var travel=Vector2.ClampMagnitude((velocity+impulse/massRatio)*.064f,.061f);
            kick=new Vector3(-travel.x,0,travel.y)/SnowScale;
            cooldown=Range(6,10);age=0;print.gameObject.SetActive(false);
            for(int i=0;i<pieces.Length;i++){
                if(i>=SolidParts)pieces[i].gameObject.SetActive(true);
                origins[i]=i<SolidParts?pieces[i].localPosition:Vector3.up*.03f;
                initial[i]=pieces[i].localRotation;
            }
            Scatter();
            return true;
        }
        void Scatter(){
            float t=age/ScatterTime;
            float slide=t*(2-t),scale=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.27f,1,t));
            for(int i=0;i<pieces.Length;i++){
                float a=i*2.4f+side;
                float distance=i<SolidParts?.043f:.073f;
                var pos=origins[i]+(kick+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*distance)*slide;
                // Low arcs under the cover. Spin the wide arms and boots parallel to the deck.
                bool flat=i==0||i==3||i==4;
                float floor=i==0?.019f:i==1?.024f:i==2?.021f:flat?.0045f:.012f;
                float top=(.0355f-Deck)/SnowScale-(i==0?.033f:floor)*scale;
                float hop=i==2?.009f:i<SolidParts?.019f:.032f;
                pos.y=Mathf.Min(top,Mathf.Lerp(origins[i].y,floor*scale,t*t)+hop*4*t*(1-t));
                pieces[i].localPosition=pos;
                pieces[i].localRotation=Quaternion.Euler(flat?0:315*t,side*t*207,flat?0:Mathf.Sin(a)*t*384)*initial[i];
                pieces[i].localScale=Vector3.one*scale;
            }
        }
    }
    Transform snowStage;
    SnowWalker[] walkers;
    void SnowFrame(float dt){
        bool enabled=game.CabinetSkin==Good.Noel;
        if(!snowStage){
            if(!enabled)return;
            snowStage=new GameObject("Christmas walkers").transform;
            snowStage.SetParent(ball.parent,false);
            var snowRandom=Application.isPlaying?new System.Random():new System.Random(1225);
            walkers=new[]{new SnowWalker(snowStage,menu,art,board,snowRandom,1),new SnowWalker(snowStage,menu,art,board,snowRandom,-1)};
        }
        if(snowStage.gameObject.activeSelf!=enabled)snowStage.gameObject.SetActive(enabled);
        if(!enabled||PauseBonus)return;
        foreach(var walker in walkers)walker.Tick(dt,InFlight?board.p:Vector2.zero);
    }
    void HitSnow(){
        if(walkers==null||game.CabinetSkin!=Good.Noel)return;
        foreach(var walker in walkers){
            if(!walker.Hit(board)||!game.SnowTicket())continue;
            DropSnowTicket(walker.At);
            if(live){sound.Bell(3);PlayerPrefs.Save();}
        }
    }
}
}
