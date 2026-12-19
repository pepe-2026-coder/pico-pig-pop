Shader "PigPop/CabinetSpace" {
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry+50" }
  Pass {
   // The dome, sails, ribbons and snow are seen from both sides.
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   struct Input {
    float4 vertex:POSITION;
    half4 color:COLOR;
    float2 uv:TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct Output {
    float4 pos:SV_POSITION;
    half3 color:COLOR;
    UNITY_VERTEX_OUTPUT_STEREO
   };
   Output vert(Input v){
    UNITY_SETUP_INSTANCE_ID(v);
    Output o;
    UNITY_INITIALIZE_OUTPUT(Output,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 p=v.vertex.xyz;
    half light=1;
    // UV.x selects the ambient motion baked by spaces.mjs. Work in local space
    // so the two eyes always see the same lights, flakes and water reflections.
    if(v.uv.x>3.5){
     // Mesh-local head-to-tail coordinate. The snout barely moves.
     float u=saturate(v.uv.x-4);
     float wave=_Time.y*8.7-5*u+unity_ObjectToWorld._m03*3;
     p.z+=sin(wave)*(.20+3.8*u*u);
     p.y+=sin(.5*wave)*.32*u;
    }else if(v.uv.x>2.5){
     float wave=_Time.y*.64+p.z*.85;
     p.x+=.10*sin(wave);
     light=.75+.25*sin(wave*1.7);
    }else if(v.uv.x>1.5){
     // Every corner of a flake wraps at the same instant.
     float t=_Time.y*.058;
     float y=7*frac(2*(v.uv.x-2)-t);
     p.y=p.y*smoothstep(0,.55,y)*(1-smoothstep(6,7,y))+y;
     p.x+=.14*sin(5*t+p.z*.7);
    }else if(v.uv.x>.5){
     light=.9+.1*sin(_Time.y*1.42+p.x*1.6+p.z);
    }
    o.pos=UnityObjectToClipPos(float4(p,1));
    o.color=v.color.rgb*light;
    return o;
   }
   fixed4 frag(Output i):SV_Target {return fixed4(i.color,1);}
   ENDCG
  }
 }
}
