Shader "PigPop/SatinMetal" {
 Properties {
  _Color("Anodized tint", Color)=(1,1,1,1)
 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   struct Input {
    float4 vertex:POSITION;
    float3 normal:NORMAL;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct Varyings {
    float4 pos:SV_POSITION;
    float3 n:TEXCOORD0;
    float3 view:TEXCOORD1;
    float3 local:TEXCOORD2;
    UNITY_VERTEX_OUTPUT_STEREO
   };
   half4 _Color;
   Varyings vert(Input v) {
    UNITY_SETUP_INSTANCE_ID(v);
    Varyings o;
    UNITY_INITIALIZE_OUTPUT(Varyings,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.n=UnityObjectToWorldNormal(v.normal);
    o.view=_WorldSpaceCameraPos-mul(unity_ObjectToWorld,v.vertex).xyz;
    o.local=v.vertex.xyz;
    return o;
   }
   half4 frag(Varyings i):SV_Target {
    half3 n=normalize(i.n),v=normalize(i.view);
    half3 r=reflect(-v,n);
    // Broad diffused ceiling and studio strips work even without MR probes.
    half sky=smoothstep(-.46,.58,r.y);
    half strip=1-smoothstep(.03,.47,abs(dot(r,half3(.87,.22,.44))-.19));
    half bounce=1-smoothstep(0,.52,abs(r.y+.64));
    half3 env=lerp(half3(.22,.24,.29),half3(.93,1,1.08),sky)
             +half3(.61,.62,.64)*strip+half3(.34,.31,.27)*bounce;
    // A second broad source crosses the face instead of lighting only the bevels.
    half panel=1-smoothstep(0,.245,abs(r.x+.25*r.y+.18));
    half soft=1-smoothstep(.03,.34,abs(r.x-.22*r.y-.16));
    env=env*.76+half3(.87,.91,.99)*panel+half3(.38,.34,.30)*soft;
    half nv=saturate(dot(n,v));
    half grazing=1-nv;
    half3 tint=_Color.rgb;
    half3 f0=lerp(half3(.04,.04,.04),tint,.83);
    half3 fresnel=lerp(f0,.76,grazing*grazing*grazing);
    half3 diffuse=tint*(.16+.07*n.y);
    // Object-locked grain fades below pixel resolution in both eyes.
    float grainCoord=dot(i.local,float3(5,203,171));
    float fade=1-smoothstep(.14,.52,fwidth(grainCoord));
    half grain=1+.046*fade*sin(grainCoord*6.2831853);
    grain+=.024*fade*sin(grainCoord*2.496);
    half3 c=diffuse+.82*env*fresnel*grain;
    c+=.039*panel*panel+.014*soft;
    return half4(c,1);
   }
   ENDCG
  }
 }
}
