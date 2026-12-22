using System.Collections.Generic;
using UnityEngine;

namespace Semicolon.Games.Puzzle
{
    // Host-only decoration. Detached tools collide with the deck, never with a player.
    public sealed class DeckEquipment : MonoBehaviour
    {
        const string White="EEF2F4", Trim="243245", Seal="101E30", Gold="F29A36", Blue="5BDAD3";
        readonly Dictionary<string,Material> paints=new();
        readonly List<Transform> hangers=new();
        readonly List<(Rigidbody body,Vector3 home)> loose=new();
        float impact=-100;
        public bool Dropped => loose.Count>0 && loose.TrueForAll(t=>t.body.position.y<-.7f && t.body.position.y> -1);
        public bool OnShelf => loose.Count==2 && loose.TrueForAll(t=>Mathf.Abs(t.body.position.y-.505f)<.01f);
        public bool Swinging => hangers.Count>0 && Quaternion.Angle(hangers[0].localRotation,Quaternion.identity)>.3f;

        Transform Node(Transform parent,string id,Vector3 p)
        {
            var t=new GameObject(id).transform;
            t.SetParent(parent,false);
            t.localPosition=p;
            return t;
        }

        void Part(Transform root,Vector3 pos,Vector3 scale,string hex,float angle=0,bool oval=false)
        {
            var go=GameObject.CreatePrimitive(oval?PrimitiveType.Sphere:PrimitiveType.Cube);
            go.transform.SetParent(root,false);
            go.transform.localPosition=pos;
            go.transform.localRotation=Quaternion.Euler(0,0,angle);
            go.transform.localScale=scale;
            go.GetComponent<Collider>().enabled=false;
            if(!paints.TryGetValue(hex,out var mat))
            {
                ColorUtility.TryParseHtmlString("#"+hex,out var color);
                mat=new Material(Resources.Load<Shader>("TransitHull"));
                mat.SetVector("_GearTint",QualitySettings.activeColorSpace==ColorSpace.Linear?color.linear:color);
                paints.Add(hex,mat);
            }
            go.GetComponent<Renderer>().sharedMaterial=mat;
        }

        void Helmet(Transform parent)
        {
            var t=Node(parent,"EVA helmet",new(0,-.29f,0));
            Part(t,Vector3.zero,new(.47f,.47f,.46f),White,0,true);
            Part(t,new(0,-.015f,-.104f),new(.446f,.365f,.34f),Seal,0,true);
            Part(t,new(0,-.015f,-.14f),new(.416f,.315f,.31f),"B75B13",0,true);
            Part(t,new(0,.025f,-.154f),new(.397f,.23f,.292f),"E69826",0,true);
            Part(t,new(-.058f,.066f,-.292f),new(.128f,.023f,.012f),"FFDAC1",10);
            Part(t,new(.064f,.073f,-.285f),new(.039f,.02f,.01f),White,-5);
            Part(t,new(0,-.21f,0),new(.36f,.07f,.33f),Trim);
            foreach(int s in new[]{-1,1})
            {
                Part(t,new(s*.23f,0,0),new(.059f,.18f,.16f),Trim);
                Part(t,new(s*.26f,0,0),new(.03f,.11f,.12f),White);
            }
        }

        void Suit(Transform t)
        {
            Part(t,new(0,-.55f,.12f),new(.52f,.65f,.27f),Trim);
            Part(t,new(0,-.51f,0),new(.53f,.76f,.38f),White,0,true);
            Part(t,new(0,-.185f,0),new(.32f,.085f,.32f),Seal);
            Part(t,new(0,-.226f,0),new(.37f,.056f,.33f),Gold);
            Part(t,new(0,-.47f,-.181f),new(.32f,.27f,.095f),Trim);
            Part(t,new(0,-.44f,-.234f),new(.24f,.078f,.015f),Blue);
            for(int i=0;i<3;i++) Part(t,new(-.09f+i*.09f,-.535f,-.237f),new(.052f,.033f,.018f),i==2?Gold:White);
            Part(t,new(0,-.78f,0),new(.46f,.10f,.32f),Trim);
            Part(t,new(0,-.78f,-.17f),new(.117f,.085f,.04f),Gold);
            foreach(int s in new[]{-1,1})
            {
                Part(t,new(.3f*s,-.35f,0),new(.21f,.225f,.25f),White,0,true);
                Part(t,new(.328f*s,-.45f,0),new(.19f,.065f,.22f),Gold,s*9);
                Part(t,new(.353f*s,-.615f,0),new(.18f,.35f,.2f),White,s*9,true);
                Part(t,new(.375f*s,-.75f,0),new(.161f,.068f,.19f),Trim);
                Part(t,new(.368f*s,-.9f,-.02f),new(.17f,.32f,.21f),White,-s*5,true);
                Part(t,new(.351f*s,-1.052f,-.02f),new(.15f,.075f,.17f),Gold);
                Part(t,new(.34f*s,-1.15f,-.03f),new(.148f,.196f,.17f),Trim,0,true);
                float x=.137f*s;
                Part(t,new(x,-1.04f,0),new(.267f,.55f,.32f),White,0,true);
                Part(t,new(x,-1.26f,0),new(.234f,.11f,.28f),Trim);
                Part(t,new(x,-1.465f,0),new(.224f,.398f,.26f),White,0,true);
                Part(t,new(x,-1.595f,0),new(.21f,.055f,.24f),Gold);
                Part(t,new(x,-1.72f,-.05f),new(.219f,.177f,.357f),Trim);
            }
        }

        void Rack(int side,float z)
        {
            var root=Node(transform,"EVA locker",new(side*2.29f,1.46f,z));
            root.localRotation=Quaternion.Euler(0,side*90,0);
            Part(root,new(0,-.945f,.21f),new(1.83f,2.38f,.12f),Seal);
            Part(root,new(0,.072f,0),new(1.85f,.091f,.39f),Trim);
            Part(root,new(0,.016f,-.15f),new(1.66f,.024f,.048f),Blue);
            foreach(float x in new[]{-.34f,.48f})
            {
                Part(root,new(x,-.05f,0),new(.044f,.164f,.045f),Gold);
                var pivot=Node(root,"Hanger",new(x,-.087f,0));
                hangers.Add(pivot);
                if(x<0) Suit(pivot); else Helmet(pivot);
            }
            Part(root,new(.52f,-1.028f,-.13f),new(.66f,.085f,.66f),Trim);
            Part(root,new(.52f,-1.028f,-.462f),new(.64f,.034f,.012f),Gold);
            var tool=Node(transform,"Loose spanner",new(side*1.925f,.505f,z-side*.52f));
            Wrench(tool);
            var collider=tool.gameObject.AddComponent<BoxCollider>();
            collider.size=new(.124f,.059f,.402f);
            var body=tool.gameObject.AddComponent<Rigidbody>();
            body.isKinematic=true;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            body.angularDamping=.5f;
            loose.Add((body,body.position));
        }

        void Wrench(Transform t)
        {
            Part(t,Vector3.zero,new(.052f,.05f,.306f),"A6BBC7");
            Part(t,new(0,0,-.054f),new(.064f,.057f,.17f),Gold);
            Part(t,new(0,0,.118f),new(.125f,.05f,.055f),"AFBFCD");
            foreach(float x in new[]{-.045f,.045f}) Part(t,new(x,0,.162f),new(.035f,.05f,.072f),"AFBFCD");
        }

        void Awake()
        {
            Rack(1,3.75f);
            Rack(-1,12.06f);
            foreach(int s in new[]{-1,1})
            {
                var t=Node(transform,"Service kit",new(s*1.37f,-.875f,s<0?22:7));
                t.localRotation=Quaternion.Euler(0,32*s,0);
                Wrench(t);
                Part(t,new(.16f,0,.085f),new(.065f,.066f,.19f),Trim);
                Part(t,new(.16f,0,-.087f),new(.019f,.018f,.185f),White);
                Part(t,new(.16f,0,.16f),new(.068f,.069f,.04f),Gold);
            }
        }

        public void Strike(CharacterController player)
        {
            impact=Time.time;
            foreach(var item in loose)
            {
                var body=item.body;
                Physics.IgnoreCollision(body.GetComponent<Collider>(),player);
                body.isKinematic=true;
                body.position=item.home;
                body.rotation=Quaternion.identity;
                body.isKinematic=false;
                body.linearVelocity=new(-Mathf.Sign(item.home.x)*.93f,.58f,.38f);
                body.angularVelocity=new(5.6f,2.2f,3.7f);
                body.WakeUp();
            }
        }

        void Update()
        {
            float t=Time.time-impact;
            if(t>5) return;
            for(int i=0;i<hangers.Count;i++)
            {
                float a=(i%2==0?9:17)*Mathf.Exp(-1.34f*t)*Mathf.Sin((i%2==0?5.2f:7.4f)*t);
                hangers[i].localRotation=Quaternion.Euler(a*.29f,0,a);
            }
        }

        void OnDestroy(){foreach(var mat in paints.Values) Destroy(mat);}
    }
}
