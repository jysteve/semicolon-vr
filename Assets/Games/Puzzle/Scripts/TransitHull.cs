using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Semicolon.Games.Puzzle
{
    // Assemble one vertex-coloured mesh. The four collision bounds stay independent of trim.
    public sealed class TransitHull : MonoBehaviour
    {
        const string Void="0A1521", Iron="36475B", Silver="79868C", Pearl="B5B6AC", Teal="38E4EE", Amber="FF9D38";
        readonly List<Vector3> vertices=new(), normals=new();
        readonly List<Color> colors=new();
        readonly List<int> triangles=new();
        readonly Dictionary<string,Color> swatches=new();
        Mesh hull;
        Material metal, orbit, instrumentText;
        Vector3[][] points, axes;
        int[][] faces;
        public const float Width = 1.25f;
        public const float DeckSurfaceY = -.92f;
        public static float Bay(int i)=>4+12*i;
        public static int Side(int i)=>i%2==0?-1:1;
        public static Vector3 Leak(int i)=>i==4?new(3.8f,.65f,Bay(4)):new(Side(i)*1.75f,1.32f,Bay(i));

        float bridgeShift;
        void Part(Vector3 p,Vector3 size,string hex,float roll=0,float glow=0,int shape=0,float pitch=0,float yaw=0)
        {
            p.z+=bridgeShift;
            if(!swatches.TryGetValue(hex,out var c))
            {
                ColorUtility.TryParseHtmlString("#"+hex,out c);
                swatches[hex]=c=QualitySettings.activeColorSpace==ColorSpace.Linear ? c.linear : c;
            }
            c.a=glow;
            var q=Quaternion.Euler(pitch,yaw,roll);
            // Fixed warm overhead banks and cyan cove lights, baked once per vertex.
            float lampZ=Mathf.Round((p.z-1)/4)*4+1;
            var key=new Vector3(0,3.18f,lampZ);
            var edge=new Vector3((p.x>=0?1:-1)*1.72f,.12f,lampZ);
            int start=vertices.Count;
            foreach(int k in faces[shape]) triangles.Add(start+k);
            for(int k=0;k<points[shape].Length;k++)
            {
                vertices.Add(p+q*Vector3.Scale(points[shape][k],size));
                normals.Add(q*axes[shape][k]);
                if(glow>.1f){colors.Add(c);continue;}
                Vector3 point=vertices[^1], normal=normals[^1];
                float LightAt(Vector3 lamp)
                {
                    var delta=lamp-point;
                    return Mathf.Max(0,Vector3.Dot(normal,delta.normalized))/(1+.15f*delta.sqrMagnitude);
                }
                float warm=LightAt(key),cool=LightAt(edge);
                colors.Add(c*new Color(.105f+warm*1.55f+cool*.04f,.135f+warm*1.02f+cool*.47f,.18f+warm*.62f+cool*.58f));
            }
        }

        void Barrier(string id,Vector3 p,Vector3 size)
        {
            var go=new GameObject(id);
            go.transform.SetParent(transform,false);
            go.transform.localPosition=p+Vector3.forward*bridgeShift;
            go.AddComponent<BoxCollider>().size=size;
        }

        void Ring(float z,float radius,float thickness,float depth,string color,float glow=0,bool windows=false)
        {
            for(int i=-5;i<=5;i++)
            {
                if(windows && Mathf.Abs(i)==4) continue;
                float angle=i*22.5f;
                Vector3 radial=Quaternion.Euler(0,0,angle)*Vector3.up;
                Part(new Vector3(0,.65f,z)+radial*radius,new(.40f*radius,thickness,depth),color,angle,glow);
            }
        }

        void Awake()
        {
            points=new Vector3[2][]; axes=new Vector3[2][]; faces=new int[2][];
            for(int i=0;i<2;i++)
            {
                var source=GameObject.CreatePrimitive(i==0?PrimitiveType.Cube:PrimitiveType.Cylinder);
                source.SetActive(false);
                var mesh=source.GetComponent<MeshFilter>().sharedMesh;
                points[i]=mesh.vertices; axes[i]=mesh.normals; faces[i]=mesh.triangles;
                Destroy(source);
            }
            Barrier("Deck",new(0,DeckSurfaceY-.1f,23),new(5,.2f,52));
            Barrier("Hull",new(0,3.6f,23),new(5,.2f,52));
            foreach(int s in new[]{-1,1})
            {
                Barrier("Hull",new(1.69f*s,1,23),new(.14f,5,50));
                if(s>0) continue;
                Barrier("Hull",new(0,1,15+17.1f*s),new(5,5,.2f));
                Hatch(15+17.4f*s,s);
            }
            bridgeShift=BridgeDoor.Plane-32;
            Bridge();
            bridgeShift=0;
            LifeSupport(false);
            Space();
            Part(new(0,-.99f,23),new(5.4f,.12f,52),Void);
            for(int k=-1;k<24;k++) Segment(k);
            for(int k=0;k<4;k++) Equipment(k);
            hull=new Mesh {name="Kepler transit module",indexFormat=IndexFormat.UInt32};
            hull.SetVertices(vertices); hull.SetNormals(normals); hull.SetColors(colors); hull.SetTriangles(triangles,0);
            vertices.Clear(); normals.Clear(); colors.Clear(); triangles.Clear();
            vertices.TrimExcess(); normals.TrimExcess(); colors.TrimExcess(); triangles.TrimExcess();
            metal=new Material(Resources.Load<Shader>("TransitHull"));
            gameObject.AddComponent<MeshFilter>().sharedMesh=hull;
            gameObject.AddComponent<MeshRenderer>().sharedMaterial=metal;
        }

        void Segment(int k)
        {
            float z=k*2+1;
            bool port=k>=0 && (k%4==0 || k%4==3 || k==5 || k==10 || k==13);
            Ring(z,2.98f,.14f,2.01f,Void,windows:port);
            Ring(z,2.85f,.10f,1.95f,Pearl,windows:port);
            Ring(z-1,2.72f,.21f,.16f,Iron);
            if(k%4==0)
            {
                Ring(z-1,2.56f,.2f,.32f,Pearl);
                Ring(z-1,2.44f,.06f,.10f,Silver);
                Ring(z-1,2.4f,.035f,.038f,Teal,.6f);
            }
            Part(new(0,-.94f,z),new(1.88f,.04f,1.965f),"657078");
            Part(new(0,3.26f,z),new(.86f,.15f,1.85f),Void);
            Part(new(0,3.16f,z),new(.55f,.04f,1.5f),"FFE1AD",0,1);
            foreach(int s in new[]{-1,1})
            {
                Part(new(s*1.52f,-.94f,z),new(1.08f,.045f,1.965f),Pearl);
                Part(new(s*1.065f,-.904f,z),new(.055f,.018f,1.89f),Teal,0,.6f);
                Part(new(s*.78f,-.913f,z),new(.035f,.015f,1.94f),Void);
                if(k%4==0)Part(new(s*.148f,-.91f,z),new(.34f,.015f,.055f),Pearl,yaw:s*31);
                if(!port)for(int j=0;j<10;j++)
                    Part(new(s*1.37f,-.91f,z-.86f+j*.19f),new(.31f,.018f,.065f),Void);
                if(!port)foreach(float y in new[]{1.95f,2.16f})
                {
                    Part(new(s*(y>2?1.83f:2.01f),y,z),new(.16f,1.01f,.16f),y>2?Amber:Iron,0,0,1,90);
                    Part(new(s*(y>2?1.83f:2.01f),y,z-.75f),new(.21f,.06f,.21f),Void,0,0,1,90);
                }
                Part(new(s*1.36f,2.72f,z),new(.32f,.17f,1.82f),Void,-s*34);
                Part(new(s*1.31f,2.63f,z),new(.16f,.04f,1.52f),"CEFBFF",-s*34,1);
                if(port)
                {
                    foreach(int edge in new[]{-1,1})
                    {
                        Part(new(s*2.58f,.65f+edge*.60f,z),new(.52f,.24f,2),Pearl);
                        Part(new(s*2.53f,.65f+edge*.475f,z),new(.45f,.055f,2),Void);
                        Part(new(s*2.6f,.65f,z+edge*.95f),new(.45f,1.22f,.10f),Iron);
                    }
                    Part(new(s*2.28f,-.52f,z),new(.45f,.91f,2),Silver);
                    continue;
                }
                Part(new(s*2.42f,.4f,z),new(.28f,2.52f,1.9f),Iron);
                Part(new(s*2.23f,.5f,z),new(.12f,1.84f,1.68f),Void);
                for(int j=0;j<5;j++)
                    Part(new(s*2.14f,.1f+j*.155f,z),new(.085f,.082f,1.44f),Silver);
                Part(new(s*2.06f,-.48f,z),new(.1f,.08f,1.7f),Amber,0,1);

            }
        }

        void Crate(float x,float z,float width)
        {
            Part(new(x,-.48f,z),new(.66f,.86f,width),"B46428");
            foreach(int s in new[]{-1,1})
            {
                Part(new(x,-.48f,z+s*width*.36f),new(.71f,.92f,.075f),Void);
                Part(new(x,-.48f+s*.33f,z),new(.7f,.06f,width+.02f),Amber);
            }
            Part(new(x,-.48f,z),new(.715f,.21f,.32f),Pearl);
        }

        readonly List<(TextMesh label,int index)> plates=new();
        public void HideClues()
        {
            foreach(var plate in plates) plate.label.gameObject.SetActive(false);
            Signal(-1,0);
        }

        public void RefreshCodes()
        {
            var manager=GetComponentInParent<PuzzleManager>();
            foreach(var plate in plates)plate.label.text=manager.SectorCode(plate.index);
        }

        public static bool Inset(int i)=>i==0 || i==3;
        public static Vector3 PanelPoint(int i)=>i==4?new(1.31f*Width,.47f,BridgeDoor.Plane+5.62f):
            new(Side(i)*Width*(Inset(i)?1.49f:1.28f),.65f,Bay(i));

        void Code(int index,Vector3 position,int face)
        {
            var t=new GameObject("Section code").AddComponent<TextMesh>();
            t.transform.SetParent(transform,false);
            t.transform.localPosition=position;
            t.transform.localRotation=Quaternion.Euler(0,face>0?180:0,0);
            t.anchor=TextAnchor.MiddleCenter;
            t.fontSize=64;
            t.characterSize=.039f;
            t.color=PuzzleStyle.Cream;
            plates.Add((t,index));
            t.text=GetComponentInParent<PuzzleManager>().SectorCode(index);
            t.GetComponent<MeshRenderer>().sharedMaterial=instrumentText;
        }

        void Equipment(int i)
        {
            int s=Side(i);
            float z=Bay(i), x=s*1.94f;
            if(Inset(i))
            {
                Part(new(s*1.72f,.45f,z),new(.25f,2.7f,2.35f),Iron);
                Part(new(s*1.58f,.65f,z),new(.06f,1.58f,1.86f),Void);
                foreach(int edge in new[]{-1,1})
                {
                    Part(new(s*1.54f,.65f+edge*.78f,z),new(.04f,.04f,1.86f),Silver);
                    Code(i,new(s*1.51f,1.23f,z+edge*.55f),edge);
                    plates[plates.Count-1].label.transform.localRotation=Quaternion.Euler(0,s*90,0);
                }
                for(int j=0;j<4;j++)
                {
                    float pin=z+(j-1.5f)*.37f;
                    Part(new(s*1.54f,.56f,pin),new(.05f,.92f,.19f),Iron);
                    Part(new(s*1.52f,.55f,pin),new(.03f,.65f,.045f),j%2==0?Amber:Silver);
                    foreach(int end in new[]{-1,1})
                        Part(new(s*1.52f,.55f+end*.35f,pin),new(.04f,.1f,.14f),Teal,0,.45f);
                }
                return;
            }
            Part(new(x,.47f,z),new(.52f,2.73f,2.25f),Void);
            Part(new(s*1.65f,.47f,z),new(.10f,2.52f,2.06f),Silver);
            Part(new(s*1.58f,.64f,z),new(.07f,1.77f,1.87f),Iron);
            Part(new(s*1.53f,1.59f,z),new(.06f,.12f,1.82f),Teal,0,.6f);
            foreach(int face in new[]{-1,1})
            {
                float front=z+face*1.16f;
                Part(new(x,.44f,front),new(.71f,2.72f,.09f),Iron);
                Part(new(x,1.19f,front+face*.06f),new(.69f,.69f,.06f),Void);
                Part(new(x,1.66f,front+face*.06f),new(.65f,.12f,.06f),Teal,0,.6f);
                for(int j=0;j<6;j++)
                    Part(new(x,.51f-j*.18f,front+face*.07f),new(.49f,.07f,.04f),j%2==0?Amber:Void);
                Code(i,new(x,1.19f,front+face*.105f),face);
            }
            for(int j=-1;j<=1;j++)
            {
                float zz=z+j*.52f;
                if(i==0 || i==2)
                {
                    Part(new(s*1.54f,.45f,zz),new(.32f,.56f,.32f),i==0?Pearl:"D87430",0,0,1);
                    foreach(float y in new[]{.02f,.81f,1.02f})
                        Part(new(s*1.54f,y,zz),new(.344f,.04f,.344f),y>1?Teal:Void,0,0,1);
                    Part(new(s*1.54f,1.16f,zz),new(.11f,.10f,.11f),Amber,0,0,1);
                }
                else
                {
                    Part(new(s*1.48f,.54f,zz),new(.19f,1.54f,.48f),Void);
                    for(int row=0;row<8;row++)
                    {
                        Part(new(s*1.37f,row*.17f,zz),new(.05f,.115f,.42f),Iron);
                        Part(new(s*1.33f,row*.17f,zz-.09f),new(.05f,.044f,.13f),i==1?Teal:Amber,0,1);
                    }
                }
            }
            Barrier("Rack",new(s*1.61f,.48f,z),new(.63f,2.84f,2.55f));
            if(i==2 || i==3) Crate(-s*1.99f,z+.45f,.84f);
        }

        void Bridge()
        {
            // Flared command cabin. The centre aisle extends to the forward rail.
            Barrier("Deck",new(0,DeckSurfaceY-.1f,37),new(9,.2f,10));
            Barrier("Hull",new(0,1,41.15f),new(9,6,.2f));
            Barrier("Hull",new(0,3.6f,37),new(9,.2f,10));
            Part(new(0,-1,37),new(9,.14f,10),Void);
            Part(new(0,3.58f,37),new(9,.18f,10),Pearl);
            Ring(32,2.57f,.45f,.38f,Silver);
            for(int j=-4;j<=4;j++)
                for(int k=0;k<5;k++)
                    Part(new(j,-.951f,33+2*k),new(.98f,.06f,1.98f),j==0?Silver:Pearl);
            Part(new(0,-.5f,41.85f),new(9,.9f,.32f),Pearl);
            Part(new(0,-.06f,41.61f),new(9,.1f,.28f),Void);
            Part(new(0,3.22f,41.83f),new(9,.62f,.34f),Silver);
            Part(new(0,2.9f,41.62f),new(9,.08f,.25f),Void);
            foreach(int s in new[]{-1,1})
            {
                Barrier("Hull",new(4.22f*s,1,37),new(.18f,5,10));
                Barrier("Hull",new(3*s,1,32),new(3,5,.24f));
                Part(new(3.31f*s,1.28f,32.1f),new(2.4f,4.55f,.3f),Pearl);
                Part(new(4.37f*s,-.39f,37),new(.24f,1.12f,10),Silver);
                Part(new(4.37f*s,3.08f,37),new(.24f,.94f,10),Pearl);
                Part(new(4.23f*s,.22f,37),new(.26f,.09f,10),Void);
                for(int j=0;j<=4;j++)
                {
                    Part(new(4.29f*s,1.34f,32.3f+j*2.36f),new(.33f,4.3f,.18f),Iron);
                    Part(new(4.09f*s,1.34f,32.3f+j*2.36f),new(.08f,4.3f,.08f),Pearl);
                }
                Part(new(2.46f*s,1.4f,41.7f),new(.17f,3.5f,.22f),Iron,-s*14);
                Part(new(2.46f*s,1.4f,41.56f),new(.08f,3.5f,.08f),Pearl,-s*14);
                Part(new(1.5f*s,3.32f,35.8f),new(.63f,.3f,7.3f),Iron);
                Part(new(1.5f*s,3.15f,35.8f),new(.31f,.06f,7),"FFE1AD",0,1);
                Part(new(.56f*s,-.91f,35.8f),new(.06f,.015f,7.35f),Teal,0,1);
                // Unpowered seats and display-only avionics. No interaction components.
                float x=1.74f*s;
                Barrier("Seat",new(x,.1f,35.78f),new(1.16f,2.1f,1.36f));
                Part(new(x,-.63f,35.8f),new(.68f,.28f,.68f),Iron,0,0,1);
                Part(new(x,-.23f,35.8f),new(1.06f,.27f,1.07f),Void);
                Part(new(x,.35f,35.35f),new(1.05f,1.28f,.28f),Iron,0,0,0,-9);
                Part(new(x,.35f,35.17f),new(.84f,.98f,.13f),Pearl,0,0,0,-9);
                Part(new(x,1.06f,35.22f),new(.73f,.36f,.34f),Void);
                Part(new(x,.58f,35.05f),new(.46f,.055f,.05f),Teal,0,1);
                foreach(int side in new[]{-1,1})
                    Part(new(x+side*.54f,.04f,35.79f),new(.13f,.22f,.94f),Silver);
                // Rear harness channels, seat rails and illuminated headrest markers.
                foreach(int edge in new[]{-1,1})
                {
                    Part(new(x+edge*.29f,.36f,35.035f),new(.076f,.86f,.06f),Void,edge*8);
                    Part(new(x+edge*.29f,.09f,34.99f),new(.095f,.12f,.05f),Amber);
                    Part(new(x+edge*.38f,-.84f,35.8f),new(.1f,.09f,1.65f),Iron);
                    Part(new(x+edge*.33f,1.06f,35.03f),new(.04f,.22f,.04f),Teal,0,1);
                }
                for(int m=0;m<5;m++)
                    Part(new(x,.16f+m*.06f,35.036f),new(.33f,.028f,.04f),Iron);
                Part(new(x,2.71f,38.91f),new(2.2f,.37f,.27f),Void);
                for(int m=0;m<12;m++)
                    Part(new(x-.94f+m*.17f,2.71f,38.76f),new(.105f,.11f,.044f),m%5==0?Amber:Teal,0,1);
                Barrier("Console",new(2.26f*s,-.18f,37.58f),new(2.93f,1.62f,1.25f));
                Part(new(2.28f*s,-.39f,37.67f),new(2.92f,1.08f,1.06f),Silver);
                Part(new(2.28f*s,.14f,37.62f),new(3.04f,.14f,1.32f),Void);
                for(int panel=0;panel<3;panel++)
                {
                    float px=s*(1.31f+panel*.96f);
                    Part(new(px,.47f,37.84f),new(.92f,.57f,.09f),Iron,0,0,0,15);
                    Part(new(px,.47f,37.77f),new(.84f,.49f,.05f),Void,0,0,0,15);
                    Instrument(px,panel,s);
                    for(int j=0;j<9;j++)
                        Part(new(px-.32f+j*.08f,.226f,37.29f),new(.061f,.03f,.14f),j%3==0?Teal:Pearl,0,1);
                }
                Part(new(s*3.9f,.44f,36),new(.2f,.18f,2.4f),Teal,0,.6f);
            }
        }

        readonly List<TextMesh> systems=new();
        void Instrument(float x,int panel,int side)
        {
            var tilt=Quaternion.Euler(15,0,0);
            Vector3 Pos(float u,float v)=>new Vector3(x,.47f,37.77f)+tilt*new Vector3(u,v,-.033f);
            void Line(float a,float b,float c,float d,string tint,float width=.005f)
            {
                float angle=Mathf.Atan2(d-b,c-a)*Mathf.Rad2Deg;
                Part(Pos((a+c)/2,(b+d)/2),new(Vector2.Distance(new(a,b),new(c,d)),width,.002f),tint,angle,1,0,15);
            }
            TextMesh Read(string value,float u,float v,float height,Color color)
            {
                var t=new GameObject("MFD").AddComponent<TextMesh>();
                t.transform.SetParent(transform,false);
                t.transform.localPosition=Pos(u,v)+Vector3.forward*bridgeShift+tilt*Vector3.back*.006f;
                t.transform.localRotation=tilt;
                if(!instrumentText)
                {
                    instrumentText=new Material(Resources.Load<Shader>("InstrumentText"));
                    instrumentText.mainTexture=t.font.material.mainTexture;
                }
                t.GetComponent<MeshRenderer>().sharedMaterial=instrumentText;
                t.fontSize=64;
                t.characterSize=height*.19f;
                t.anchor=TextAnchor.MiddleCenter;
                t.alignment=TextAlignment.Center;
                t.color=color;
                t.text=value;
                return t;
            }
            Line(-.39f,.145f,.39f,.145f,"41678B");
            Read(panel==0?"PFD    /    ATTITUDE":panel==1?"NAV    /    LUNAR":"SYS    /    ECLSS",0,.191f,.034f,Color.cyan);
            if(panel==0)
            {
                for(int i=-3;i<=3;i++)
                {
                    float w=i==0?.23f:i%2==0?.105f:.053f;
                    Line(-w,i*.043f-.03f,w,i*.043f-.03f,i==0?Teal:Pearl);
                }
                Line(-.12f,-.01f,0,-.052f,Amber,.012f);
                Line(0,-.052f,.12f,-.01f,Amber,.012f);
                Read("VEL\n1.62\nkm/s",-.313f,-.03f,.031f,Color.white);
                Read("ALT\n098\nkm",.313f,-.03f,.031f,Color.white);
            }
            else if(panel==1)
            {
                for(int i=0;i<40;i++)
                {
                    float a=i*Mathf.PI/20,b=(i+1)*Mathf.PI/20;
                    foreach(float radius in new[]{.09f,.19f})
                    {
                        float ry=radius>.1f?.139f:.09f;
                        Line(-.132f+radius*Mathf.Cos(a),-.04f+ry*Mathf.Sin(a),
                            -.132f+radius*Mathf.Cos(b),-.04f+ry*Mathf.Sin(b),radius>.1f?Teal:Silver);
                    }
                }
                Line(-.29f,-.13f,-.21f,-.06f,Amber,.012f);
                Read("LOI\nTRK  07\nAUTO",.23f,-.033f,.038f,Color.white);
            }
            else
            {
                systems.Add(Read("",0,.065f,.037f,Color.white));
                for(int i=0;i<14;i++)
                    Line(-.335f+i*.05f,-.018f,-.301f+i*.05f,-.018f,i<11?Teal:Iron,.024f);
                Read(side<0?"BUS A    28.1 V":"BUS B    28.0 V",0,-.128f,.04f,Color.white);
            }
        }
        public void LifeSupport(bool leak)
        {
            foreach(var t in systems)
            {
                t.text=leak?"CABIN    PRESS LOW":"CABIN    NOMINAL";
                t.color=leak?new Color(1,.55f,.14f):Color.white;
            }
        }

        void Space()
        {
            var sky=GameObject.CreatePrimitive(PrimitiveType.Cube);
            sky.name="Orbit";
            sky.transform.SetParent(transform,false);
            sky.transform.localPosition=new(0,0,18);
            sky.transform.localScale=Vector3.one*260;
            sky.GetComponent<Collider>().enabled=false;
            orbit=new Material(Resources.Load<Shader>("OrbitView"));
            sky.GetComponent<Renderer>().sharedMaterial=orbit;
            // A nearby solar array gives the side windows stronger parallax.
            Part(new(-14,.4f,16),new(1.2f,1.4f,1.5f),Silver,0,1);
            Part(new(-13.35f,.38f,16),new(.23f,1.02f,1.18f),"B67838",0,1);
            Part(new(-13.18f,.38f,16),new(.51f,.13f,.51f),Void,90,1,1);
            Part(new(-13.02f,.38f,16),new(.33f,.05f,.33f),Teal,90,1,1);
            Part(new(-14,1.45f,16),new(.1f,1.14f,.1f),Pearl,0,1);
            Part(new(-14,2.01f,16),new(.18f,.18f,.18f),"FF8130",0,1);
            Part(new(-14,-.53f,16),new(.94f,.22f,.94f),Iron,0,1,1);
            Part(new(-14,.4f,16),new(.2f,.18f,12),Silver,0,1);
            for(int j=-5;j<=5;j++)
                if(j!=0) for(int row=0;row<4;row++)
                    Part(new(-13.96f,row*.48f-.32f,16+j*1.08f),new(.08f,.448f,1.04f),"254389",0,1);
        }

        void Hatch(float z,int s)
        {
            Part(new(0,.65f,z),new(6,6,.2f),Iron);
            for(int j=0;j<4;j++)
                Part(new(0,.68f,z-s*(.15f+.07f*j)),new(4.1f-j*.32f,.04f,4.1f-j*.32f),
                    j==1?Amber:j==2?Void:Silver,0,j==1?1:0,1,90);
            Part(new(0,.7f,z-s*.43f),new(.07f,3.03f,.03f),Void);
            Part(new(0,.7f,z-s*.47f),new(.61f,.075f,.61f),Void,0,0,1,90);
            Part(new(0,.7f,z-s*.57f),new(.31f,.05f,.31f),Teal,0,1,1,90);
        }

        float travel;
        public void Cruise(bool running,bool reset)
        {
            if(running) travel+=Time.deltaTime*1.25f;
            else if(reset) travel=0;
            metal.SetFloat("_Travel",travel);
            orbit.SetFloat("_Travel",travel);
        }
        Mesh glass;
        GameObject fragments;
        void BrokenGlass()
        {
            fragments=new GameObject("Window fragments");
            fragments.transform.SetParent(transform,false);
            var random=new System.Random(374);
            float Sample()=> (float)random.NextDouble();
            foreach(int k in new[]{0,3,5,7,10,13,16,19,23})
            foreach(int side in new[]{-1,1})
            for(int i=0;i<12;i++)
            {
                float r=.026f+.092f*Sample();
                var center=new Vector3(side*(.55f+1.05f*Sample()),-.902f+Sample()*.007f,2*k+1+(Sample()-.5f)*1.68f);
                var turn=Quaternion.Euler(0,Sample()*360,0);
                var a=center+turn*new Vector3(-r,0,-.27f*r);
                var b=center+turn*new Vector3(-.31f*r,r*.12f,.53f*r);
                var c=center+turn*new Vector3(r,0,-.09f*r);
                int start=vertices.Count;
                Vector3 normal=Vector3.Cross(b-a,c-a).normalized;
                Color tint=Color.Lerp(new Color(.065f,.14f,.18f,0),new Color(.39f,.54f,.61f,0),Sample());
                vertices.Add(a);vertices.Add(b);vertices.Add(c);
                for(int j=0;j<3;j++)
                {
                    triangles.Add(start+j);
                    normals.Add(normal);
                    colors.Add(j==1?new Color(.84f,.95f,1,0):tint);
                }
            }
            glass=new Mesh{name="Deck glass"};
            glass.SetVertices(vertices);glass.SetNormals(normals);glass.SetColors(colors);glass.SetTriangles(triangles,0);
            vertices.Clear();normals.Clear();colors.Clear();triangles.Clear();
            fragments.AddComponent<MeshFilter>().sharedMesh=glass;
            fragments.AddComponent<MeshRenderer>().sharedMaterial=metal;
        }

        public void WindowDamage(float stress)
        {
            orbit.SetFloat("_Stress",stress);
            if(stress>0 && !fragments)BrokenGlass();
            if(fragments && fragments.activeSelf!=(stress>0))fragments.SetActive(stress>0);
        }
        public void Power(float value)=>metal.SetFloat("_Power",value);
        public void Signal(int sector,float pulse)
        {
            metal.SetVector("_Leak",sector<0?Vector4.zero:new Vector4(Side(sector)*1.45f*Width,Bay(sector),pulse,0));
        }
        void OnDestroy(){if(glass)Destroy(glass); if(hull) Destroy(hull); if(metal) Destroy(metal); if(orbit) Destroy(orbit); if(instrumentText) Destroy(instrumentText);}
    }
}
