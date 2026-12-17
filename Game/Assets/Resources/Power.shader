Shader "PigPop/Power" {
 Properties { _Power("Pull",Range(0,1))=0 }
 SubShader {
 Tags { "Queue"="Transparent+30" "RenderType"="Transparent" "DisableBatching"="True" }
 Pass {
 ZWrite Off Cull Off
 Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct V { float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct F { float4 pos:SV_POSITION; float2 xy:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
 float _Power;
 F vert(V v){
    UNITY_SETUP_INSTANCE_ID(v);
    F o;
    UNITY_INITIALIZE_OUTPUT(F,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.xy=v.vertex.xy*float2(64,178);
    return o;
 }
 float aa(float d){return 1-smoothstep(-.62,.62,d);}
 half4 frag(F i):SV_Target{
    float2 p=i.xy;
    float h=saturate((p.y+54)/108);
    float x=p.x-4*sin(h*3.14159);
    float d=length(float2(x,max(0,abs(p.y)-54)))-(6+3*h);
    float3 plum=float3(.044,.009,.074);
    float3 honey=float3(.98,.56,.055);
    float3 ivory=float3(1,.88,.62);
    float3 color=lerp(plum,honey,aa(abs(d-3.7)-.72));
    color=lerp(color,float3(.13,.038,.15),aa(d));
    float3 tint=lerp(float3(.46,.8,.13),honey,smoothstep(.02,.53,h));
    tint=lerp(tint,float3(1,.057,.11),smoothstep(.49,.97,h));
    float level=108*_Power-54;
    float filled=aa(d)*aa(p.y-level);
    color=lerp(color,tint,filled);
    color=lerp(color,ivory,.32*filled*aa(abs(x+3.5)-.78));
    float alpha=aa(d-5.5)*.96;
    float yStep=clamp(floor((p.y+54)/13.5+.5),0,8);
    float major=step(.5,cos(yStep*1.570796));
    float tick=aa(max(abs(p.y+54-yStep*13.5)-.95,abs(x+16+major*1.7)-(1.7+major*1.7)));
    color=lerp(color,ivory,tick);alpha=max(alpha,tick);
    // Pig-snout slider travels along the continuous column.
    float2 s=p-float2(4*sin(_Power*3.14159),level);
    float edge=length(float2(max(abs(s.x)-4,0),s.y));
    color=lerp(color,plum,aa(edge-8.8));
    color=lerp(color,float3(1,.31,.39),aa(edge-7));
    color=lerp(color,plum,aa(length(float2(abs(s.x)-3.6,s.y*.73))-1.7));
    alpha=max(alpha,aa(edge-8.8));
    return half4(color,alpha);
 }
 ENDCG
 }
 }
}
