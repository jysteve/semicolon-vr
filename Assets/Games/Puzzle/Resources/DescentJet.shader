Shader "Puzzle/DescentJet"
{
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent"}
  Pass
  {
   Blend One One
   Cull Back
   ZWrite Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct V {float4 position:SV_POSITION; float3 local:TEXCOORD0; float3 eye:TEXCOORD1;};
   V vert(float3 p:POSITION)
   {
    V o;
    o.local=p;
    o.eye=TransformWorldToObject(_WorldSpaceCameraPos)-p;
    p.xz*=1.15-p.y;
    o.position=TransformObjectToHClip(p);
    return o;
   }
   half4 frag(V i):SV_Target
   {
    float h=saturate(i.local.y+.5);
    float axis=saturate(dot(normalize(i.local),normalize(i.eye)));
    float energy=pow(h,1.7)*axis*(1.75+.21*sin(_Time.y*35+h*27));
    return half4(energy*lerp(float3(.08,.32,1),float3(.88,.95,1),pow(h,4)),1);
   }
   ENDHLSL
  }
 }
}
