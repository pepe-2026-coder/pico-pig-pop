Shader "PigPop/TicketPrint" {
 Properties {
  _MainTex("Print sheet",2D)="white"{}
  _Rect("Atlas UV",Vector)=(0,0,1,1)
  _Foil("Foil",Float)=0
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _Rect;
   half _Foil;
   struct Input {float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Out {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 view:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO};
   Out vert(Input v){
    UNITY_SETUP_INSTANCE_ID(v);
    Out o;
    UNITY_INITIALIZE_OUTPUT(Out,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.uv;
    o.view=ObjSpaceViewDir(v.vertex);
    return o;
   }
   half4 frag(Out i):SV_Target{
    float2 p=i.uv;
    half3 ink=tex2D(_MainTex,_Rect.xy+p*_Rect.zw).rgb;
    if(_Foil>0.5){
     float angle=dot(normalize(i.view),float3(.54,.26,0));
     float phaseUV=p.x+.35*p.y+angle;
     half sheen=saturate(1-abs(phaseUV+1.1-3.6*frac(_Time.y*.29)) * 7);
     half3 tint=half3(1,.72,.21);
     if(_Foil>1.5){
      tint=.56+.44*cos(6.283*(phaseUV*1.6+_Time.y*.13+float3(0,.33,.67)));
      ink*=.84+.28*tint;
     }
     ink+=sheen*sheen*tint*(.12+.45*ink);
    }
    return half4(ink,1);
   }
   ENDCG
  }
 }
}