using UnityEngine;
using UnityEngine.InputSystem;

namespace Semicolon.Games.Puzzle
{
    public sealed class BridgeDoor : MonoBehaviour
    {
        readonly Transform[] leaves=new Transform[2];
        readonly System.Collections.Generic.Dictionary<string,Material> paints=new();
        bool requested;
        float travel, dwell;
        public const float CloseDelay=3f;
        public bool IsOpen => travel>=1;
        public bool IsClosed => travel<=0;
        public string Prompt {get;private set;}
        public const float Plane=48;
        void Panel(Transform parent, Vector3 p, Vector3 size, string color, bool solid=false, float roll=0)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(parent,false);
            go.transform.localPosition=p;
            go.transform.localScale=size;
            go.transform.localRotation=Quaternion.Euler(0,0,roll);
            go.GetComponent<BoxCollider>().enabled=solid;
            if(!paints.TryGetValue(color,out var mat))
            {
                ColorUtility.TryParseHtmlString("#"+color,out var c);
                mat=new Material(Resources.Load<Shader>("TransitHull"));
                mat.SetVector("_GearTint",QualitySettings.activeColorSpace==ColorSpace.Linear?c.linear:c);
                paints[color]=mat;
            }
            go.GetComponent<Renderer>().sharedMaterial=mat;
        }
        void Awake()
        {
            const string ink="162838", edge="516679", white="777E80", amber="FFA33F";
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                // Solid door pocket spans all the way from jamb to bridge sidewall.
                Panel(transform,new(3.69f*s,1.31f,Plane),new(3.66f,4.54f,.43f),white,true);
                Panel(transform,new(2.03f*s,1.31f,Plane),new(.14f,4.54f,.49f),edge);
                var t=leaves[i]=new GameObject("Pressure leaf").transform;
                t.SetParent(transform,false);
                Panel(t,Vector3.zero,new(1.5f,3.32f,.16f),ink,true);
                foreach(int face in new[]{-1,1})
                {
                    Panel(t,new(.03f*s,0,.09f*face),new(1.32f,3.17f,.04f),white);
                    Panel(t,new(0,.24f,.13f*face),new(1.45f,.53f,.045f),edge);
                    Panel(t,new(-.63f*s,0,.14f*face),new(.047f,3.16f,.04f),amber);
                    Panel(t,new(-.37f*s,.24f,.161f*face),new(.16f,.29f,.04f),ink);
                    Panel(t,new(-.37f*s,.28f,.19f*face),new(.105f,.045f,.02f),"54EFE6");
                    for(int k=0;k<6;k++)
                        Panel(t,new(-.45f+.18f*k,-1.16f,.13f*face),new(.081f,.24f,.03f),edge,roll:-s*30);
                }
                Panel(transform,new(1.72f*s,.76f,Plane),new(.44f,3.5f,.49f),ink,true);
                Panel(transform,new(1.62f*s,.76f,Plane),new(.06f,2.84f,.5f),"86F8F2");
            }
            Panel(transform,new(0,2.97f,Plane),new(3.9f,1.3f,.52f),ink,true);
            Panel(transform,new(0,2.43f,Plane),new(2.6f,.07f,.54f),"86F8F2");
            Place();
        }
        void Place()
        {
            for(int i=0;i<2;i++)
                leaves[i].localPosition=new((i*2-1)*(.75f+1.56f*Mathf.SmoothStep(0,1,travel)),.72f,Plane);
        }
        public void Tick(Vector3 player,bool enabledInput)
        {
            float dz=Mathf.Abs(player.z-Plane);
            bool near=dz<2.8f && Mathf.Abs(player.x)<2.6f;
            bool blocked=dz<.96f && Mathf.Abs(player.x)<2.15f;
            if(near && enabledInput && Keyboard.current?.eKey.wasPressedThisFrame==true)
                requested=!requested;
            if(blocked && travel>0) requested=true;
            if(!IsOpen || blocked || !requested) dwell=0;
            else if((dwell+=Time.deltaTime)>=CloseDelay) requested=false;
            travel=Mathf.MoveTowards(travel,requested?1:0,Time.deltaTime*1.55f);
            Place();
            Prompt=!near?null:blocked&&requested?"문 앞에서 물러나세요":requested?"E   조종실 문 닫기":"E   조종실 문 열기";
        }
        void OnDestroy(){foreach(var m in paints.Values) Destroy(m);}
    }
}
