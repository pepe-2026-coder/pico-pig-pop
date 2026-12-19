Shader "PigPop/Collectible" {
 Properties {
  [Toggle] _WriteDepth("Write depth", Float)=1
  _MainTex("Print", 2D)="white" {}
  _Mode("0 label / 1 vinyl / 2 print / 3-5 or 7-11 ball / 6 paint / 12-13 hands", Float)=0
  _Color("Paint",Color)=(1,1,1,1)
 }
 SubShader {
  Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
  Pass {
   Cull Off
   ZWrite [_WriteDepth]
   Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   half _Mode;
   half4 _Color;
   struct Input {float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Out {
    float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 n:TEXCOORD1;
    float3 obj:TEXCOORD2; float3 view:TEXCOORD3; half4 color:COLOR;
    UNITY_VERTEX_OUTPUT_STEREO
   };
   Out vert(Input v){
    UNITY_SETUP_INSTANCE_ID(v);
    Out o;
    UNITY_INITIALIZE_OUTPUT(Out,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.n=UnityObjectToWorldNormal(v.normal);
    o.obj=_Mode>9.5?v.vertex.xyz*90.9091:v.normal;
    o.view=_WorldSpaceCameraPos-mul(unity_ObjectToWorld,v.vertex).xyz;
    o.uv=v.uv;o.color=v.color;
    return o;
   }
   float hash21(float2 p){
    float3 h=frac(float3(p.xyx)*float3(.1031,.1030,.0973));
    h+=dot(h,h.yzx+33.33);
    return frac((h.x+h.y)*h.z);
   }
   half stars(float2 p,float time){
    float2 cell=floor(p);
    float key=hash21(cell);
    float2 d=abs(frac(p)-.16-.68*float2(key,hash21(cell+17)));
    float r=length(d);
    return (.55+.45*sin(key*134.+time*2.2))*step(.62,key)*
        (1-smoothstep(.015,.075,r)+step(.89,key)*saturate(1-min(d.x,d.y)*35-r*3.5));
   }
   half3 northernLights(float3 p,float t){
    float2 q=p.xy;
    float horizon=q.y+.18;
    float water=step(horizon,0);
    float wave=sin(q.y*109+t*2+q.x*6)*.045+sin(64*q.y-t)*.04;
    float x=q.x+water*wave;
    float y=abs(horizon)-.18;
    half3 night=lerp(half3(.012,.019,.107),half3(.053,.19,.43),saturate(.85-y));
    night+=stars(float2(x,y)*13,t)*half3(.65,.91,1);
    // Two pleated curtains and their broken reflection in the water.
    float u=x*4.9+.56*sin(t*.69+x*3)+y*1.7;
    float edge=.23+.13*sin(u)+.07*sin(2.2*u+t*.82);
    float beam=y-edge;
    float fold=.72+.16*cos(9*u+t)+.1*cos(24*u+.4*t);
    float curtain=smoothstep(-.07,.02,beam)*exp(-max(0,beam)*4);
    night+=lerp(half3(.05,1,.52),half3(.48,.1,1),smoothstep(.0,.37,beam))*curtain*fold;
    night+=half3(.05,.72,.94)*exp(-abs(beam+.08+.09*sin(u*2-t))*19);
    float2 moon=float2(x-.4,y-.47);
    night+=.24*half3(.4,.69,1)*exp(-length(moon)*9);
    float crescent=(1-smoothstep(.135,.15,length(moon)))*smoothstep(.125,.14,length(moon-float2(.056,.049)));
    night=lerp(night,half3(1,.94,.65),crescent);
    float hill=.115*abs(sin(6*x+.7))+.045*sin(x*18)+.036*cos(x*26)+.016*sin(x*61)-.105;
    if(y<hill)night=lerp(half3(.007,.014,.10),half3(.22,.65,.84),smoothstep(hill-.065,hill,y));
    if(water>.5)night=night*(.72+wave*2)+half3(.025,.15,.26)+.22*step(.058,wave);
    return night+half3(.08,.43,.6)*exp(-abs(horizon)*54);
   }
   half3 cosmos(float3 p,float t){
    float2 q=float2(.96*p.x+.28*p.y,.96*p.y-.28*p.x);
    float r=max(.001,length(q));
    float a=atan2(q.y,q.x);
    float spiral=sin(2*a+r*10-t*.64+.22*sin(6*a+t));
    half3 gas=lerp(half3(.078,.012,.32),half3(.016,.23,.65),.5+.5*sin(3*a+t*.3));
    half3 c=half3(.018,.008,.09)+gas*pow(.5+.5*spiral,2);
    c+=half3(.95,.73,1)*stars((q+.04*q.yx/r)*14,t);
    c+=half3(.28,.12,.61)*stars(q*24+1,t*.73);
    // Lensed light behind the core and hot filaments sweeping across its front.
    float bend=.17*exp(-q.x*q.x*10);
    float plane=q.y+.075-bend*(q.y>0?1.5:-.19);
    float d=abs(plane);
    float bands=.87+.13*sin(d*143+q.x*11-t*4);
    half3 plasma=lerp(half3(.21,.03,1),half3(1,.18,.31),.5+.5*cos(a*2+t*.41));
    c+=plasma*exp(-abs(r-.32)*8)*.75;
    c=lerp(half3(.004,.001,.024),c,smoothstep(.22,.31,r));
    c+=half3(1,.27,.49)*exp(-abs(r-.30)*46);
    c+=half3(.78,.85,1)*exp(-abs(r-.29)*125);
    c+=bands*(plasma*exp(-d*11)+half3(1,.58,.26)*exp(-d*46))*(1-smoothstep(.68,.99,r));
    return c;
   }
   half4 frag(Out i):SV_Target {
    if(_Mode<.5 || (_Mode>1.5 && _Mode<2.5)){
     half4 art=tex2D(_MainTex,i.uv);
     clip(art.a-.04);
     return art*_Color;
    }
    float3 n=normalize(i.n),eye=normalize(i.view);
    half3 col=_Mode>5.5?_Color.rgb:i.color.rgb;
    half gloss=.16;
    if((_Mode>2.5 && _Mode<5.5)||_Mode>6.5){
     float nv=saturate(dot(n,eye));
     float3 key=normalize(float3(-.48,.82,.24)+eye*.62);
     float lit=saturate(dot(n,key));
     float3 halfDir=normalize(key+eye);
     float highlight=saturate(dot(n,halfDir));
     float edge=pow(1-nv,2.5);
     if(_Mode>10.5){
      half3 pigment=i.color.rgb;
      if(abs(_Mode-12)<.25){
       // Soft diffuse velvet with grazing light on the white fleece.
       half fuzz=pow(1-nv,2);
       half3 scatter=lerp(half3(1,.34,.28),half3(1,.96,.9),saturate(pigment.g*3));
       return half4(pigment*(.45+.72*lit+.06*n.y)+scatter*(.24*fuzz+.045*pow(highlight,9)),1);
      }
      // Keep the eyes and the turquoise inlays bright even on the unlit side.
      half glow=saturate((pigment.g-pigment.r)*2)*saturate(pigment.b*3);
      half3 surface=pigment*(.45+.71*lit+.07*n.y);
      surface+=edge*half3(.12,.21,.27)+pow(highlight,65)*(_Mode>12.5?.16:.30);
      surface+=glow*half3(.09,.68,.54);
      return half4(surface,1);
     }
     if(_Mode>9.5){
      // Diffuse light through compacted snow. Fine crystals fade at gameplay distance.
      float3 p=i.obj;
      float grain=sin(137*p.x+76*p.z)*cos(105*p.y-54*p.x)*sin(138*p.z-71*p.y);
      float detail=saturate(1-34*length(fwidth(p)));
      half3 icy=i.color.rgb*lerp(half3(.37,.61,.85),half3(1.09,1.075,1.04),.12+.88*lit);
      return half4(icy+detail*(.087*grain+.13*step(.72,grain))+edge*half3(.19,.22,.24),1);
     }
     if(abs(_Mode-4)<.25||abs(_Mode-9)<.25){
      float3 p=normalize(i.obj);
      float t=_Time.y;
      half3 sky=_Mode<5?northernLights(p,t):cosmos(p,t);
      half3 glass=_Mode<5?half3(.23,.93,1):half3(.56,.4,1);
      sky+=glass*(edge*.93+.23*exp(-abs(nv-.3)*35));
      sky+=pow(highlight,112)*.98+pow(highlight,16)*.14;
      sky+=.62*pow(saturate(dot(n,normalize(eye+float3(.48,-.42,0)))),180);
      return half4(sky,1);
     }
     bool brass=abs(_Mode-5)<.25;
     half3 enamel=i.color.rgb;
     half3 tint=brass?half3(1,.62,.18):half3(.72,.87,1);
     half3 surface=enamel*(.45+lit*.73+.09*n.y);
     if(brass){
      float stripe=sin(15*reflect(-eye,n).y+_Time.y*1.5);
      surface*=.84+.32*stripe;
      surface+=enamel*.64*pow(saturate(stripe),6);
     }
     surface+=tint*edge*.37+pow(highlight,89)*.71+pow(highlight,24)*.12;
     return half4(surface,1);
    }
    float3 l=normalize(float3(-.48,.82,.24)+eye*.68);
    float nl=saturate(dot(n,l));
    float rim=pow(1-saturate(dot(eye,n)),3);
    float spec=pow(saturate(dot(n,normalize(l+eye))),52);
    half3 rgb=col*(.46+.6*nl+.12*n.y)+gloss*spec+rim*half3(.23,.16,.26);
    return half4(rgb,1);
   }
   ENDCG
  }
 }
}
