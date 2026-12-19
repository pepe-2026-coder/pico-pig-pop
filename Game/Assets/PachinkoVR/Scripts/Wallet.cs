using UnityEngine;
namespace PachinkoVR {
public partial class PachinkoPrototype {
    Transform wallet,refill,exchange,collectExchange,walletHint,lowBalance;
    bool walletActive;
    float nextWalletAction;
    TextMesh balance,stubs,pop;

    Vector3 gaze,popAt;
    readonly SteadyTarget palmAim=new SteadyTarget();
    readonly TouchGate palmPress=new TouchGate();
    float dwell,linger,popStart=-5;
    void SetupWallet(){
        wallet=Node("Wallet");
        Transform ActionFace(string name){
            var item=Node(name);
            item.SetParent(wallet,false);
            item.localPosition=new Vector3(0,-.06f,.002f);
            return item;
        }
        refill=ActionFace("Refill");
        exchange=ActionFace("Exchange");
        collectExchange=ActionFace("CollectExchange");
        walletHint=ActionFace("WalletHint");
        lowBalance=Node("LowBalance");
        lowBalance.localPosition=new Vector3(-.19f,1.297f,-.344f);
        TextMesh Amount(float x){
            var label=Label("Count",Vector3.zero,.03f);
            label.transform.SetParent(wallet,false);
            label.transform.localPosition=new Vector3(x,-.012f,.003f);
            return label;
        }
        balance=Amount(.062f);stubs=Amount(-.062f);
        wallet.gameObject.SetActive(false);
        pop=Label("Prize",Vector3.zero,.055f);
        pop.gameObject.SetActive(false);
    }
    int tradeLevel=-1;
    Mesh tradeLabel,collectLabel;
    void ExchangeLabels(){
        if(menu==null||tradeLevel==game.VipLevel)return;
        void Show(Transform action,string id,ref Mesh label){
            if(!label){
                // Preserve the original action plane and its focus overlay.
                action.GetComponent<Renderer>().enabled=false;
                var sticker=menu.Sticker(id,action);
                sticker.localRotation=Quaternion.Euler(0,180,0);
                label=sticker.GetComponent<MeshFilter>().sharedMesh;
            }else menu.SetSticker(label,id);
        }
        Show(exchange,"palmTrade"+game.VipLevel,ref tradeLabel);
        Show(collectExchange,"palmCollect"+game.VipLevel,ref collectLabel);
        tradeLevel=game.VipLevel;
    }
    void WalletValues(){
        ExchangeLabels();
        balance.text=game.TotalBalls.ToString();
        stubs.text=game.TotalTickets.ToString();
        bool pendingOnly=game.CanExchange&&game.Tickets==0;
        refill.gameObject.SetActive(game.CanRefill);
        exchange.gameObject.SetActive(game.CanRedeem);
        collectExchange.gameObject.SetActive(pendingOnly);
        walletActive=game.CanRefill||game.CanRedeem||pendingOnly;
        walletHint.gameObject.SetActive(!walletActive);
        lowBalance.gameObject.SetActive(run==null&&game.Phase==Core.RoundPhase.GameOver);
    }
    void UseWallet(){
        if(Time.unscaledTime<nextWalletAction)return;
        bool free=game.CanRefill;
        if(game.CanExchange&&game.Tickets==0)CollectSlips();
        if(!(free?game.Refill():game.RedeemOne()))return;
        nextWalletAction=Time.unscaledTime+.32f;
        sound.Card();
        PlayerPrefs.Save();
        Debug.Log($"PIG wallet free={free} tickets={game.TotalTickets} balls={game.TotalBalls}");
    }
    bool WalletInput(Hand left,Hand right){
        refillLit=false;
        Vector3 sight=left.palm-head.position;
        bool open=wallet.gameObject.activeSelf;
        float dt=Time.unscaledDeltaTime;
        bool visible=left.valid&&!grabbed&&owner==null&&sight.magnitude>.17f&&
            Vector3.Dot(left.normal,-sight.normalized)>(open?.31f:.53f)&&left.normal.y>(open?-.14f:.02f);
        bool looking=visible&&Vector3.Dot(sight.normalized,gaze)>(open?.972f:.981f);
        dwell=looking&&!left.fist&&!left.down?dwell+Mathf.Min(.022f,dt):0;
        if(!open&&dwell<.19f)return looking;
        if(!visible){wallet.gameObject.SetActive(false);linger=0;return open;}
        if(!open){
            palmPress.Reset();palmAim.Clear();
            Debug.Log("PIG pocket open");
        }
        var pos=left.palm-sight.normalized*.065f+head.up*.105f;
        wallet.position=open?Vector3.Lerp(wallet.position,pos,1-Mathf.Exp(-Time.deltaTime*17)):pos;
        wallet.rotation=Quaternion.LookRotation(head.position-wallet.position,Vector3.up);
        var ray=new Ray(wallet.InverseTransformPoint(head.position),wallet.InverseTransformDirection(gaze));
        float t=ray.direction.z<-.001f?-ray.origin.z/ray.direction.z:-1;
        var hit=ray.GetPoint(t);
        bool over=t>0&&Mathf.Abs(hit.x)<.146f&&hit.y<.108f&&hit.y>-.157f;
        bool button=over&&Mathf.Abs(hit.x)<.111f&&Mathf.Abs(hit.y+.06f)<.03f;
        var finger=refill.InverseTransformPoint(right.tip);
        bool touching=right.valid&&Mathf.Abs(finger.x)<.111f&&Mathf.Abs(finger.y)<.022f&&Mathf.Abs(finger.z)<.019f;
        bool TouchLink(Transform link,float width){
            var f=link.InverseTransformPoint(right.tip);
            return right.valid&&Mathf.Abs(f.x)<width&&Mathf.Abs(f.y)<.024f&&Mathf.Abs(f.z)<.019f;
        }
        bool shopTap=TouchLink(shopLink,.099f),helpTap=TouchLink(helpLink,.024f);
        bool links=over&&Mathf.Abs(hit.y+.124f)<.027f;
        bool shopAim=links&&Mathf.Abs(hit.x-.026f)<.1f;
        bool helpAim=links&&Mathf.Abs(hit.x+.105f)<.025f;
        // Keep one opaque face per link. A translucent overlay can occlude the label in passthrough.
        shopLink.gameObject.SetActive(!(shopTap||shopAim));
        shopHover.gameObject.SetActive(shopTap||shopAim);
        helpLink.gameObject.SetActive(!(helpTap||helpAim));
        helpHover.gameObject.SetActive(helpTap||helpAim);
        bool anyTap=touching||shopTap||helpTap;
        linger=looking||over||anyTap?.45f:linger-Time.deltaTime;
        wallet.gameObject.SetActive(linger>0);
        refillLit=walletActive&&(button||touching);
        int target=shopAim?1:helpAim?2:button&&walletActive?3:-1;
        int contact=shopTap?1:helpTap?2:touching&&walletActive?3:-1;
        bool aimed=palmAim.Sample(target,dt,.10f);
        bool touch=palmPress.Sample(right.pointing?contact:-1,
            right.valid&&!anyTap&&(Mathf.Abs(finger.z)>.032f||Mathf.Abs(finger.x)>.145f||Mathf.Abs(finger.y)>.117f),dt,.088f);
        // The palm holding the wallet cannot select its own buttons.
        int chosen=touch?contact:aimed&&right.edge&&(!anyTap||contact==target)?target:-1;
        if(open&&chosen>=0){
            palmAim.Clear();palmPress.Reset();
            if(chosen==3)UseWallet();else OpenMenu(chosen==2);
        }
        return true;
    }
    void Celebrate(int slot){
        Burst(24);
        popStart=Time.time;
        popAt=new Vector3(Mathf.Clamp(.246f-.042f*slot,-.16f,.16f),.872f,.167f);
        pop.text="+"+game.RoundReward;
        pop.transform.localScale=Vector3.zero;
        pop.transform.localPosition=popAt;
        pop.gameObject.SetActive(true);
    }
    void RewardPop(){
        if(!pop.gameObject.activeSelf)return;
#if PIG_STEAMVR
        var missed=pop.transform.GetChild(0).gameObject;
        bool show=string.IsNullOrEmpty(pop.text)&&!menu.Visible;
        if(missed.activeSelf!=show)missed.SetActive(show);
#endif
        float t=(Time.time-popStart)/1.05f;
        if(t>=1){pop.gameObject.SetActive(false);return;}
        float m=Mathf.Clamp01(t*5)-1;
        float ease=1+2.70158f*m*m*m+1.70158f*m*m;
        pop.transform.localScale=Vector3.one*ease*Mathf.Clamp01((1-t)*5);
        pop.transform.localPosition=popAt+Vector3.up*(.13f*(1-(1-t)*(1-t)));
        pop.transform.rotation=Quaternion.LookRotation(pop.transform.position-head.position);
    }
}
}
