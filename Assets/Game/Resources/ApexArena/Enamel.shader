Shader "BattleArena/Enamel"
{
    Properties { _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            CBUFFER_END
            struct InData { float3 p:POSITION; float3 n:NORMAL; half4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Vary { float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            Vary Vert(InData a)
            {
                Vary o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w=TransformObjectToWorld(a.p);
                o.p=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(a.n);
                o.c=a.c;
                return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 delta=GetCameraPositionWS()-i.w;
                half3 v=normalize(delta);
                half3 n=normalize(i.n);
                half3 base=i.c.rgb*_Tint.rgb;
                if(i.c.a<.1)
                {
                    float h=saturate(-v.y);
                    half3 sky=lerp(half3(.94,.46,.32),half3(.27,.26,.56),smoothstep(0,.22,h));
                    sky=lerp(sky,half3(.026,.055,.165),smoothstep(.15,.78,h));
                    float d=length(-v-normalize(float3(.93,.36,.15)));
                    sky+=half3(.4,.14,.05)*exp(-6*d);
                    sky=lerp(sky,half3(1,.86,.54),1-smoothstep(.116,.118,d));
                    return half4(sky,1);
                }
                Light key=GetMainLight(TransformWorldToShadowCoord(i.w));
                half sun=saturate(dot(n,key.direction))*key.shadowAttenuation;
                half3 light=lerp(half3(.17,.18,.29),half3(.64,.73,.94),n.y*.5+.5)+half3(.67,.58,.52)*sun;
                half rim=pow(1-saturate(dot(n,v)),4);
                half shine=pow(saturate(dot(n,normalize(v+key.direction))),48)*sun;
                half3 rgb=base*light+shine*.21+rim*half3(.067,.113,.19);
                if(i.c.a<.75) rgb=base*1.48;
                else if(i.c.a<.9 && n.y>.9)
                {
                    float2 tile=frac(i.w.xz*4.);
                    float2 seam=min(tile,1.-tile);
                    float edgeDistance=min(seam.x,seam.y);
                    float aa=max(fwidth(i.w.x*4.),fwidth(i.w.z*4.));
                    rgb*=1.-.07*(1.-smoothstep(0.,.015+aa,edgeDistance))*saturate(1.-aa*3.);
                    float2 grid=abs(frac(i.w.xz+.5)-.5);
                    float2 pixel=max(fwidth(i.w.xz),.0001);
                    float2 grooves=(1.-smoothstep(.002,.009+pixel*.6,grid))*saturate(.022/pixel);
                    rgb*=1.-.36*max(grooves.x,grooves.y);
                    float2 dist=float2(18.,13.)-abs(i.w.xz);
                    rgb+=lerp(half3(.01,.18,.31),half3(.34,.085,.01),smoothstep(-2.,2.,i.w.x))*exp(-min(dist.x,dist.y)*1.5);
                }
                half haze=smoothstep(29.,112.,length(delta));
                return half4(lerp(rgb,half3(.235,.244,.48),haze*.88),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
