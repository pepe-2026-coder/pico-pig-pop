using UnityEngine;
using PachinkoVR.Core;

namespace PachinkoVR {
public partial class PachinkoPrototype {
    const string GiftPending="pig.box.pending";
    const string FirstGift="pig.firstGift";
    Transform mascot,parcel,lid,catchHint,thanks;
    readonly Transform[] stars=new Transform[16];
    float festivalAge=20,boxAge=20,openAge=20;
    bool giftWaiting;
    static readonly Color DarkPocket=new Color(.04f,.07f,.09f);
    void InitFestival(){
        mascot=art.Model("CrownPig",root);
        parcel=art.Model("StarBox",root);
        lid=art.Model("StarLid",parcel);
        catchHint=Badge("unwrap",Vector3.zero);
        thanks=Badge("unwrapped",Vector3.zero);
        for(int i=0;i<stars.Length;i++){
            stars[i]=Badge("star",Vector3.zero);
            stars[i].gameObject.SetActive(false);
        }
        mascot.gameObject.SetActive(false);
        parcel.gameObject.SetActive(false);
        catchHint.gameObject.SetActive(false);
        thanks.gameObject.SetActive(false);
        // Returning to an interrupted gift cannot create a second ticket.
        if(Application.isPlaying&&PlayerPrefs.GetInt(GiftPending)!=0)Festival(true);
    }
    void Festival(bool big){
        festivalAge=0;
        if(!big)return;
        if(giftWaiting)OpenGift();
        PlayerPrefs.SetInt(FirstGift,1);
        PlayerPrefs.SetInt(GiftPending,1);
        PlayerPrefs.Save();
        giftWaiting=true;boxAge=0;openAge=20;
        sound.Unlock();
    }
    void OpenGift(){
        if(!giftWaiting)return;
        giftWaiting=false;openAge=0;
        PlayerPrefs.SetInt(GiftPending,0);
        game.PocketGift();
        PlayerPrefs.Save();
        sound.Unlock();
    }
    bool GiftInput(){
        if(!giftWaiting||boxAge<.45f||owner!=null||holdingPrize!=null||grabbed||locked||
            wallet.gameObject.activeSelf||!parcel.gameObject.activeInHierarchy)return false;
        var ray=parcel.position-head.position;
        bool aim=Vector3.Dot(ray.normalized,gaze)>.987f ||
            Vector3.Dot((catchHint.position-head.position).normalized,gaze)>.986f;
        foreach(var hand in hands){
            if(!hand.edge)continue;
#if !PIG_STEAMVR
            if(hand.padMode)
#endif
            aim=hand.AimsAt(parcel.position,.075f)||hand.AimsAt(catchHint.position,.065f);
            if(!aim&&(hand.tip-parcel.position).sqrMagnitude>.011f)continue;
            OpenGift();locked=true;return true;
        }
        return false;
    }
    static float Arc(float u)=>4*u*(1-u);
    void FestivalFrame(){
        float dt=Mathf.Min(.05f,Time.deltaTime);
        TickToy(dt);
        // Lamp animation is confined to the board. Never change the XR camera or time scale.
        festivalAge+=dt;
        if(festivalAge<.95f)for(int i=0;i<12;i++){
            if(Lit(i))continue;
            float d=Mathf.Abs(Mathf.Abs(i-5.5f)-festivalAge*9);
            lamps[i].color=festivalAge<.85f?Color.Lerp(DarkPocket,Gold,Mathf.Clamp01(1-d*.68f)):DarkPocket;
        }
        if(festivalAge<1.35f)for(int i=0;i<stars.Length;i++){
            var star=stars[i];
            float u=(festivalAge-(i%4)*.055f)/1.05f;
            bool visible=u>0&&u<1&&!menu.Visible;
            star.gameObject.SetActive(visible);
            if(!visible)continue;
            float side=i%2==0?1:-1;
            star.localPosition=new Vector3(side*(.018f+(.15f+.025f*(i%7))*u),
                .89f+(.12f+.038f*(i%6))*Arc(u),.07f+u*.15f);
            star.localRotation=Quaternion.Euler(0,180,side*u*210);
            star.localScale=Vector3.one*(Arc(u)*(.65f+i%3*.32f));
        }
        bool pause=menu.Visible||grabbed;
        if(!pause){boxAge+=dt;openAge+=dt;}
        if(giftWaiting&&boxAge>8)OpenGift();
        bool pig=!pause&&boxAge<2.35f;
        mascot.gameObject.SetActive(pig);
        if(pig){
            float u=Mathf.Clamp01(boxAge/.49f);
            float size=Mathf.SmoothStep(0,1,u)*Mathf.Clamp01((2.35f-boxAge)/.4f);
            mascot.localPosition=new Vector3(-.125f,.885f+.13f*Arc(u)+.021f*Mathf.Sin(boxAge*6),.015f);
            mascot.localRotation=Quaternion.Euler(0,18*Mathf.Sin(boxAge*5),-8*Mathf.Sin(boxAge*7));
            mascot.localScale=Vector3.one*size*1.13f;
        }
        bool box=!pause&&(giftWaiting||openAge<.6f);
        parcel.gameObject.SetActive(box);
        catchHint.gameObject.SetActive(box&&giftWaiting&&boxAge>.46f);
        thanks.gameObject.SetActive(!pause&&openAge<1.24f);
        if(box||openAge<1.24f){
            float t=Mathf.Clamp01((boxAge-.12f)/.68f);
            float b=giftWaiting?0:Mathf.Clamp01(openAge/.6f);
            parcel.localPosition=Vector3.Lerp(new Vector3(-.10f,.995f,.05f),new Vector3(.15f,1.007f,.321f),t)
                +Vector3.up*(.134f*Arc(t)+.009f*Mathf.Sin(boxAge*4));
            parcel.localScale=Vector3.one*Mathf.Clamp01(t*4)*Mathf.Clamp01((1-b)*3);
            parcel.localRotation=Quaternion.Euler(0,360*t+10*Mathf.Sin(boxAge*3),4*Mathf.Sin(boxAge*5));
            lid.localPosition=new Vector3(-.05f*b,.044f+.12f*Arc(b),0);
            lid.localRotation=Quaternion.Euler(0,0,b*98);
            catchHint.localPosition=parcel.localPosition+Vector3.up*.114f;
            thanks.localPosition=parcel.localPosition+Vector3.up*(.055f+.11f*openAge);
            catchHint.rotation=Quaternion.LookRotation(catchHint.position-head.position);
            thanks.rotation=Quaternion.LookRotation(thanks.position-head.position);
        }
    }
}
}
