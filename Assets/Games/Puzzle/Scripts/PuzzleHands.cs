using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Hands;

namespace Semicolon.Games.Puzzle
{
    public sealed class PuzzleHands : MonoBehaviour
    {
        static readonly XRHandJointID[] Joints={
            XRHandJointID.Wrist, XRHandJointID.Palm, XRHandJointID.ThumbTip,
            XRHandJointID.IndexProximal, XRHandJointID.IndexTip, XRHandJointID.MiddleTip,
            XRHandJointID.RingTip, XRHandJointID.LittleTip
        };
        readonly List<XRHandSubsystem> systems=new();
        readonly Transform[,] dots=new Transform[2,Joints.Length+2];
        Transform root;
        Material tint;
        XRHandSubsystem active;
        float retry;

        void Awake()
        {
            root=new GameObject("Tracked hands").transform;
            root.SetParent(transform,false);
            tint=new Material(Resources.Load<Material>("QuestPanelBase"));
            tint.SetColor("_BaseColor",PuzzleStyle.Cyan);
            for(int side=0;side<2;side++)
            for(int i=0;i<Joints.Length+2;i++)
            {
                bool grip=i==Joints.Length;
                var part=GameObject.CreatePrimitive(grip?PrimitiveType.Capsule:PrimitiveType.Sphere);
                part.transform.SetParent(root,false);
                part.GetComponent<Collider>().enabled=false;
                var renderer=part.GetComponent<Renderer>();
                renderer.sharedMaterial=tint;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                part.transform.localScale=grip?new Vector3(.037f,.055f,.037f):
                    i>Joints.Length?new Vector3(.058f,.018f,.06f):Vector3.one*(i<2?.021f:.012f);
                part.SetActive(false);
                dots[side,i]=part.transform;
            }
        }

        void OnDisable(){if(root)root.gameObject.SetActive(false);}
        void OnDestroy(){if(root)Destroy(root.gameObject);if(tint)Destroy(tint);}
        public void Draw(bool tracked,Vector3 origin,Quaternion rotation)
        {
            if(!isActiveAndEnabled)return;
            root.gameObject.SetActive(tracked);
            if(!tracked)return;
            if((active==null || !active.running) && Time.unscaledTime>=retry)
            {
                retry=Time.unscaledTime+1;
                SubsystemManager.GetSubsystems(systems);
                active=systems.Find(system=>system.running);
            }
            root.SetPositionAndRotation(rotation*(-origin),rotation);
            for(int side=0;side<2;side++)
            {
                XRHand hand=active!=null && active.running?(side==0?active.leftHand:active.rightHand):default;
                bool hasHand=active!=null && active.running && hand.isTracked;
                for(int i=0;i<Joints.Length;i++)
                {
                    var dot=dots[side,i];
                    Pose pose=default;
                    bool visible=hasHand && hand.GetJoint(Joints[i]).TryGetPose(out pose);
                    dot.gameObject.SetActive(visible);
                    if(visible)dot.localPosition=pose.position;
                }
                var device=InputDevices.GetDeviceAtXRNode(side==0?XRNode.LeftHand:XRNode.RightHand);
                Vector3 p=default;
                Quaternion q=default;
                bool controller=!hasHand && device.isValid &&
                    (device.characteristics & InputDeviceCharacteristics.Controller)!=0 &&
                    device.TryGetFeatureValue(CommonUsages.devicePosition,out p) &&
                    device.TryGetFeatureValue(CommonUsages.deviceRotation,out q);
                for(int i=0;i<2;i++)
                {
                    var piece=dots[side,Joints.Length+i];
                    piece.gameObject.SetActive(controller);
                    if(!controller)continue;
                    piece.localPosition=p+q*(i==0?Vector3.zero:new Vector3(0,.047f,.012f));
                    piece.localRotation=q;
                }
            }
        }
    }
}
