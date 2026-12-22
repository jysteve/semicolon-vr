Shader "Puzzle/FlightMetal"
{
 Properties { _Paint ("Finish",Vector)=(1,1,1,0) }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct V {float4 clip:SV_POSITION; float3 pos:TEXCOORD0; float3 normal:TEXCOORD1;};
   float4 _Paint;
   V vert(float3 p:POSITION,float3 n:NORMAL)
   {
    V o;
    o.pos=TransformObjectToWorld(p);
    o.clip=TransformWorldToHClip(o.pos);
    o.normal=TransformObjectToWorldNormal(n);
    return o;
   }
   half4 frag(V i):SV_Target
   {
    float3 v=normalize(_WorldSpaceCameraPos-i.pos);
    float3 n=normalize(i.normal);
    n=dot(v,n)<0?-n:n;
    float3 sun=normalize(float3(-.45,.83,-.48));
    float spec=pow(saturate(dot(n,normalize(sun+v))),36);
    float rim=pow(1-saturate(dot(n,v)),3);
    float3 color=_Paint.rgb*(float3(.16,.21,.33)+saturate(dot(sun,n))*1.14)+.37*spec+rim*float3(.18,.36,.63);
    if(_Paint.w>.5) color=_Paint.rgb*1.35;
    return half4(color,1);
   }
   ENDHLSL
  }
 }
}
