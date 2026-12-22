Shader "Puzzle/InstrumentText"
{
 Properties { _MainTex ("Font", 2D) = "white" {} }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
  Pass
  {
   ZWrite Off ZTest LEqual Cull Off
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex);
   SAMPLER(sampler_MainTex);
   struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
   V vert(float3 p:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR)
   {
    V o;
    o.pos=TransformObjectToHClip(p);
    o.uv=uv;
    o.color=color;
    return o;
   }
   half4 frag(V i):SV_Target
   {
    half opacity=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a;
    return half4(i.color.rgb,i.color.a*opacity);
   }
   ENDHLSL
  }
 }
}
