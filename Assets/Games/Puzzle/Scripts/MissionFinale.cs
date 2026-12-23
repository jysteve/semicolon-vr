using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace Semicolon.Games.Puzzle
{
    public sealed class MissionFinale : MonoBehaviour
    {
        Camera shot, player;
        Semicolon.Core.CoopPlayer driver;
        Transform stage,ship,plume,gear;
        Material sky;
        AudioSource rush;
        AudioClip sweep;
        const float Launch=1.68f;
        void BuildRush()
        {
            rush=gameObject.AddComponent<AudioSource>();
            rush.playOnAwake=false;
            const int rate=24000;
            var data=new float[rate*7];
            var noise=new System.Random(451);
            float low=0,air=0,phase=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=(float)i/rate;
                float n=(float)noise.NextDouble()*2-1;
                float charge=Mathf.Clamp01((t-.16f)/(Launch-.16f));
                float fire=Mathf.SmoothStep(0,1,(t-Launch)/.19f);
                float tail=1-Mathf.SmoothStep(0,1,(t-6.12f)/.88f);
                float latch=0;
                if(t<.32f)
                {
                    float x=t<.086f?t:t-.086f;
                    latch=(.34f*n+.19f*Mathf.Sin(2460*x)+.18f*Mathf.Sin(608*x))*
                        Mathf.Exp(-48*x)*Mathf.Clamp01(x*1000);
                }
                low+=.044f*(n-low);
                air+=(.13f+.34f*fire)*(n-air);
                phase+=2*Mathf.PI*(81+582*charge*charge)/rate;
                if(phase>2*Mathf.PI)phase-=2*Mathf.PI;
                float coil=(Mathf.Sin(phase)+.36f*Mathf.Sin(phase*2))*
                    (.062f+.11f*charge)*Mathf.Clamp01(charge*6)*(1-fire);
                float elapsed=Mathf.Max(0,t-Launch);
                float wind=.56f*air+.31f*low+.09f*Mathf.Sin(296*elapsed+12*(1-Mathf.Exp(-12*elapsed)));
                data[i]=latch+coil+wind*fire*tail*(.69f+.31f*Mathf.Exp(-elapsed*1.6f));
            }
            sweep=AudioClip.Create("Drive ignition",data.Length,1,rate,false);
            sweep.SetData(data,0);
            rush.clip=sweep;
        }
        readonly System.Collections.Generic.Dictionary<string,Material> paints=new();
        PuzzleResult last;
        float start;
        public const float Cut=5f, Approach=Cut+7f, End=Approach+6.6f;
        Transform dome;
        readonly Transform[] exhaust=new Transform[2];
        public float Age { get; private set; }
        RenderTexture film;
        Canvas screen;
        Text caption;
        int originalMask;
        public bool ScreenVisible => screen && screen.gameObject.activeSelf;

        void ShowScreen(Camera view)
        {
            if (!screen)
            {
                // Render a single cinematic frame for both eyes. Keep the tracked XR camera live.
                film=new RenderTexture(1280,720,24){name="Puzzle ending"};
                shot.stereoTargetEye=StereoTargetEyeMask.None;
                shot.GetUniversalAdditionalCameraData().allowXRRendering=false;
                shot.targetTexture=film;
                shot.aspect=16f/9;
                shot.depth=view.depth-1;
                screen=new GameObject("Mission screen",typeof(Canvas)).GetComponent<Canvas>();
                screen.renderMode=RenderMode.WorldSpace;
                screen.worldCamera=view;
                screen.transform.SetParent(view.transform,false);
                screen.transform.localPosition=Vector3.forward*1.6f;
                screen.transform.localScale=Vector3.one*.0018f;
                ((RectTransform)screen.transform).sizeDelta=new(1280,720);
                screen.gameObject.layer=5;
                var image=screen.gameObject.AddComponent<RawImage>();
                image.texture=film;
                image.raycastTarget=false;
                caption=new GameObject("Result",typeof(Text)).GetComponent<Text>();
                caption.gameObject.layer=5;
                caption.transform.SetParent(screen.transform,false);
                caption.rectTransform.sizeDelta=new(1260,120);
                caption.rectTransform.anchoredPosition=new(0,-282);
                caption.font=PuzzleStyle.Face;
                caption.fontSize=34;
                caption.alignment=TextAnchor.MiddleCenter;
                caption.gameObject.AddComponent<Shadow>();
            }
            originalMask=view.cullingMask;
            screen.gameObject.SetActive(true);
        }

        public void Caption(PuzzleManager game,bool menu)
        {
            screen.enabled=!menu;
            player.cullingMask=menu?originalMask:1<<5;
            bool won=last==PuzzleResult.Won;
            caption.text=Age>=End ? (won?"착륙 성공":"착륙 실패")+"\n"+PuzzleCopy.Score(game)
                : Age<Approach ? (won?"달 궤도로 진입합니다.":"자세 제어에 실패했습니다.")
                : (won?"추진을 멈추고 착륙합니다.":"구조 신호를 송신합니다.");
        }

        void Restore()
        {
            if(ScreenVisible)
            {
                if(player)player.cullingMask=originalMask;
                screen.gameObject.SetActive(false);
            }
            else if(player)player.enabled=true;
            player=null;
        }
        public static Vector3 Turbulence(float t,float seed)
        {
            float Channel(float offset,float hz)=>
                1.7f*(Mathf.PerlinNoise(seed+offset,t*hz)-.5f)+
                .73f*(Mathf.PerlinNoise(seed+offset+.37f,t*hz*2.13f)-.5f);
            return new Vector3(Channel(3.8f,9.4f),Channel(9.2f,13.7f)*.81f,Channel(23.1f,7.6f)*.6f);
        }
        public Vector3 Impact {get;private set;}

        Transform Piece(Transform parent,PrimitiveType kind,Vector3 pos,Vector3 size,string hex,float tilt=0)
        {
            var o=GameObject.CreatePrimitive(kind);
            o.GetComponent<Collider>().enabled=false;
            o.transform.SetParent(parent,false);
            o.transform.localPosition=pos;
            o.transform.localScale=size;
            o.transform.localRotation=Quaternion.Euler(0,0,tilt);
            o.GetComponent<Renderer>().sharedMaterial=Finish(hex);
            return o.transform;
        }

        Transform outpost;

        void BuildOutpost()
        {
            outpost=new GameObject("Lunar relay station").transform;
            outpost.SetParent(stage,false);
            outpost.localPosition=new(4,0,18);
            outpost.localScale=new(3.2f,2.15f,2.65f);
            outpost.localRotation=Quaternion.Euler(0,18,0);
            const PrimitiveType block=PrimitiveType.Cube, drum=PrimitiveType.Cylinder;
            Piece(outpost,block,new(0,.18f,0),new(7.8f,.36f,3.7f),Iron);
            Piece(outpost,block,new(0,1.04f,0),new(6,.98f,1.4f),White);
            for(int i=0;i<2;i++)
            {
                float x=i==0?-1.62f:1.55f;
                float radius=i==0?1.6f:1.14f;
                Piece(outpost,drum,new(x,1.35f,0),new(radius*2,1,radius*2),White);
                Piece(outpost,PrimitiveType.Sphere,new(x,2.31f,0),new(radius*2,1.62f,radius*2),White);
                Piece(outpost,drum,new(x,1.84f,0),new(radius*2+.06f,.29f,radius*2+.06f),Black);
                Piece(outpost,drum,new(x,1.38f,0),new(radius*2+.08f,.065f,radius*2+.08f),Gold);
                for(int j=-2;j<=2;j++)
                {
                    float angle=j*.5f;
                    Piece(outpost,block,new(x+radius*Mathf.Sin(angle),1.84f,-radius*Mathf.Cos(angle)),
                        new(.32f,.21f,.13f),Glow).localRotation=Quaternion.Euler(0,-j*28.65f,0);
                }
            }
            Piece(outpost,block,new(-1.62f,.84f,-1.6f),new(1.04f,1.1f,.51f),Iron);
            Piece(outpost,block,new(-1.62f,.8f,-1.87f),new(.71f,.9f,.05f),Black);
            Piece(outpost,block,new(-1.62f,1.32f,-1.87f),new(.82f,.08f,.06f),Glow);
            Piece(outpost,drum,new(-1.62f,3.73f,0),new(.21f,.76f,.21f),Iron);
            var dish=Piece(outpost,PrimitiveType.Sphere,new(-1.62f,4.54f,0),new(2.3f,.32f,2.3f),White);
            dish.localRotation=Quaternion.Euler(-28,0,-38);
            Vector3 axis=dish.localRotation*Vector3.up;
            Piece(outpost,drum,dish.localPosition+axis*.48f,new(.07f,.48f,.07f),Iron).localRotation=dish.localRotation;
            Piece(outpost,PrimitiveType.Sphere,dish.localPosition+axis,new(.22f,.22f,.22f),Gold);
            Piece(outpost,drum,new(3.34f,2.12f,0),new(.12f,1.98f,.12f),Iron);
            Piece(outpost,block,new(3.34f,4.1f,0),new(.19f,.25f,.19f),Glow);
            // Cargo lock with segmented doors, overhead rail and inset guide lamps.
            Piece(outpost,block,new(1.68f,.88f,-1.65f),new(2.74f,1.76f,1.78f),Iron);
            Piece(outpost,block,new(1.68f,1.8f,-1.72f),new(2.94f,.16f,1.97f),White);
            Piece(outpost,block,new(1.68f,.81f,-2.56f),new(2.37f,1.61f,.08f),Black);
            for(int i=0;i<7;i++)
                Piece(outpost,block,new(1.68f,.13f+i*.203f,-2.62f),new(2.15f,.17f,.05f),Iron);
            for(int side=-1;side<=1;side+=2)
            {
                float jamb=1.68f+side*1.24f;
                Piece(outpost,block,new(jamb,.85f,-2.54f),new(.18f,1.7f,.33f),White);
                Piece(outpost,block,new(jamb,.94f,-2.72f),new(.07f,1.15f,.04f),Gold);
                Piece(outpost,block,new(1.68f+side*.66f,1.58f,-2.64f),new(.91f,.06f,.08f),Glow);
                for(int tier=0;tier<3;tier++)
                    Piece(outpost,block,new(side*3.49f,.6f+tier*.41f,-.24f),new(.5f,.33f,1.84f),tier==1?Gold:White);
                for(int j=0;j<3;j++)
                {
                    float px=side*(4.21f+j*.76f);
                    Piece(outpost,block,new(px,.54f,.2f),new(.07f,1.08f,.12f),Iron);
                    Piece(outpost,block,new(px,1.07f,.2f),new(.73f,.1f,1.46f),"25466B").localRotation=Quaternion.Euler(-26,0,0);
                    Piece(outpost,block,new(px,.77f,-.45f),new(.73f,.055f,.045f),White);
                }
            }
        }

        void Build()
        {
            stage=new GameObject("Approach").transform;
            stage.SetParent(transform,false);
            stage.position=new(500,0,0);
            BuildRush();
            shot=new GameObject("Mission camera").AddComponent<Camera>();
            shot.transform.SetParent(stage,false);
            shot.farClipPlane=110;
            dome=Piece(stage,PrimitiveType.Cube,Vector3.zero,Vector3.one*100,"000000");
            sky=new Material(Resources.Load<Shader>("OrbitView"));
            dome.GetComponent<Renderer>().sharedMaterial=sky;
            ship=new GameObject("Lander").transform;
            ship.SetParent(stage,false);
            Airframe();
            shot.fieldOfView=42;
        }

        readonly System.Collections.Generic.List<Mesh> shells=new();
        Material Finish(string hex)
        {
            if(paints.TryGetValue(hex,out var mat))return mat;
            ColorUtility.TryParseHtmlString("#"+hex,out var c);
            mat=new Material(Resources.Load<Shader>("FlightMetal"));
            Vector4 tint=QualitySettings.activeColorSpace==ColorSpace.Linear?c.linear:c;
            tint.w=hex==Glow || hex=="FF492D"?1:0;
            mat.SetVector("_Paint",tint);
            paints[hex]=mat;
            return mat;
        }
        const string Glow="5BF5FF", White="E5E8E8", Iron="495B76", Black="10203A", Gold="ED892B";
        // Octagonal lofts follow a longitudinal keel; each station gives z, half-width,
        // floor height and crown height. Split vertices keep the armour facets crisp.
        void Loft(float x,string paint,params Vector4[] stations)
        {
            var points=new System.Collections.Generic.List<Vector3>();
            var indices=new System.Collections.Generic.List<int>();
            Vector3 At(Vector4 s,int k)
            {
                float a=(k+.5f)*Mathf.PI/4;
                return new(x+s.y*Mathf.Cos(a)*1.08239f, (s.z+s.w)*.5f+(s.w-s.z)*.5412f*Mathf.Sin(a),s.x);
            }
            for(int j=0;j<stations.Length-1;j++)
            for(int i=0;i<8;i++)
            {
                int v=points.Count;
                points.Add(At(stations[j],i));points.Add(At(stations[j],i+1));
                points.Add(At(stations[j+1],i+1));points.Add(At(stations[j+1],i));
                indices.AddRange(new[]{v,v+1,v+2,v,v+2,v+3});
            }
            foreach(var s in new[]{stations[0],stations[stations.Length-1]})
            {
                int v=points.Count;
                for(int i=0;i<8;i++)points.Add(At(s,i));
                for(int i=1;i<7;i++)indices.AddRange(new[]{v,v+i,v+i+1});
            }
            var mesh=new Mesh {vertices=points.ToArray(),triangles=indices.ToArray()};
            mesh.RecalculateNormals(); shells.Add(mesh);
            var go=new GameObject("Panel");
            go.transform.SetParent(ship,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=Finish(paint);
        }

        void Airframe()
        {
            gear=new GameObject("Landing gear").transform;
            gear.SetParent(ship,false);
            var tube=PrimitiveType.Cylinder;
            var box=PrimitiveType.Cube;
            Loft(0,Black,new(-4.2f,.24f,1.28f,1.47f),new(-2,1,.89f,1.67f),new(2.65f,1,.84f,1.76f));
            Loft(0,White,new(-4.18f,.22f,1.4f,1.48f),new(-2.25f,.97f,1.2f,1.87f),new(-.72f,1.13f,1.08f,2.44f),new(2.45f,1.05f,1,2.21f));
            Loft(0,"0E3653",new(-3.04f,.57f,1.62f,1.76f),new(-1.43f,.86f,1.72f,2.59f),new(-.6f,.68f,2.21f,2.53f));
            Loft(0,Iron,new(-3.1f,.035f,1.7f,1.77f),new(-1.42f,.05f,2.56f,2.625f),new(-.59f,.05f,2.46f,2.58f));
            Loft(0,Iron,new(-.4f,.56f,2.25f,2.5f),new(2.37f,.49f,2.16f,2.36f));
            for(int j=0;j<8;j++) Piece(ship,box,new(0,2.51f-j*.015f,-.18f+j*.32f),new(.74f,.04f,.12f),Black);
            for(int s=-1;s<=1;s+=2)
            {
                Piece(ship,box,new(s*2.44f,1.23f,1.02f),new(4.25f,.19f,1.73f),Iron).localRotation=Quaternion.Euler(0,-s*28,s*4);
                Piece(ship,box,new(s*2.42f,1.34f,.87f),new(4.14f,.1f,1.15f),White).localRotation=Quaternion.Euler(0,-s*28,s*4);
                Piece(ship,box,new(s*2.52f,1.33f,.23f),new(4.06f,.11f,.135f),Gold).localRotation=Quaternion.Euler(0,-s*28,s*4);
                float x=s*1.62f;
                Loft(x,Iron,new(-2.02f,.43f,1.07f,1.8f),new(-1.02f,.68f,.86f,2.21f),new(2.64f,.61f,.94f,2.03f));
                Loft(x,White,new(-1.91f,.44f,1.29f,1.84f),new(-.97f,.62f,1.44f,2.27f),new(1.85f,.57f,1.48f,2.18f));
                Loft(x,Gold,new(-.89f,.655f,1.42f,2.28f),new(-.64f,.65f,1.42f,2.28f));
                Piece(ship,box,new(x,1.46f,-2.04f),new(.68f,.39f,.1f),Black);
                for(int j=0;j<3;j++) Piece(ship,box,new(x,1.34f+j*.12f,-2.099f),new(.48f,.036f,.02f),Glow);
                for(int j=0;j<6;j++)Piece(ship,box,new(x+s*.64f,1.49f,.03f+j*.27f),new(.05f,.32f,.115f),Black);
                Piece(ship,box,new(x+s*.38f,2.55f,1.96f),new(.13f,1.75f,1.04f),White).localRotation=Quaternion.Euler(31,0,-s*22);
                Piece(ship,box,new(x+s*.65f,3.12f,2.35f),new(.15f,.19f,1.08f),Gold).localRotation=Quaternion.Euler(31,0,-s*22);
                Piece(ship,box,new(s*4.26f,1.39f,1.99f),new(.19f,.23f,1.66f),Black);
                Piece(ship,box,new(s*4.26f,1.39f,1.12f),new(.14f,.15f,.15f),s>0?Glow:"FF492D");
                Piece(ship,tube,new(x,1.42f,2.91f),new(1,.44f,1),Black).localRotation=Quaternion.Euler(90,0,0);
                Piece(ship,tube,new(x,1.42f,3.37f),new(.79f,.03f,.79f),Glow).localRotation=Quaternion.Euler(90,0,0);
                foreach(int z in new[]{-1,1})
                {
                    Piece(gear,tube,new(x,.57f,z*1.24f),new(.14f,.53f,.14f),Iron,18*s);
                    Piece(gear,tube,new(x+s*.14f,.29f,z*1.24f),new(.19f,.21f,.19f),Gold,18*s);
                    Piece(gear,tube,new(x+s*.19f,.065f,z*1.24f),new(.58f,.065f,.58f),Black);
                }
            }
            Piece(ship,tube,new(0,.77f,0),new(1.19f,.24f,1.19f),Iron);
            plume=Piece(ship,PrimitiveType.Sphere,new(0,-.25f,0),new(.65f,1.8f,.65f),Glow);
            paints["jet"]=new Material(Resources.Load<Shader>("DescentJet"));
            plume.GetComponent<Renderer>().sharedMaterial=paints["jet"];
            for(int i=0;i<2;i++)
            {
                var jet=exhaust[i]=Piece(ship,PrimitiveType.Sphere,Vector3.zero,Vector3.one,Glow);
                jet.localRotation=Quaternion.Euler(-90,0,0);
                jet.GetComponent<Renderer>().sharedMaterial=paints["jet"];
            }

        }
        public void Tick(PuzzleResult result,Camera view,float elapsed,bool vr=false)
        {
            Age=result==PuzzleResult.None?0:elapsed;
            if(last!=result)
            {
                last=result; start=Time.time;
                if(shot){rush.Stop();stage.gameObject.SetActive(false);Restore();}
                if(driver){driver.enabled=true; driver=null;}
            }
            Impact=Vector3.zero;
            if(result==PuzzleResult.None)return;
            bool won=result==PuzzleResult.Won;
            if(!vr && !driver)
            {
                driver=view.GetComponentInParent<Semicolon.Core.CoopPlayer>();
                if(driver)driver.enabled=false;
            }
            if(Age<Cut)
            {
                float strength=won?.028f*Mathf.Exp(-Age*1.8f):
                    (.065f+.105f*Mathf.SmoothStep(0,1,Age/3f))*Mathf.Clamp01((Cut-Age)*1.5f);
                Impact=Turbulence(Age,Mathf.Repeat(start,173))*strength;
                return;
            }
            if(!shot)Build();
            if(!player)
            {
                player=view;
                stage.gameObject.SetActive(true);
                if(vr) ShowScreen(view);
                else view.enabled=false;
                rush.Play();
            }
            if(Age<Approach || !won)
            {
                if(outpost)outpost.gameObject.SetActive(false);
                Fly(won,Age-Cut);
                return;
            }
            float t=Mathf.Clamp01((Age-Approach)/(End-Approach));
            if(!outpost)BuildOutpost();
            outpost.gameObject.SetActive(true);
            dome.localPosition=Vector3.zero;
            foreach(var jet in exhaust)jet.gameObject.SetActive(false);
            sky.SetFloat("_Warp",0);
            shot.fieldOfView=42;
            sky.SetFloat("_Ending",1);
            sky.SetFloat("_Approach",t);
            gear.gameObject.SetActive(true);
            float extension=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.1f,.55f,t));
            gear.localPosition=Vector3.up*(1-extension)*.92f;
            gear.localScale=new Vector3(1,.15f+.85f*extension,1);
            plume.gameObject.SetActive(t<.95f);
            float burn=Mathf.Min(1,7*(1-t)*(1-t)+.25f);
            plume.localScale=new Vector3(.63f*burn,(2.3f+.10f*Mathf.Sin(Age*9))*burn,.63f*burn);
            plume.localPosition=new Vector3(0,.47f-plume.localScale.y*.5f,0);
            ship.localPosition=new(0,7*(1-t)*(1-t),0);
            ship.localRotation=Quaternion.Euler(-7*(1-t),-24+24*t,3*Mathf.Sin(t*6)*(1-t));
            shot.transform.localPosition=new(-7.6f+1.7f*t,4.7f+5.6f*(1-t),-15.4f);
            shot.transform.LookAt(ship.position+Vector3.up*(1.45f+1.15f*t));
        }

        void Fly(bool won,float seconds)
        {
            gear.gameObject.SetActive(false);
            plume.gameObject.SetActive(false);
            float u=Mathf.Clamp01((seconds-Launch)/(Approach-Cut-Launch));
            float ramp=Mathf.SmoothStep(0,1,(seconds-Launch)/.52f);
            float charge=Mathf.SmoothStep(0,1,seconds/Launch);
            float boost=ramp*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.84f,1,u)));
            float loss=won?0:Mathf.SmoothStep(0,1,seconds/3);
            float roll=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.2f,6.7f,seconds));
            float drift=Mathf.Max(0,seconds-6.7f);
            float tumble=loss*(1-Mathf.SmoothStep(0,1,drift/3));
            Vector3 rough=Turbulence(seconds*.38f,37)*tumble;
            float travel=650*(u-Mathf.Sin(u*2*Mathf.PI)*.11f);
            Vector3 track=new Vector3(0,0,-travel);
            Vector3 center=track+new Vector3(3.3f*roll,1.4f*roll,0)*loss+rough*.58f;
            // Rotate about the fuselage, not the base of the landing struts.
            Vector3 pivot=Vector3.up*1.41f;
            ship.localRotation=won?Quaternion.identity:Quaternion.Euler(
                27*rough.y+loss*19,42*rough.x-38*roll,
                535*roll+rough.z*43+Mathf.Min(drift,12)*5);
            ship.localPosition=center-ship.localRotation*pivot;
            for(int i=0;i<2;i++)
            {
                float power=.12f*charge*(1-ramp)+boost*(won?1:Mathf.Lerp(.88f,.44f,roll));
                var jet=exhaust[i];
                jet.gameObject.SetActive(power>.01f);
                float length=4.1f*power;
                jet.localScale=new(.55f,length,.55f);
                jet.localPosition=new(i==0?-1.62f:1.62f,1.42f,3.36f+length*.5f);
            }
            Vector3 back=new(4.7f*(1-.38f*charge-.62f*ramp)+1.35f,2.15f,12.4f+boost*2.6f+loss*Mathf.Min(drift,10));
            shot.transform.localPosition=track+back;
            shot.transform.LookAt(stage.TransformPoint(track+(center-track)*.57f+Vector3.up*.54f));
            shot.fieldOfView=46+boost*17;
            dome.localPosition=shot.transform.localPosition;
            sky.SetFloat("_Ending",2);
            sky.SetFloat("_Warp",boost);
            sky.SetFloat("_Approach",won?u:-u);
        }

        void OnDestroy()
        {
            if(driver)driver.enabled=true;
            Restore();
            if(screen)Destroy(screen.gameObject);
            if(film){if(shot)shot.targetTexture=null;film.Release();Destroy(film);}
            if(stage)Destroy(stage.gameObject);
            if(sweep)Destroy(sweep);
            if(sky)Destroy(sky);
            foreach(var mesh in shells)Destroy(mesh);
            foreach(var m in paints.Values)Destroy(m);
        }
    }
}
