Shader "PigPop/Focus" {
 Properties { _Opacity("Opacity",Range(0,1))=0 }
 SubShader {
 Tags { "Queue"="Transparent+20" "RenderType"="Transparent" }
 Pass {
 ZWrite Off
 ZTest LEqual
 Offset -1, -1
 Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct V { float4 vertex:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct F { float4 pos:SV_POSITION; half rim:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
 half _Opacity;
 F vert(V v){
    UNITY_SETUP_INSTANCE_ID(v);
    F o;
    UNITY_INITIALIZE_OUTPUT(F,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    float3 n=UnityObjectToWorldNormal(v.normal);
    float3 view=normalize(WorldSpaceViewDir(v.vertex));
    o.rim=1-saturate(dot(n,view));
    return o;
 }
 half4 frag(F i):SV_Target{
    return half4(1,1,1,_Opacity*(.085+.085*i.rim*i.rim));
 }
 ENDCG
 }
 }
}
