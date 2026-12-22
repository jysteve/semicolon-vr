Shader "Puzzle/Glass"
{
 Properties { _BaseColor("Tint",Color)=(.043,.071,.125,.8) _Edge("Edge",Color)=(.3,.89,.88,.8) }
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct A {float3 pos:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V {float4 pos:SV_POSITION; float3 local:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
   half4 _BaseColor, _Edge;
   V vert(A a)
   {
    V o;
    UNITY_SETUP_INSTANCE_ID(a);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=TransformObjectToHClip(a.pos);
    o.local=a.pos;
    return o;
   }
   half4 frag(V i):SV_Target
   {
    clip(-i.local.z-.499);
    float2 q=.5-abs(i.local.xy);
    float d=min(min(q.x,q.y),q.x+q.y-.035);
    clip(d);
    return lerp(_BaseColor,_Edge,saturate(1-d*340)+.12*exp(-90*d));
   }
   ENDHLSL
  }
 }
}
