Shader "PigPop/SoftFocus" {
 Properties { _Amount("Amount",Float)=0 _Ball("World center",Vector)=(0,0,0,1) }
 SubShader {
 Tags { "Queue"="Overlay+90" "RenderType"="Transparent" "DisableBatching"="True" }
 Pass {
 ZWrite Off ZTest Always Cull Off
 // Also dim passthrough where the compositor reads the projection layer alpha.
 Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct V { float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct F { float4 pos:SV_POSITION; float2 delta:TEXCOORD0; half strength:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
 float4 _Ball;
 float _Amount;
 F vert(V v){
    UNITY_SETUP_INSTANCE_ID(v);
    F o;
    UNITY_INITIALIZE_OUTPUT(F,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=float4(v.vertex.xy*2,0.5,1);
    float4 center=mul(UNITY_MATRIX_VP,float4(_Ball.xyz,1));
    // Subtract in per-eye clip coordinates. No shared centre between eyes.
    float2 scale=abs(float2(UNITY_MATRIX_P._m00,UNITY_MATRIX_P._m11));
    o.delta=(o.pos.xy*center.w-center.xy)/max(scale,.001);
    float2 ndc=abs(center.xy/max(.001,center.w));
    o.strength=_Amount*smoothstep(.10,.24,center.w)*(1-smoothstep(.76,1.01,max(ndc.x,ndc.y)));
    return o;
 }
 half4 frag(F i):SV_Target{
    float radius=length(i.delta);
    return half4(.004,.002,.009,.37*i.strength*smoothstep(.095,.365,radius));
 }
 ENDCG
 }
 }
}
