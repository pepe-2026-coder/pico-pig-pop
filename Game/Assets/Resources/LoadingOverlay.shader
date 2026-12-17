Shader "PigPop/LoadingOverlay" {
 Properties {
  _MainTex("Splash", 2D)="black" {}
  _Fade("Reveal scene",Range(0,1))=0
 }
 SubShader {
  Tags { "Queue"="Overlay+100" "RenderType"="Transparent" "DisableBatching"="True" }
  Pass {
   ZTest Always ZWrite Off Cull Off
   // Preserve the scene's passthrough alpha as the opaque splash fades away.
   Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   half _Fade;
   struct Input {float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Output {
    float4 pos:SV_POSITION;
    float2 uv:TEXCOORD0;
    float3 lift:TEXCOORD1;
    half2 visibility:TEXCOORD2;
    UNITY_VERTEX_OUTPUT_STEREO
   };
   Output vert(Input v){
    UNITY_SETUP_INSTANCE_ID(v);
    Output o;
    UNITY_INITIALIZE_OUTPUT(Output,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=.5+v.vertex.xy*4;
    // Three short, staggered parabolic hops. The logo stays stationary.
    float3 t=frac(_Time.y*.95-float3(0,.12,.24))*5-1;
    o.lift=saturate(1-t*t)*(17.0/1024);
    // Dim the title first to avoid superimposing it on the tutorial text.
    o.visibility=1-smoothstep(half2(0,.28),half2(.64,1),_Fade);
    return o;
   }
   half4 frag(Output i):SV_Target {
    float2 uv=i.uv;
    float2 p=(uv-.5)*1024;
    if(abs(p.x)<72 && abs(p.y+338)<32)
     uv.y-=p.x < -24 ? i.lift.x : (p.x < 24 ? i.lift.y : i.lift.z);
    half3 art=tex2D(_MainTex,saturate(uv)).rgb;
    return half4(lerp(half3(.003,.002,.008),art,i.visibility.x),i.visibility.y);
   }
   ENDCG
  }
 }
}
