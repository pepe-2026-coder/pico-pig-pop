Shader "PigPop/Collectible" {
 Properties {
  _MainTex("Print", 2D)="white" {}
  _Mode("0 label / 1 vinyl / 2 print / 3-5 or 7-9 ball / 6 paint", Float)=0
  _Color("Paint",Color)=(1,1,1,1)
 }
 SubShader {
  Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
  Pass {
   Cull Off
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
    o.obj=v.normal;
    o.view=_WorldSpaceCameraPos-mul(unity_ObjectToWorld,v.vertex).xyz;
    o.uv=v.uv;o.color=v.color;
    return o;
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
     float3 p=normalize(i.obj);
     float phi=atan2(p.z,p.x);
     float band=abs(p.y);
     if(_Mode<3.5){
      // Red lacquer, green satin and white peppermint twists.
      float twist=frac(phi*(5./6.2831853)+p.y*1.75);
      col=half3(.95,.012,.055);
      if(twist<.45)col=half3(1,.88,.67);
      if(twist>.14 && twist<.31)col=half3(.015,.46,.21);
      if(band>.83)col=half3(1,.52,.035);
     }else if(_Mode<4.5){
      float wave=p.y+.19*sin(phi*3+p.y*4);
      col=lerp(half3(.074,.019,.72),half3(.025,.87,.79),smoothstep(-.55,.4,wave));
      if(abs(wave)<.075 || abs(wave+.33)<.026)col=half3(.72,.99,1);
     }else if(_Mode<5.5){
      float zig=abs(band-.32-.17*cos(5*phi));
      col=lerp(half3(1,.24,.015),half3(1,.83,.09),saturate(.5+p.y));
      if(zig<.08)col=half3(.9,.063,.012);
      if(zig<.027||band>.85)col=half3(1,.98,.65);
     }else if(_Mode<7.5){
      float slice=sin(phi*10+sin(p.y*15)*.33);
      col=lerp(half3(.015,.28,.089),half3(.24,.85,.097),smoothstep(-.38,-.2,slice));
      if(p.y>-.17)col=half3(.89,.99,.54);
      if(p.y>-.07)col=half3(.99,.025,.12);
      float2 seed=float2(frac(1.59*phi+.5*floor(p.y*3))-.5,frac(p.y*3)-.5);
      if(p.y>.05&&p.y<.93&&length(seed*float2(2.1,1))<.19)col=half3(.08,.01,.04);
     }else if(_Mode<8.5){
      col=lerp(half3(.065,.018,.028),half3(1,.54,.018),smoothstep(-.05,.05,cos(p.y*10)));
      if(band>.81)col=half3(1,.86,.28);
     }else{
      float arc=p.y+.28*sin(phi*2);
      col=lerp(half3(.018,.015,.21),half3(.63,.07,.87),exp(-abs(arc)*3));
      if(abs(arc)<.052)col=half3(.3,.79,1);
      float2 uv=frac(float2(phi*1.91,p.y*4.5))-.5;
      if(abs(uv.x*uv.y)<.012&&length(uv)<.27)col=half3(1,.82,.46);
     }
     gloss=.84;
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
