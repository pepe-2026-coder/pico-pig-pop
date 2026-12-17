#if UNITY_EDITOR
using UnityEngine;
using System.IO;
using System.Linq;

namespace PachinkoVR.EditorTools {
// Isolated example layout for checking scale, card placement and shader readability.
public static class PigPreview {
    public static void RenderCurrent(){ Render(Resources.Load<GameObject>("Models/PachinkoV2")); }
    public static void RenderFeed(){ Render(Resources.Load<GameObject>("Models/PachinkoV2"),true); }
    public static void Render(GameObject prefab,bool motion=false){
        if(!Application.isBatchMode||SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
        GameObject stage=new GameObject("Preview");
        var rt=RenderTexture.GetTemporary(motion?720:1080,motion?540:1180,24,RenderTextureFormat.ARGB32);
        var old=RenderTexture.active;
        try{
            var model=Object.Instantiate(prefab,stage.transform).transform;
            Transform Node(string id)=>model.GetComponentsInChildren<Transform>(true).First(t=>t.name==id);
            foreach(var id in new[]{"Wallet","Refill","RewardBall","Exchange","CollectExchange","LowBalance","WalletHint"})Node(id).gameObject.SetActive(false);
            var cam=new GameObject("Preview camera").AddComponent<Camera>();
            cam.transform.SetParent(stage.transform,false);cam.enabled=false;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.13f,.075f,.19f);
            cam.nearClipPlane=.02f;cam.farClipPlane=12;cam.targetTexture=rt;cam.cullingMask=1<<29;
            cam.transform.localPosition=new Vector3(-.17f,1.69f,1.62f);
            cam.transform.LookAt(new Vector3(0,.834f,0));cam.fieldOfView=42;
            var light=new GameObject("Key").AddComponent<Light>();
            light.transform.SetParent(stage.transform,false);
            light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(51,147,0);
            light.intensity=1.05f;light.cullingMask=1<<29;
            var fixture=Node("Ticket");
            for(int i=0;i<2;i++){
                var t=i==0?fixture:Object.Instantiate(fixture,model);
                t.localPosition=TicketPhysics.Origin+TicketPhysics.Slope*new Vector3(.063f+i*.053f,.0425f+i*.003f,.028f+i*.028f);
                t.localRotation=TicketPhysics.Slope*Quaternion.Euler(0,18-i*31,0);
            }
            Node("Glass").GetComponent<Renderer>().sharedMaterial=new Material(Resources.Load<Shader>("Cover"));
            for(int i=1;i<=12;i++){
                var lamp=Node("Light_"+i).GetComponent<Renderer>();
                lamp.sharedMaterial=new Material(Resources.Load<Shader>("Polished")){color=i==3||i==7||i==11?Color.red:new Color(.04f,.07f,.09f)};
            }
            void Label(Vector3 position,float size,string value){
                var t=new GameObject("Value").AddComponent<TextMesh>();
                t.transform.SetParent(model,false);t.transform.localPosition=position;
                t.transform.localRotation=Quaternion.Euler(0,180,0);
                t.anchor=TextAnchor.MiddleCenter;t.characterSize=size/8;t.fontSize=80;
                t.color=new Color(1,.87f,.49f);t.text=value;
            }
            string[] values={"15","60","2","10","60","2","235","60","4"};
            for(int i=0;i<9;i++)Label(new Vector3((1-i%3)*.182f-(i>=6?.032f:0),i<3?1.199f:i<6?1.088f:1.029f,-.345f),i>=6?.022f:.043f,values[i]);
            Label(new Vector3(-.198f,1.297f,-.345f),.03f,"x4");
            var gauge=GameObject.CreatePrimitive(PrimitiveType.Quad);
            gauge.transform.SetParent(model,false);
            gauge.transform.localPosition=new Vector3(-.18f,.799f,.535f);
            gauge.transform.localScale=new Vector3(.064f,.178f,1);
            gauge.transform.rotation=Quaternion.LookRotation(gauge.transform.position-cam.transform.position);
            var material=new Material(Resources.Load<Shader>("Power"));
            material.SetFloat("_Power",.76f);gauge.GetComponent<Renderer>().sharedMaterial=material;
            Label(gauge.transform.position-gauge.transform.up*.078f,.017f,"76%");
            Node("Plunger").localPosition+=Vector3.forward*.042f;
            foreach(var t in stage.GetComponentsInChildren<Transform>(true))t.gameObject.layer=29;
            stage.transform.position=Vector3.up*20;
            void Save(string name){
            cam.Render();RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
            File.WriteAllBytes("Build/"+name+".png",tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            }
            if(!motion)Save("PigPreview");
            cam.transform.localPosition=new Vector3(-.119f,1.176f,.977f);
            cam.transform.LookAt(stage.transform.position+new Vector3(-.173f,.799f,.535f));
            cam.fieldOfView=30;
            gauge.transform.rotation=Quaternion.LookRotation(gauge.transform.position-cam.transform.position);
            if(!motion)Save("PigGauge");
            // Compare both limits on a shared floor without changing the scale of the playfield.
            gauge.SetActive(false);
            foreach(var label in model.GetComponentsInChildren<TextMesh>())if(label.text=="76%")label.gameObject.SetActive(false);
            Node("Plunger").localPosition-=Vector3.forward*.042f;
            cam.transform.localPosition=new Vector3(-.053f,1.075f,.49f);
            cam.transform.LookAt(stage.transform.position+new Vector3(-.068f,.838f,.336f));
            cam.fieldOfView=52;
            var ramp=new FeedRamp();
            var rng=new System.Random(170);
            float Next()=>(float)rng.NextDouble();
            if(motion){
                Directory.CreateDirectory("Build/Inlet");
                cam.transform.localPosition=new Vector3(-.034f,1.108f,.551f);
                cam.transform.LookAt(stage.transform.position+new Vector3(-.067f,.837f,.332f));
                cam.fieldOfView=38;
            }
            var steel=new Material(Resources.Load<Shader>("Polished"));
            steel.SetFloat("_Steel",2);
            var shade=new Material(Resources.Load<Shader>("BallShadow"));
            var group=new GameObject("Inlet preview");
            group.transform.SetParent(model,false);
            var beads=new Transform[FeedRamp.Capacity];
            var shadows=new Transform[FeedRamp.Capacity];
            int steps=motion?2600:390;
            for(int step=0;step<steps;step++){
                if(step%85==0&&step<1190)ramp.Drop(FeedRamp.Spawn(null,Next(),Next(),Next()));
                ramp.Step();
                if(motion?(step+1)%20!=0:step+1!=steps)continue;
                for(int j=0;j<beads.Length;j++){
                    var b=ramp.balls[j];
                    if(!b.active){
                        if(beads[j]){
                            beads[j].gameObject.SetActive(false);
                            shadows[j].gameObject.SetActive(false);
                        }
                        continue;
                    }
                    if(!beads[j]){
                        beads[j]=Object.Instantiate(Node("RewardBall"),group.transform);
                        beads[j].GetComponent<Renderer>().sharedMaterial=steel;
                        var shadow=GameObject.CreatePrimitive(PrimitiveType.Quad);
                        shadow.layer=29;shadow.transform.SetParent(group.transform,false);
                        shadow.GetComponent<Renderer>().sharedMaterial=shade;
                        shadows[j]=shadow.transform;
                    }
                    beads[j].localPosition=b.pos;beads[j].localRotation=b.orientation;
                    beads[j].gameObject.SetActive(true);
                    PachinkoPrototype.PlaceShadow(shadows[j],b.pos);
                }
                Save(motion?"Inlet/frame"+(step/20).ToString("D3"):"PigInlet");
                if(motion&&step>=1190&&ramp.Active==0){
                    Debug.Log("PIG motion frames="+((step+1)/20));
                    break;
                }
            }
            Object.DestroyImmediate(group);
            Object.DestroyImmediate(steel);Object.DestroyImmediate(shade);
            if(motion){cam.targetTexture=null;return;}
            var raised=Object.Instantiate(model,stage.transform);
            void Place(Transform upper,float x,float height){
                var foot=upper.GetComponentsInChildren<Transform>().First(t=>t.name=="Plinth");
                var column=upper.GetComponentsInChildren<Transform>().First(t=>t.name=="LiftColumn");
                var anchor=new GameObject("Footprint").transform;anchor.SetParent(stage.transform,false);
                anchor.localPosition=new Vector3(x,0,0);anchor.localRotation=Quaternion.Euler(0,-21,0);
                upper.SetParent(anchor,false);foot.SetParent(anchor,false);column.SetParent(anchor,false);
                upper.localPosition=Vector3.up*height;
                column.localScale=new Vector3(1,1+height/.105f,1);
                var footprint=foot.GetComponentsInChildren<Renderer>().Min(r=>r.bounds.min.y);
                if(Mathf.Abs(footprint-stage.transform.position.y)>.0001f)throw new System.Exception("Base not on floor");
            }
            Place(model,.546f,-.06f);Place(raised,-.546f,.42f);
            cam.transform.localPosition=new Vector3(0,1.66f,3.7f);
            cam.transform.LookAt(stage.transform.position+new Vector3(0,.93f,0));
            cam.fieldOfView=39;
            var fill=new GameObject("Lift fill").AddComponent<Light>();
            fill.transform.SetParent(stage.transform,false);
            fill.type=LightType.Directional;fill.cullingMask=1<<29;
            fill.transform.rotation=Quaternion.Euler(27,-90,0);fill.intensity=.51f;
            Save("PigLift");
            cam.targetTexture=null;
        } finally {
            RenderTexture.active=old;
            Object.DestroyImmediate(stage);
            RenderTexture.ReleaseTemporary(rt);
        }
    }
}
}
#endif
