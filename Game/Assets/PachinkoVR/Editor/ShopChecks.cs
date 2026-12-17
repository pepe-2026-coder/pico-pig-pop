#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEngine;
using PachinkoVR.Core;
using UnityEditor;

namespace PachinkoVR.EditorTools {
public static class ShopChecks {
    static void Require(bool result,string message){
        if(!result)throw new System.Exception("Shop: "+message);
    }
    public static void Run(){
        int count=0;
        var session=new PachinkoSession();
        Require(!session.Owned(Good.Noel)&&!session.ToggleSkin(Good.Noel),"free must require action");
        Require(!session.Unlock(Good.Original)&&!session.Unlock((Good)123),"invalid");
        foreach(var tab in PachinkoSession.Shelves)foreach(var id in tab){
            int cost=PachinkoSession.Cost(id);
            var s=new PachinkoSession();
            if(cost>0){
                s.Restore(4,cost-1);
                Require(!s.Unlock(id)&&s.TotalTickets==cost-1&&!s.Owned(id),"insufficient");
            }
            s.Restore(4,cost);
            int changed=0;
            s.Changed+=()=>changed++;
            Require(s.Unlock(id)&&s.Owned(id)&&s.TotalTickets==0&&s.CanRefill,"single debit");
            Require(!s.Unlock(id)&&changed==1&&s.Chips==4,"duplicate");
            bool skin=!PachinkoSession.IsPrize(id);
            Require(s.ToggleSkin(id)==skin&&s.Wearing(id)==skin,"equip");
            var restored=new PachinkoSession();
            restored.RestoreShop(s.OwnedMask,s.BallSkin,s.CabinetSkin);
            Require(restored.Owned(id)&&restored.Wearing(id)==skin,"restore");
            Require(restored.ToggleSkin(id)==skin&&!restored.Wearing(id),"reset");
            count++;
        }
        session.RestoreShop(0,Good.Peppermint,Good.Noel);
        Require(session.BallSkin==Good.Original&&session.CabinetSkin==Good.Original,"unowned restore");
        session.Restore(100,1);
        for(int i=0;i<75;i++)session.FeedChip();
        session.StartRound(new System.Random(7));session.Launch();
        Require(session.ResolveChannel(System.Array.IndexOf(session.LitChannels,true))&&session.PendingTickets==5,"fixture");
        Require(session.Unlock(Good.Noel)&&session.PendingTickets==5&&session.Tickets==1,"free collection");
        Require(session.Unlock(Good.Cocoa)&&session.PendingTickets==5&&session.Tickets==0,"preserve pending");
        Require(session.Unlock(Good.Aurora)&&session.PendingTickets==0&&session.Tickets==2&&!session.CollectTickets(),"collect once");
        Require(session.ToggleSkin(Good.Noel)&&session.ToggleSkin(Good.Aurora)&&session.Wearing(Good.Noel),"independent skins");
        Require(session.RedeemOne()&&session.Chips==35&&session.TotalTickets==1&&session.Phase==RoundPhase.Payout,"wallet coexistence");
        Debug.Log("PIG shop OK "+count+" goods: free opt-in, insufficient, duplicate, equip, restore, pending, wallet");
        ShopPace.Run();
        Require(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("Gift")),"shader");
        if(Application.isBatchMode&&SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)Preview();
    }
    public static void Preview(){
        Directory.CreateDirectory("Build");
        var stage=new GameObject("Shop checks");
        var art=new ShopArt();
        var menu=new ShopMenu(art,stage.transform);
        var rt=RenderTexture.GetTemporary(1280,880,24,RenderTextureFormat.ARGB32);
        var prev=RenderTexture.active;
        try{
            var camera=new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(stage.transform,false);
            camera.targetTexture=rt;camera.enabled=false;camera.nearClipPlane=.015f;camera.farClipPlane=5;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.1f,.065f,.18f);
            camera.cullingMask=1<<29;camera.fieldOfView=41;
            var light=new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(stage.transform,false);light.type=LightType.Directional;
            light.transform.localRotation=Quaternion.Euler(47,12,0);light.intensity=1;light.cullingMask=1<<29;
            menu.panel.gameObject.SetActive(true);
            menu.panel.localPosition=Vector3.forward*.62f;
            stage.transform.position=Vector3.up*20;
            void Save(string id){
                foreach(var tr in stage.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=29;
                camera.Render();RenderTexture.active=rt;
                var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();
                File.WriteAllBytes("Build/"+id+".png",t.EncodeToPNG());
                Object.DestroyImmediate(t);
            }
            var s=new PachinkoSession();s.Restore(30,12);
            menu.Guide=true;menu.Draw(s);Save("Guide");
            Require(menu.Hit(ShopMenu.At(48,354))==ShopMenu.Button.Check,"check");
            menu.Guide=false;
            Require(menu.Hit(ShopMenu.At(151,343))==ShopMenu.Button.Main,"main");
            Require(menu.Hit(ShopMenu.At(561,35))==ShopMenu.Button.Close,"close");
            for(int tab=0;tab<3;tab++){
                menu.Tab=(Shelf)tab;
                menu.Index=0;
                if(menu.Items.Length>3){
                    Require(menu.Hit(ShopMenu.At(536,356))==ShopMenu.Button.Next,"next");
                    menu.ChangePage(-1);
                    Require(menu.Page==(menu.Items.Length-1)/3,"wrap prev");
                    menu.ChangePage(1);
                    Require(menu.Page==0,"wrap next");
                }
                for(int i=0;i<menu.Items.Length;i++){
                    menu.Index=i;menu.ShowModels();menu.Animate(0,1);
                    Require(menu.Hit(ShopMenu.At(410,158+70*(i%3)))==ShopMenu.Button.First+i%3,"hit row");
                    menu.Draw(s);Save("Shop"+menu.Selected);
                    if(menu.Selected!=Good.Comet)continue;
                    s.Unlock(menu.Selected);
                    menu.Revealing=true;menu.Draw(s);menu.Animate(.43f,1);Save("Unlock");
                    Require(menu.Hit(ShopMenu.At(151,343))==ShopMenu.Button.None,"unlock lockout");
                    menu.Revealing=false;
                }
            }
            menu.panel.gameObject.SetActive(false);
            var normal=menu.Sticker("shop",stage.transform);
            var focus=menu.Sticker("shopFocus",stage.transform);
            normal.localPosition=new Vector3(0,.034f,.24f);
            focus.localPosition=new Vector3(0,-.034f,.24f);
            Save("WristFocus");
            normal.gameObject.SetActive(false);
            focus.gameObject.SetActive(false);
            var machine=Object.Instantiate(Resources.Load<GameObject>("Models/PachinkoV2"),stage.transform,false).transform;
            Transform Part(string id)=>machine.GetComponentsInChildren<Transform>(true).First(t=>t.name==id);
            var ball=Part("GameBall");
            var chip=Part("RewardBall").GetComponent<MeshRenderer>();
            var old=chip.sharedMaterial;
            var original=Part("Dashboard").GetComponent<MeshRenderer>().sharedMaterial;
            art.Bind(machine,machine,ball);
            var button=Part("StartButton").localPosition;
            art.Apply(Good.Peppermint,Good.Noel);
            Require(Part("StartButton").localPosition==button && old==chip.sharedMaterial,"controls");
            Part("Glass").GetComponent<Renderer>().sharedMaterial=new Material(Resources.Load<Shader>("Cover"));
            camera.transform.localPosition=new Vector3(.21f,1.64f,-1.99f);
            machine.localRotation=Quaternion.Euler(0,180,0);
            camera.transform.LookAt(stage.transform.position+Vector3.up*.86f);camera.fieldOfView=40;
            Save("Christmas");
            art.Apply(Good.Original,Good.Original);
            Require(Part("Dashboard").GetComponent<MeshRenderer>().sharedMaterial==original,"revert");
            machine.gameObject.SetActive(false);
            camera.transform.localPosition=new Vector3(0,.19f,-.49f);
            camera.transform.LookAt(stage.transform.position+Vector3.up*.08f);
            for(int page=0;page<3;page++){
                var group=new GameObject("Toys");
                group.transform.SetParent(stage.transform,false);
                for(int i=0;i<3;i++){
                    var item=art.Model(PachinkoSession.Shelves[2][page*3+i].ToString(),group.transform);
                    item.localPosition=Vector3.right*(i-1)*.16f;
                    item.localRotation=Quaternion.Euler(0,180,0);
                }
                Save("Prizes"+(page+1));group.SetActive(false);
            }
            camera.targetTexture=null;
            Debug.Log("PIG shop render OK guide, all previews, pagination, reveal, cabinet, prizes");
        }finally{
            RenderTexture.active=prev;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(stage);menu.Dispose();art.Dispose();
        }
    }
}
}
#endif

