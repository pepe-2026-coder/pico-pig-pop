Shader "PigPop/Powder" {
 Properties { _Ribbon("Ribbon",Float)=0
  _Color("Head",Color)=(1,1,1,1)
  _Tail("Tail",Color)=(1,1,1,1) }
 SubShader {
  Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
  Pass {
   ZWrite Off Cull Off
   Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   half _Ribbon;
   half4 _Color,_Tail;
   struct V {float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct F {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 tint:COLOR; UNITY_VERTEX_OUTPUT_STEREO};
   F vert(V v){
    UNITY_SETUP_INSTANCE_ID(v);
    F o;
    UNITY_INITIALIZE_OUTPUT(F,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.tint=v.color;return o;
   }
   half4 frag(F i):SV_Target {
    if(_Ribbon>.5){
     half d=abs(i.uv.y*2-1);
     half3 color=lerp(_Color.rgb,_Tail.rgb,saturate(d+i.uv.x*.6));
     return half4(color+.34*exp(-d*6),(.88-.58*i.uv.x)*(1-smoothstep(.42,1,d)));
    }
    float2 q=i.uv*2-1;
    float2 k=frac(floor(q*12)*float2(.243,.169));
    float grain=frac((k.x+k.y)*(k.x+5.7)*(k.y+7.1));
    float r=dot(q,q);
    float core=1-smoothstep(.02,.35,r+grain*.12);
    float flakes=step(.81,grain)*(1-smoothstep(.27,.91,r));
    return half4(lerp(half3(.55,.82,1),half3(1,1,1),grain),i.tint.a*max(core,flakes));
   }
   ENDCG
  }
 }
}
