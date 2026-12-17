using UnityEngine;
using PachinkoVR.Core;
namespace PachinkoVR {
public partial class PachinkoPrototype {
    readonly TextMesh[] fields=new TextMesh[10];
    // 0..4 feed, start, pull, payout, cards. 5/6 are the side grips, 7 the wrist button.
    readonly Material[] highlight=new Material[8];
    readonly System.Collections.Generic.List<Renderer>[] covers=new System.Collections.Generic.List<Renderer>[8];
    readonly float[] intensity=new float[8];
    int focusId=-1;
    bool refillLit,leftLit,rightLit;
    Material shade,gauge;
    GameObject curtain;
    float tension,anticipate,releaseAt;
    TextMesh powerValue;
    int displayed=-1;
    readonly Vector3[] velocity=new Vector3[60];
    readonly Transform[] sparks=new Transform[24];
    readonly Vector3[] motion=new Vector3[24];
    readonly float[] life=new float[24];
    Transform meter;
    TextMesh pending;
    Material glow;
    TrailRenderer trail;
    int nextSpark,queued;
    float pace=1,spawnTime,accumulator,clink;
    Material Bright(Color tint){
        return new Material(Resources.Load<Shader>("Polished")){color=tint};
    }
    void SetupEffects(){
        for(int i=0;i<9;i++){
            float y=i<3?1.199f:i<6?1.088f:1.029f;
            fields[i]=Label("Value"+i,new Vector3((1-i%3)*.182f-(i>=6?.032f:0),y,-.345f),i>=6?.022f:.043f);
        }
        fields[9]=Label("Odds",new Vector3(-.198f,1.297f,-.345f),.03f);
        SetupWallet();
        var shader=Resources.Load<Shader>("Focus");
        for(int i=0;i<highlight.Length;i++){
            highlight[i]=new Material(shader);
            covers[i]=new System.Collections.Generic.List<Renderer>();
        }
        foreach(var face in new[]{refill,exchange,collectExchange})Cover(face.GetComponent<Renderer>(),7);
        SetupCards();
        foreach(var part in Node("GrabLeft").GetComponentsInChildren<Renderer>())Cover(part,5);
        foreach(var part in Node("GrabRight").GetComponentsInChildren<Renderer>())Cover(part,6);
        int registered=0;
        string[][] names={new[]{"Deposit","TrayLip","Slot"},new[]{"Cap","Bezel"},new[]{"Grip","Neck","Shaft"},new[]{"BinFloor","BinFront","Bracket","PrizeOutlet"}};
        foreach(var part in root.GetComponentsInChildren<Renderer>()){
            for(int i=0;i<names.Length;i++)foreach(string id in names[i])
                if(part.name.StartsWith(id)&&part.name!="DepositLabel"){Cover(part,i);registered++;}
        }
        Debug.Log("PIG focus parts="+registered);
        for(int i=0;i<12;i++)Node("Light_"+(i+1)).GetComponent<Renderer>().sharedMaterial=lamps[i]=Bright(Color.red);
        var steel=Bright(Color.white);steel.SetFloat("_Steel",1);
        chip.GetComponent<Renderer>().sharedMaterial=steel;
        glow=Bright(new Color(1,.56f,.14f));
        Transform Primitive(PrimitiveType type,Transform parent){
            var g=GameObject.CreatePrimitive(type);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent,false);
            g.GetComponent<Renderer>().sharedMaterial=glow;
            return g.transform;
        }
        meter=Primitive(PrimitiveType.Quad,root);
        meter.localPosition=new Vector3(-.18f,.799f,.535f);
        meter.localScale=new Vector3(.064f,.178f,1);
        gauge=new Material(Resources.Load<Shader>("Power"));
        meter.GetComponent<Renderer>().sharedMaterial=gauge;
        meter.gameObject.SetActive(false);
        powerValue=Label("Power %",Vector3.zero,.017f);
        powerValue.gameObject.SetActive(false);
        curtain=Primitive(PrimitiveType.Quad,head).gameObject;
        curtain.transform.localPosition=Vector3.forward*.4f;
        curtain.transform.localScale=Vector3.one*3;
        shade=new Material(Resources.Load<Shader>("SoftFocus"));
        curtain.GetComponent<Renderer>().sharedMaterial=shade;
        curtain.SetActive(false);
        for(int i=0;i<sparks.Length;i++){
            sparks[i]=Primitive(PrimitiveType.Cube,ball.parent);
            sparks[i].gameObject.SetActive(false);
        }
        trail=ball.gameObject.AddComponent<TrailRenderer>();
        trail.sharedMaterial=Bright(new Color(1,.31f,.06f));
        trail.time=.085f;trail.startWidth=.014f;trail.endWidth=0;trail.minVertexDistance=.002f;
        trail.emitting=false;
    }
    void UpdatePanel(){
        WalletValues();
        pending.text=game.PendingTickets>0?"x "+game.PendingTickets:"";
        int[] values={game.Bet,game.Potential,PachinkoSession.TicketCount(game.Potential),game.LastBet,game.LastReward,
            PachinkoSession.TicketCount(game.LastReward),game.Chips,game.PayoutTray,game.Tickets};
        for(int i=0;i<9;i++){
            string text=values[i].ToString();
            if((i==1||i==2)&&game.Multiplier==0)text="--";
            fields[i].text=text;
            fields[i].characterSize=(i>=6?.022f:.043f)/8*Mathf.Min(1,5f/text.Length);
            fields[i].color=i<3?new Color(.38f,1,.84f):new Color(1,.79f,.41f);
        }
        fields[9].text=game.Phase==RoundPhase.GameOver?"":game.Multiplier==0?"--":"x"+game.Multiplier;
    }
    void Highlight(int focus){focusId=focus;}
    void Cover(Renderer part,int index){
        var filter=part.GetComponent<MeshFilter>();
        if(!filter||!filter.sharedMesh)return;
        var child=new GameObject("White wash");
        child.transform.SetParent(part.transform,false);
        child.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
        var face=child.AddComponent<MeshRenderer>();
        face.sharedMaterial=highlight[index];
        face.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        face.receiveShadows=false;face.enabled=false;
        covers[index].Add(face);
    }
    void FadeFocus(float dt){
        for(int i=0;i<intensity.Length;i++){
            bool on=i==5?leftLit:i==6?rightLit:i==7?refillLit:i==focusId;
            float amount=Mathf.MoveTowards(intensity[i],on?1:0,dt*(on?7:5));
            if(amount==intensity[i])continue;
            if(amount==0||intensity[i]==0)foreach(var face in covers[i])face.enabled=amount>0;
            intensity[i]=amount;
            highlight[i].SetFloat("_Opacity",Mathf.SmoothStep(0,1,amount));
        }
    }
    void Gauge(){
        bool show=Ready&&(pull>.001f||action==2);
        if(meter.gameObject.activeSelf!=show){
            meter.gameObject.SetActive(show);powerValue.gameObject.SetActive(show);
        }
        if(!show)return;
        var rotation=Quaternion.LookRotation(meter.position-head.position);
        meter.rotation=rotation;
        powerValue.transform.SetPositionAndRotation(meter.position+rotation*Vector3.down*.078f,rotation);
        int percent=Mathf.RoundToInt(pull*100);
        if(percent!=displayed){displayed=percent;powerValue.text=percent+"%";}
        gauge.SetFloat("_Power",pull);
    }
    void QueuePrize(){
        queued+=game.RoundReward;
        QueueCards(PachinkoSession.TicketCount(game.RoundReward));
    }
    void ClearTray(){
        for(int i=0;i<shown;i++)rewards[i].gameObject.SetActive(false);
        shown=queued=0;
    }
    // Local coordinates keep the tray and its contents together during a two-hand move.
    void Tray(float dt){
        if(queued>0&&Time.time>=spawnTime){
            int k=shown<rewards.Length?shown++:Random.Range(0,shown);
            if(!rewards[k])rewards[k]=Instantiate(chip,chip.parent);
            rewards[k].gameObject.SetActive(true);
            rewards[k].localPosition=new Vector3(0,.564f,.43f);
            velocity[k]=new Vector3(Random.Range(-.64f,.64f),-.35f,Random.Range(.19f,.57f));
            spawnTime=Time.time+.042f;queued--;
        }
        for(int i=0;i<shown;i++){
            var p=rewards[i].localPosition;
            var v=velocity[i]+Vector3.down*(9.81f*dt);
            p+=v*dt;
            if(p.y<.428f){
                if(v.y<-.48f&&Time.time>clink){sound.Payout(i);clink=Time.time+.036f;}
                p.y=.428f;v.y=v.y<-.12f?-v.y*.44f:0;v.x*=.979f;v.z*=.979f;
            }
            if(Mathf.Abs(p.x)>.136f){p.x=Mathf.Sign(p.x)*.136f;v.x*=-.56f;}
            if(p.z<.423f||p.z>.526f){p.z=Mathf.Clamp(p.z,.423f,.526f);v.z*=-.56f;}
            for(int j=0;j<i;j++){
                var d=p-rewards[j].localPosition;
                float sq=d.sqrMagnitude;
                if(sq>=.000256f||sq<1e-10f)continue;
                float length=Mathf.Sqrt(sq);d/=length;
                var push=d*((.016f-length)*.5f);
                p+=push;rewards[j].localPosition-=push;
                var impulse=d*Mathf.Max(0,Vector3.Dot(velocity[j]-v,d)*.76f);
                v+=impulse;velocity[j]-=impulse;
            }
            rewards[i].localPosition=p;velocity[i]=v;
        }
    }
    void Burst(int count=6){
        for(int i=0;i<count;i++){
            int k=nextSpark++%sparks.Length;
            var t=sparks[k];t.gameObject.SetActive(true);t.localPosition=ball.localPosition;
            motion[k]=Random.insideUnitSphere*(count>10?.8f:.36f)+Vector3.up*(count>10?.58f:.23f);
            t.localRotation=Quaternion.LookRotation(motion[k]);life[k]=count>10?.31f:.135f;
        }
    }
    void Effects(){
        float dt=Mathf.Min(Time.deltaTime,.05f);
        AnimateCards(dt);
        FadeFocus(dt);
        accumulator+=dt;
        while(accumulator>=.005f){Tray(.005f);accumulator-=.005f;}
        Gauge();
        for(int i=0;i<life.Length;i++)if(life[i]>0){
            life[i]-=dt;
            sparks[i].localPosition+=motion[i]*dt;
            sparks[i].localScale=new Vector3(.002f,.002f,.011f)*Mathf.Max(0,life[i]/.135f);
            if(life[i]<=0)sparks[i].gameObject.SetActive(false);
        }
        bool play=game.Phase==RoundPhase.InPlay&&!returning;
        trail.emitting=play;
        // Build anticipation over the lower half. Short direction changes do not restart the fade.
        if(play&&board.p.y>-.046f&&board.p.x<.243f&&board.v.y>0){
            float projected=board.p.x+Mathf.Clamp(board.v.x*.085f,-.035f,.035f);
            for(int i=0;i<12;i++){
                if(!game.LitChannels[i])continue;
                float dx=Mathf.Abs(projected+.246f-.042f*i);
                if(dx<.086f)anticipate=Time.time+.18f;
                if(dx<.051f&&board.p.y>.058f)releaseAt=Time.time+.105f;
            }
        }
        bool near=play&&Time.time<anticipate;
        tension=Mathf.MoveTowards(tension,near?1:0,dt/(near?.56f:.52f));
        pace=Mathf.MoveTowards(pace,play&&Time.time<releaseAt?.82f:1,dt*.85f);
        trail.time=.08f+tension*.048f;
        trail.sharedMaterial.color=Color.Lerp(new Color(1,.16f,.04f),new Color(1,.69f,.12f),tension);
        for(int i=0;i<12;i++)if(game.LitChannels[i])
            lamps[i].color=new Color(.95f,.17f*tension,.035f);
        RewardPop();
    }
    void LateUpdate(){
        if(!live)return;
        bool visible=tension>0&&!grabbed&&!wallet.gameObject.activeSelf&&!menu.Visible;
        if(curtain.activeSelf!=visible)curtain.SetActive(visible);
        if(!visible)return;
        shade.SetVector("_Ball",ball.position);
        shade.SetFloat("_Amount",Mathf.SmoothStep(0,1,tension));
    }
}
}

