using UnityEngine;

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
        void BuildRush()
        {
            rush=gameObject.AddComponent<AudioSource>();
            rush.playOnAwake=false;
            const int rate=24000;
            var data=new float[rate*3];
            var noise=new System.Random(451);
            float low=0,phase=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=(float)i/rate;
                low+=.24f*((float)noise.NextDouble()*2-1-low);
                float u=Mathf.Repeat(t,.8f)/.8f;
                phase+=(75+440*u*u)*Mathf.PI*2/rate;
                float envelope=Mathf.Sin(u*Mathf.PI);
                data[i]=(.52f*low+.065f*Mathf.Sin(phase))*envelope*envelope*Mathf.Clamp01((3-t)*2);
            }
            sweep=AudioClip.Create("Drive pulses",data.Length,1,rate,false);
            sweep.SetData(data,0);
            rush.clip=sweep;
        }
        readonly System.Collections.Generic.Dictionary<string,Material> paints=new();
        PuzzleResult last;
        float start;
        public const float Cut=5f;
        public float Age=>Time.time-start;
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

        void Build()
        {
            stage=new GameObject("Approach").transform;
            stage.SetParent(transform,false);
            stage.position=new(500,0,0);
            BuildRush();
            shot=new GameObject("Mission camera").AddComponent<Camera>();
            shot.transform.SetParent(stage,false);
            shot.farClipPlane=110;
            var dome=Piece(stage,PrimitiveType.Cube,Vector3.zero,Vector3.one*100,"000000");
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

        }
        public void Tick(PuzzleResult result,Camera view)
        {
            if(last!=result)
            {
                last=result; start=Time.time;
                if(shot){rush.Stop();stage.gameObject.SetActive(false);view.enabled=true;}
                if(driver){driver.enabled=true; driver=null;}
            }
            Impact=Vector3.zero;
            if(result==PuzzleResult.None)return;
            bool won=result==PuzzleResult.Won;
            if(!driver)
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
            if(view.enabled) rush.Play();
            player=view;
            view.enabled=false;
            stage.gameObject.SetActive(true);
            float t=Mathf.Clamp01((Age-Cut)/6.6f);
            float boost=Mathf.SmoothStep(0,1,(Age-Cut)/.48f)*Mathf.SmoothStep(0,1,(Cut+2.7f-Age)/1.25f);
            sky.SetFloat("_Warp",boost);
            shot.fieldOfView=42+boost*19;
            sky.SetFloat("_Ending",1);
            sky.SetFloat("_Approach",won?t:1-t);
            gear.gameObject.SetActive(won);
            float extension=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.1f,.55f,t));
            gear.localPosition=Vector3.up*(1-extension)*.92f;
            gear.localScale=new Vector3(1,.15f+.85f*extension,1);
            plume.gameObject.SetActive(won?t<.95f:t<.82f);
            float burn=won?Mathf.Min(1,7*(1-t)*(1-t)+.25f):Mathf.Clamp01((.83f-t)*4);
            plume.localScale=new Vector3(.63f*burn,(2.3f+.18f*Mathf.Sin(Time.time*55))*burn,.63f*burn);
            plume.localPosition=new Vector3(0,.47f-plume.localScale.y*.5f,0);
            if(won)
            {
                ship.localPosition=new(0,7*(1-t)*(1-t),0);
                ship.localRotation=Quaternion.Euler(-7*(1-t),-24+24*t,3*Mathf.Sin(t*6)*(1-t));
                shot.transform.localPosition=new(-7.6f+1.7f*t,3.2f+6*(1-t),-10.2f);
                shot.transform.LookAt(ship.position+Vector3.up*1.28f);
            }
            else
            {
                float lift=Mathf.SmoothStep(0,1,t);
                ship.localPosition=new(4*lift,1.8f+lift*5,12*lift);
                ship.localRotation=Quaternion.Euler(9+17*lift,152+24*lift,12*Mathf.Sin(t*5)*(1-t));
                shot.transform.localPosition=new(-5,3.1f,-10);
                shot.transform.LookAt(ship.position+Vector3.up*.95f);
            }
            ship.localScale=Vector3.one;
        }
        void OnDestroy()
        {
            if(driver)driver.enabled=true;
            if(player)player.enabled=true;
            if(stage)Destroy(stage.gameObject);
            if(sweep)Destroy(sweep);
            if(sky)Destroy(sky);
            foreach(var mesh in shells)Destroy(mesh);
            foreach(var m in paints.Values)Destroy(m);
        }
    }
}
