Shader "Tidal/Polished" {
 Properties { _Color("Tint", Color)=(1,1,1,1) _Steel("Steel",Float)=0 }
 SubShader {
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct Input { float4 pos:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct Out { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 world:TEXCOORD1; float3 localN:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
 float4 _Color;
 float _Steel;
 Out vert(Input v){
 UNITY_SETUP_INSTANCE_ID(v);
 Out o;
 UNITY_INITIALIZE_OUTPUT(Out,o);
 UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.pos=UnityObjectToClipPos(v.pos);
 o.n=UnityObjectToWorldNormal(v.normal);
 o.localN=v.normal;
 o.world=mul(unity_ObjectToWorld,v.pos).xyz;
 return o;
 }
 half4 frag(Out i):SV_Target{
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 if(_Steel<0.5)return _Color;
 float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.world),r=reflect(-v,n);
 float3 metal=lerp(float3(.035,.065,.1),float3(.68,.82,.92),smoothstep(-.07,.38,r.y));
 metal+=float3(.34,.4,.46)*smoothstep(.28,.9,-r.y);
 metal+=pow(saturate(1-abs(r.y-.65)),18)+pow(saturate(1-abs(r.x+.52)),30)*.75;
 metal+=pow(1-saturate(dot(n,v)),3)*.56;
 if(_Steel>1.5){
    // A faint machined band rotates with the ball; reflections remain in world space.
    float groove=abs(abs(normalize(i.localN).y)-.39);
    metal*=.72+.28*smoothstep(.01,.065,groove);
 }
 return half4(metal,1);
 }
 ENDCG
 }
 }
}
