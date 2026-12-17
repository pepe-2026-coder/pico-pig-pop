Shader "PigPop/BallShadow" {
 SubShader{
 Tags { "Queue"="Transparent-5" "RenderType"="Transparent" }
 Pass{
 ZWrite Off Cull Off
 Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct V { float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct F { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO };
 F vert(V v){
    UNITY_SETUP_INSTANCE_ID(v);
    F o;
    UNITY_INITIALIZE_OUTPUT(F,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv*2-1;return o;
 }
 half4 frag(F i):SV_Target{
    return half4(.008,.002,.017,.58*(1-smoothstep(.1,1,dot(i.uv,i.uv))));
 }
 ENDCG
 }
 }
}
