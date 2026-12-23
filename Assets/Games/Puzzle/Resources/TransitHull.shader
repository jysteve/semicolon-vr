Shader "Puzzle/TransitHull"
{
 Properties { _Power ("Bus",Float)=1
 _GearTint ("Equipment tint", Vector) = (0,0,0,0) }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float _Power;
   float4 _Leak;
   float _Travel;
   float4 _GearTint;
   struct A { float3 pos:POSITION; float3 normal:NORMAL; float4 paint:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 paint : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
   V vert(A a)
   {
    V o;
    UNITY_SETUP_INSTANCE_ID(a);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    if(a.pos.x < -10) a.pos.z-=_Travel;
    o.world=TransformObjectToWorld(a.pos);
    o.pos=TransformWorldToHClip(o.world);
    o.normal=TransformObjectToWorldNormal(a.normal);
    o.paint=_GearTint.w>0 ? float4(_GearTint.xyz*.52,0) : a.paint;
    return o;
   }
   half4 frag(V i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 p=i.world, n=normalize(i.normal);
    float3 eye=_WorldSpaceCameraPos-p;
    float d=length(eye);
    float3 l=float3(-p.x,3.05-p.y,2-frac(p.z*.25)*4);
    float3 base=i.paint.rgb;
    float3 col=base;
    if(i.paint.a<.1)
    {
      float3 h=normalize(normalize(eye)+normalize(l));
      float shine=pow(saturate(dot(n,h)),32);
      float2 uv=float2(p.x+p.y,p.z+.37*p.y);
      float grain=frac(52.982*frac(dot(floor(uv*float2(420,26)),float2(.06711,.005837))));
      float wear=saturate((6-d)*.25);
      col*=1+wear*((grain-.5)*.13+step(.982,grain)*.24);
      col+=float3(.98,.68,.42)*shine*.23;
      col+=float3(.016,.048,.059)*pow(1-saturate(dot(normalize(eye),n)),3);
      if(n.y>.98 && p.y<-.84)
          col+=float3(.014,.11,.13)*exp(-abs(abs(p.x)-1.325)*14);
    }
    else if(i.paint.a<.8 && abs(p.z-_Leak.y)<1.8 && _Leak.z>0)
        col=float3(1,.26,.035)*_Leak.z;
    col*=lerp(.62,1,saturate(_Power));
    if(_Power<1 && fmod(floor((p.z+4)/2),3)<1)
    {
      float factor=_Power<.5 ? _Power : .54;
      if(p.y>2.5 && i.paint.a>.9) factor=_Power<.5 ? .025 : .13;
      col*=factor;
    }
    return half4(lerp(col,float3(.017,.036,.06),1-exp(-.00051*d*d)),1);
   }
   ENDHLSL
  }
 }
}
