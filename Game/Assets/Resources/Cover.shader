Shader "PigPop/Glass" {
 SubShader{
 Tags {"Queue"="Transparent-30" "RenderType"="Transparent" "DisableBatching"="True"}
 Pass {
 ZWrite Off Cull Back
 Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct V { float4 vertex:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct F { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float2 panel:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
 F vert(V v){
     UNITY_SETUP_INSTANCE_ID(v);
     F o;
     UNITY_INITIALIZE_OUTPUT(F,o);
     UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
     o.pos=UnityObjectToClipPos(v.vertex);
     o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
     o.n=UnityObjectToWorldNormal(v.normal);
     o.panel=v.vertex.xz;
     return o;
 }
 half4 frag(F i):SV_Target {
     UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
     float3 view=normalize(_WorldSpaceCameraPos-i.world);
     float3 n=normalize(i.n);
     float3 r=reflect(-view,n);
     float fresnel=pow(1-saturate(dot(view,n)),4);
     float streak=dot(r,float3(.72,.18,.57));
     float band=(1-smoothstep(.015,.105,abs(streak+.43)))+.46*(1-smoothstep(.002,.023,abs(streak+.58)));
     float edge=1-smoothstep(.978,1.0,max(abs(i.panel.x)/.294,abs(i.panel.y)/.308));
     float opacity=.012+.055*fresnel+.033*band+.11*(1-edge);
     return half4(.88,.91,1,opacity);
 }
 ENDCG
 }
 }
}
