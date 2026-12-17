using UnityEngine;
using PachinkoVR.Core;

namespace PachinkoVR {
// The deck follows the lift. The sleeping crew member is attached to the floor stand.
internal sealed class PirateRig {
    public readonly Transform deck,camp,captain,arm,gun;
    public readonly Vector3 mount=new Vector3(-.133f,1.425f,-.376f);
    public PirateRig(ShopArt art,Transform stand,Transform upper){
        deck=art.Model("PirateDeck",upper);
        camp=art.Model("PirateCamp",stand);
        captain=art.Model("PirateCaptain",deck);
        captain.localPosition=new Vector3(.086f,1.372f,-.383f);
        arm=art.Model("PirateSaber",captain);
        arm.localPosition=new Vector3(-.038f,.046f,.008f);
        gun=art.Model("PirateGun",deck);
        gun.SetLocalPositionAndRotation(mount,Quaternion.Euler(-14,15,0));
    }
    public void Show(bool enabled){
        deck.gameObject.SetActive(enabled);camp.gameObject.SetActive(enabled);
    }
}

public partial class PachinkoPrototype {
    readonly Vector2[] landings=new Vector2[43];
    readonly System.Random cannonRandom=new System.Random();
    int landingCount;
    Transform pirateNote;
    Volley volley;

    // Sample a gap between two peg rows from a real successful shot on this device.
    // Keeping the lowest Y above -.05 also separates the prize from every portal.
    static bool Landing(Vector2 p,float row)=>Mathf.Abs(p.x)<.214f&&Mathf.Abs(p.y-row)<.002f;
    sealed class Volley {
        enum Phase { Waiting, Order, Flying, Open, Sinking }
        Phase phase;
        const float Flight=.43f;
        readonly PirateRig ship;
        readonly Transform playfield,hole,shell;
        readonly Transform[] smoke=new Transform[9],sparks=new Transform[9];
        readonly PachinkoPrototype owner;
        float age,wait=4,clock;
        Vector3 muzzle,end;
        Quaternion heading;
        public Vector2 Center{get;private set;}
        public bool Open=>phase==Phase.Open;
        public bool Airborne=>phase==Phase.Flying;
        public Volley(PachinkoPrototype game){
            owner=game;ship=game.art.Crew;playfield=game.ball.parent;
            hole=game.menu.Sticker("lootHole",playfield);
            hole.localRotation=Quaternion.Euler(90,180,0);
            var rim=game.art.Model("PirateRim",hole);
            rim.localRotation=Quaternion.Inverse(hole.localRotation);
            shell=game.art.Model("PirateShot",ship.deck);
            for(int i=0;i<smoke.Length;i++){
                smoke[i]=game.art.Model("PirateSmoke",ship.deck);
                sparks[i]=game.menu.Sticker("star",ship.deck);
            }
            Show(false);
        }
        void Set(Transform t,bool on){
            if(t.gameObject.activeSelf!=on)t.gameObject.SetActive(on);
        }
        public void Show(bool visible){
            Set(hole,visible&&(Open||phase==Phase.Sinking));Set(shell,visible&&Airborne);
            for(int i=0;i<smoke.Length;i++){
                Set(smoke[i],visible&&Open&&age<.47f);
                Set(sparks[i],visible&&Open&&age<.58f);
            }
        }
        void Order(){
            int n=owner.cannonRandom.Next(owner.landingCount);
            Center=owner.landings[n];
            var point=new Vector3(-Center.x,.0015f,Center.y);
            hole.localPosition=point;
            end=ship.deck.InverseTransformPoint(playfield.TransformPoint(point));
            heading=Quaternion.LookRotation(end-ship.mount+Vector3.up*(4.905f*Flight*Flight),Vector3.up);
            muzzle=ship.mount+heading*Vector3.forward*.101f;
            phase=Phase.Order;age=0;
            if(owner.live)owner.sound.Bell(1);
        }
        void Blast(float elapsed){
            float t=Mathf.Clamp01(elapsed/.47f);
            for(int i=0;i<smoke.Length;i++){
                float a=i*2.4f;
                var d=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                smoke[i].localPosition=end+d*(.025f+.098f*t)+Vector3.up*(.02f+.081f*t);
                smoke[i].localScale=Vector3.one*((1-t)*(1.1f+1.22f*Mathf.Sin(t*Mathf.PI)));
                float f=Mathf.Clamp01(elapsed/.58f);
                sparks[i].localPosition=end+d*(.019f+.102f*f)+Vector3.up*(.019f+(.29f+i%3*.09f)*f*(1-f));
                sparks[i].localScale=Vector3.one*((1-f)*.93f);
                sparks[i].localRotation=Quaternion.Euler(0,180,i*36+f*200);
            }
        }
        public void Step(float dt){
            clock+=dt;age+=dt;
            if(phase==Phase.Waiting&&age>=wait&&owner.landingCount>0)Order();
            float order=phase==Phase.Order?Mathf.SmoothStep(0,1,age/.52f):Airborne?1-Mathf.SmoothStep(0,1,age/.16f):0;
            ship.captain.localRotation=Quaternion.Euler(order*10,-9*Mathf.Sin(clock*1.25f),3*Mathf.Sin(clock*2.1f));
            ship.arm.localRotation=Quaternion.Euler(0,0,19+7*Mathf.Sin(clock*2.5f)-order*36);
            if(phase==Phase.Order){
                ship.gun.localRotation=Quaternion.RotateTowards(ship.gun.localRotation,heading,dt*180);
                if(age>=.78f){
                    phase=Phase.Flying;age=0;
                    ship.gun.localRotation=heading;
                    if(owner.live)owner.sound.Cannon(false);
                }
            }
            if(Airborne){
                float u=Mathf.Clamp01(age/Flight);
                ship.gun.localPosition=ship.mount-heading*Vector3.forward*(.039f*Mathf.Sin(Mathf.PI*Mathf.Sqrt(u)));
                shell.localPosition=Vector3.Lerp(muzzle,end,u)+Vector3.up*(4.905f*Flight*Flight*u*(1-u));
                shell.localRotation=Quaternion.Euler(u*460,u*240,0);
                if(u>=1){
                    phase=Phase.Open;age=0;ship.gun.localPosition=ship.mount;
                    if(owner.live)owner.sound.Cannon(true);
                }
            }
            if(Open){
                hole.localScale=Vector3.one*(1+.14f*Mathf.Sin(22*age)*Mathf.Exp(-5*age));
                if(age<.58f)Blast(age);
            }else if(phase==Phase.Sinking){
                hole.localScale=Vector3.one*(1-Mathf.SmoothStep(0,1,age/.25f));
                if(age>=.25f){phase=Phase.Waiting;age=0;wait=10+(float)owner.cannonRandom.NextDouble()*6;}
            }
            Show(true);
        }
        public bool Capture(Vector2 p){
            if(!Open||(p-Center).sqrMagnitude>.0215f*.0215f)return false;
            phase=Phase.Sinking;age=0;
            return true;
        }
    }

    void PirateFrame(float dt){
        bool ship=game.CabinetSkin==Good.Pirate;
        if(!ship||run!=null){
            volley?.Show(false);
            return;
        }
        if(volley==null)volley=new Volley(this);
        if(!PauseBonus)volley.Step(dt);
    }
    // Route a capture through the same lit channel settlement, including tickets
    // and the existing gift animation. A captured ball never reaches a second slot.
    int TreasureSlot(Vector2 p){
        if(volley==null||game.CabinetSkin!=Good.Pirate||run!=null||game.Phase!=RoundPhase.InPlay||!volley.Open)return -1;
        int slot=System.Array.IndexOf(game.LitChannels,true);
        return slot>=0&&volley.Capture(p)?slot:-1;
    }
}
}
