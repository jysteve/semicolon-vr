Shader "Puzzle/OrbitView"
{
 Properties { _Ending ("Sequence",Float)=0 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+200" }
  Pass
  {
   Cull Front ZWrite On
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float _Ending, _Travel, _Warp, _Stress;
   float _Approach;
   struct A {float3 pos:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V {float4 pos:SV_POSITION; float3 world:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
   V vert(A a)
   {
    V o;
    UNITY_SETUP_INSTANCE_ID(a);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.world=TransformObjectToWorld(a.pos);
    o.pos=TransformWorldToHClip(o.world);
    return o;
   }
   float hash(float3 v)
   {
    v=frac(v*.1031); v+=dot(v,v.yzx+33.33);
    return frac((v.x+v.y)*v.z);
   }
   float noise(float3 p)
   {
    float3 i=floor(p), f=frac(p);
    f=f*f*(3-2*f);
    float4 a=float4(hash(i),hash(i+float3(1,0,0)),hash(i+float3(0,1,0)),hash(i+float3(1,1,0)));
    i.z+=1;
    float4 b=float4(hash(i),hash(i+float3(1,0,0)),hash(i+float3(0,1,0)),hash(i+float3(1,1,0)));
    a=lerp(a,b,f.z);
    return lerp(lerp(a.x,a.y,f.x),lerp(a.z,a.w,f.x),f.y);
   }
   float fbm(float3 p)
   {
    float n=0, w=.51;
    [unroll] for(int j=0;j<6;j++){n+=w*noise(p);p=p.yzx*2.08+4.76;w*=.5;}
    return n;
   }
   float stars(float3 p, float threshold, float width)
   {
    float3 c=frac(p)-.5;
    float h=hash(floor(p));
    return step(threshold,h)*exp(-dot(c,c)/width)*(.4+1.4*hash(floor(p)+13));
   }
   float3 galaxy(float3 r)
   {
    float3 axis=normalize(float3(.17,.115,1));
    float3 u=normalize(cross(float3(0,1,0),axis));
    float2 uv=float2(dot(r,u),dot(r,cross(axis,u)));
    float2 q=float2(uv.x+.4*uv.y,(uv.y-.4*uv.x)*2.2);
    float rad=length(q)*4.7;
    if(rad>1.7 || dot(r,axis)<0) return 0;
    float dust=fbm(float3(q*63,42));
    float arc=atan2(q.y,q.x)+5*log(.12+rad)+dust*2;
    float arm=pow(saturate(.5+.5*cos(2*arc)),3);
    float3 core=float3(1,.68,.4)*exp(-rad*12)*2.4;
    float3 disc=lerp(float3(.12,.26,.93),float3(.91,.35,.64),dust);
    return core+disc*exp(-rad*3.6)*(.19+arm*1.8)*(.18+2*dust);
   }
   half4 frag(V v):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(v);
    float3 r=normalize(v.world-_WorldSpaceCameraPos);
    float3 sky=float3(.003,.006,.014);
    float gas=fbm(r*5+9);
    float band=exp(-abs(dot(r,normalize(float3(.33,.96,-.18)))+.2*(gas-.5))*7);
    float dust=fbm(r*32+1);
    sky+=lerp(float3(.045,.075,.32),float3(.34,.079,.31),gas)*band*pow(dust,2)*.72;
    // Blue reflection nebula with a dark filament and scattered hot stars.
    float filament=abs(r.y-.2*r.x+.085+.32*(gas-.48)+.075*(dust-.5));
    float veil=exp(-9*filament)*smoothstep(.28,.75,dust);
    sky*=float3(.39,.54,.71);
    sky+=veil*lerp(float3(.018,.12,.39),float3(.29,.06,.17),gas);
    sky*=1-.54*exp(-100*filament);
    sky+=stars(r*220,.88,.021)*veil*float3(.66,.82,1);
    sky+=galaxy(r);
    sky+=stars(r*139,lerp(.89,.961,saturate(_Warp)),.009)*float3(.7,.82,1)+stars(r*327,lerp(.85,.948,saturate(_Warp)),.025)*(.15+band*.5);
    float lane=dot(r,normalize(float3(.43,-1,.03)))+.055*(dust-.5);
    float glow=exp(-abs(lane)*13)*(1-.8*exp(-abs(lane+.012)*95));
    sky+=glow*(float3(.34,.28,.24)*dust*dust+stars(r*440,.78,.046)*float3(.48,.52,.83));
    sky+=stars(r*63,lerp(.955,.975,saturate(_Warp)),.006)*lerp(float3(.4,.65,1),float3(1,.65,.29),gas);
    sky+=galaxy(normalize(float3(-r.z,r.y+.08,-r.x)))*float3(.39,.65,1);
    if(_Warp>0)
    {
      float2 uv=(v.pos.xy-.5*_ScaledScreenParams.xy)/_ScaledScreenParams.y;
      float radial=length(uv);
      float spoke=atan2(uv.y,uv.x+1e-6)*73.8479;
      float id=floor(spoke);
      float h=hash(float3(id,7,3));
      float head=frac(h+_Time.y*(1.5+h));
      float streak=smoothstep(0,.025,head-radial)*(1-smoothstep(.025,.12+.34*h,head-radial));
      streak*=exp(-90*pow(abs(frac(spoke)-.5),2))*smoothstep(.055,.29,radial);
      sky*=lerp(1.0,.28,saturate(_Warp));
      sky+=_Warp*(float3(.003,.009,.024)+streak*lerp(float3(.06,.23,.52),float3(.44,.65,.8),h));
    }
    if(_Ending>1.5)
    {
      // In pursuit view the engine nozzles face the camera; the nose points down -Z.
      float progress=saturate(_Approach);
      float miss=saturate(-_Approach);
      float3 axis=normalize(float3(-.22-.84*miss,.072-.15*progress,-1));
      float radius=.053+.58*pow(progress,3);
      float3 offset=r-axis;
      float dist=length(offset);
      sky+=float3(.14,.23,.39)*exp(-120*abs(dist-radius));
      if(dist<radius)
      {
        float3 n=normalize(offset-axis*sqrt(max(0,radius*radius-dist*dist)));
        float key=saturate(dot(n,normalize(float3(.86,.34,.46))));
        float mineral=.28+.55*fbm(n*7)+.16*noise(n*135);
        sky=float3(.87,.91,1)*mineral*(.024+key);
      }
      return half4(sky,1);
    }
    if(_Ending>.5)
    {
      if(r.y<-.085)
      {
        float3 ground=_WorldSpaceCameraPos-r*(_WorldSpaceCameraPos.y/r.y);
        float2 uv=ground.xz*.21;
        float3 cell=float3(floor(uv),4);
        float2 shift=float2(hash(cell),hash(cell+3))-.5;
        float size=.08+.21*hash(cell+19);
        float2 local=frac(uv)-.5-shift*.34;
        float crater=length(local)/size;
        float shade=.11+.38*fbm(ground*.83)+.11*noise(ground*12);
        shade+=(.12+local.x*.38)*exp(-abs(crater-1)*10)-(.11+local.x*.4)*(1-smoothstep(.5,1,crater));
        shade*=.65+.32*noise(ground*3.7);
        float2 offset=ground.xz-float2(500,0);
        float2 baseDelta=offset-float2(4,18);
        float2 baseUV=float2(dot(baseDelta,float2(.951,-.309)),dot(baseDelta,float2(.309,.951)));
        float2 edge=abs(baseUV-float2(1.15,1.04))-float2(12.7,5.35);
        float2 lockEdge=abs(baseUV-float2(5.38,-4.6))-float2(4.46,2.6);
        float2 arrayEdge=abs(float2(abs(baseUV.x)-16,baseUV.y-1.4))-float2(3.7,1.9);
        float shadow=min(max(edge.x,edge.y),min(max(lockEdge.x,lockEdge.y),max(arrayEdge.x,arrayEdge.y)));
        shade*=.32+.68*smoothstep(-.22,.84,shadow);
        float height=7*(1-_Approach)*(1-_Approach);
        float2 q=offset-float2(.52,.4)*(height+1.45);
        float body=length(q/float2(1.65,3.6));
        float wings=length((q-float2(0,.6))/float2(4.1,1.1));
        shade*=.98-.73*(1-smoothstep(.64,1.08+.13*height,min(body,wings)));
        float dust=smoothstep(.37,.7,_Approach)*(1-smoothstep(.82,1,_Approach));
        shade+=dust*.4*noise(float3(normalize(offset+.001)*18,length(offset)*2-_Time.y*7))*exp(-.14*length(offset));
        // Ground-space lights remain fixed to the regolith as the camera descends.
        float row=clamp(floor((8.4-offset.y)/1.65+.5),0,7);
        float2 beacon=float2(abs(offset.x)-(3.25+.28*row),offset.y-(8.4-row*1.65));
        float power=smoothstep(.025+.082*row,.105+.082*row,_Approach);
        float core=1-smoothstep(.075,.155,length(beacon));
        float halo=.37*exp(-dot(beacon,beacon)*6);
        float3 lamp=lerp(float3(.16,.87,1),float3(1,.54,.13),step(6.5,row));
        return half4(float3(.86,.88,1)*shade+lamp*(core+halo)*power,1);
      }
      return half4(sky,1);
    }
    // Nearby ice crosses the side windows faster than the distant star field.
    float3 origin=_WorldSpaceCameraPos+float3(0,0,_Travel);
    if(abs(r.x)>.08)
    {
      float3 ice=origin+r*((sign(r.x)*10-origin.x)/r.x);
      sky+=stars(ice*.75,.84,.002)*float3(.48,.77,1)*smoothstep(.08,.42,abs(r.x));
    }
    float3 lunar=normalize(float3(.48,.055,1));
    float sep=length(r-lunar);
    if(sep<.083)
    {
      float3 normal=normalize(r*dot(lunar,r)-lunar-r*sqrt(max(0,.083*.083-sep*sep)));
      float regolith=.24+.62*fbm(normal*8)+.19*noise(normal*140);
      float phase=saturate(dot(normal,normalize(float3(-.82,.42,.18))));
      sky=float3(.92,.96,1)*regolith*(.018+phase);
    }
    float3 delta=float3(-53,-14,99-_Travel*.24)-_WorldSpaceCameraPos;
    float proj=dot(delta,r);
    float dist=length(delta-r*proj);
    const float radius=24;
    if(proj>0)
    {
     sky+=float3(.095,.36,.92)*exp(-abs(dist-radius)*2.25);
     if(dist<radius)
     {
      float3 n=(r*(proj-sqrt(radius*radius-dist*dist))-delta)/radius;
      float3 sun=normalize(float3(.23,.61,-.76));
      float daylight=dot(n,sun);
      float light=saturate(daylight);
      float rim=pow(saturate(1-dot(n,-r)),3);
      float3 coord=n*3.9+float3(6,11,8);
      float fine=fbm(coord*16);
      float elevation=fbm(coord+float3(fine,.12,.15)*.32)+.055*(fine-.5);
      float shore=smoothstep(.537,.547,elevation);
      float3 sea=lerp(float3(.002,.024,.104),float3(.008,.19,.29),pow(saturate(elevation*2),8));
      float3 rock=lerp(float3(.042,.131,.054),float3(.45,.28,.105),smoothstep(.47,.76,fbm(coord*2.6)+.13*fine));
      rock*=.44+fine*1.14;
      rock+=smoothstep(.64,.78,elevation+fine*.12)*.36;
      sea+=float3(.55,.65,.85)*pow(saturate(dot(n,normalize(sun-r))),55)*.55;
      float3 terrain=lerp(sea,rock,shore);
      terrain=lerp(terrain,float3(.8,.91,1),smoothstep(.87,.98,abs(n.y)+.09*fine));
      float3 wind=n*15;
      wind.x+=sin(7*n.y)*1.3;
      wind.z+=noise(wind*.5)*2;
      wind.y*=2.8;
      float clouds=fbm(wind+fbm(wind*.48)*2.1);
      float detail=fbm(wind*6.5);
      float cover=smoothstep(.51,.68,clouds+.23*(detail-.5));
      float3 ground=lerp(terrain*(1-.29*cover),float3(.84,.91,1)*(.55+detail),cover);
      sky=ground*(.04+light)+float3(.012,.084,.39)*rim+float3(.21,.62,1)*pow(rim,3);
      sky+=float3(1,.45,.09)*shore*step(.86,noise(n*430))*saturate(-daylight*3)*(1-cover);
     }
    }
    // Side pane at hull-local x = 2.53, with the same pitch as the window frames.
    if(_Stress>0 && abs(r.x)>.08)
    {
      float pane=(sign(r.x)*3.1625-_WorldSpaceCameraPos.x)/r.x;
      float3 hit=_WorldSpaceCameraPos+r*pane;
      float2 glass=float2(frac(hit.z*.5)*2-1,hit.y-.65);
      if(hit.z>0 && hit.z<48 && abs(glass.y)<.46 && abs(glass.x)<.91)
      {
        float seed=hash(float3(floor(hit.z*.5),sign(r.x),9));
        float grain=noise(hit*29);
        float border=min(.91-abs(glass.x),.46-abs(glass.y));
        float frost=1-smoothstep(.01,.05+.21*_Stress,border+.09*(grain-.5));
        sky=lerp(sky,float3(.51,.71,.84),frost*_Stress*(.22+.48*grain));
        float2 p=glass-float2(seed>.5 ? .82 : -.82,.31-seed*.54);
        float radius=length(p);
        float ray=abs(sin(atan2(p.y,p.x)+seed*19+.09*sin(radius*64)));
        float fissure=min(ray,abs(sin(atan2(p.y,p.x)*3+seed*19+.17*sin(radius*53))));
        sky+=float3(.48,.78,.92)*(1-smoothstep(.001,.008,fissure*radius))*
             (1-smoothstep(.06,.17+.29*_Stress,radius))*(.26+.34*_Stress);
      }
      float3 debris=origin+r*((sign(r.x)*15-origin.x)/r.x);
      float2 rockUV=debris.yz/7+float2(.5,0);
      float2 cellID=floor(rockUV);
      float rock=hash(float3(cellID,sign(r.x)));
      float2 q=frac(rockUV)-.5;
      q.y+=.24*(rock-.5);
      q.x*=1.45;
      if(rock>.48 && dot(q,q)<.025)
      {
        float relief=noise(float3(q*25,rock*17));
        float radius=.055+.07*rock+.036*(relief-.5);
        float limb=length(q)/radius;
        float light=saturate(.25+dot(q,float2(.8,-.45))/radius);
        float3 stone=float3(.39,.36,.34)*(.12+light)*(.35+relief);
        sky=lerp(sky,stone,1-smoothstep(.96,1,limb));
      }
    }
    return half4(sky,1);
   }
   ENDHLSL
  }
 }
}
