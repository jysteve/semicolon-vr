using UnityEngine;
using UnityEngine.XR.Hands;

namespace Semicolon.Core
{
    // The same articulated hand can be rendered in tracking space or at game scale.
    public sealed class QuestHandVisual
    {
        public const int JointCount = 20;
        private static readonly XRHandJointID[,] FingerJoints =
        {
            { XRHandJointID.ThumbMetacarpal, XRHandJointID.ThumbProximal, XRHandJointID.ThumbDistal, XRHandJointID.ThumbTip },
            { XRHandJointID.IndexProximal, XRHandJointID.IndexIntermediate, XRHandJointID.IndexDistal, XRHandJointID.IndexTip },
            { XRHandJointID.MiddleProximal, XRHandJointID.MiddleIntermediate, XRHandJointID.MiddleDistal, XRHandJointID.MiddleTip },
            { XRHandJointID.RingProximal, XRHandJointID.RingIntermediate, XRHandJointID.RingDistal, XRHandJointID.RingTip },
            { XRHandJointID.LittleProximal, XRHandJointID.LittleIntermediate, XRHandJointID.LittleDistal, XRHandJointID.LittleTip }
        };

        private readonly Transform[,] segments = new Transform[5, 3];
        private readonly Collider[] colliders = new Collider[16];
        private readonly GameObject root;
        public Transform Root => root.transform;
        private readonly Vector3[] trackedOffsets = new Vector3[JointCount];

        public QuestHandVisual(string name, Transform parent, Material material, bool physical)
        {
            root = new GameObject(name);
            Root.SetParent(parent, false);
            root.SetActive(false);
            var palm = CreatePart("Palm", PrimitiveType.Sphere, material);
            palm.localScale = new Vector3(.105f, .045f, .13f);
            if (physical)
            {
                colliders[0] = palm.gameObject.AddComponent<BoxCollider>();
                var rigidbody = root.AddComponent<Rigidbody>();
                rigidbody.isKinematic = true;
                rigidbody.useGravity = false;
            }
            for (int finger = 0; finger < 5; finger++)
                for (int segment = 0; segment < 3; segment++)
                {
                    var part = CreatePart($"Finger {finger + 1} segment {segment + 1}", PrimitiveType.Capsule, material, physical);
                    segments[finger, segment] = part;
                    if (physical) colliders[1 + finger * 3 + segment] = part.GetComponent<CapsuleCollider>();
                }
            root.SetActive(false);
        }

        private Transform CreatePart(string name, PrimitiveType shape, Material material, bool keepCollider = false)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.layer = 2;
            part.transform.SetParent(Root, false);
            var original = part.GetComponent<Collider>();
            original.enabled = false;
            if (!keepCollider) Object.Destroy(original);
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return part.transform;
        }

        public static bool TryRead(bool left, Vector3[] offsets, out Pose palm)
        {
            palm = default;
            if (!QuestHandInput.TryGetTrackedHand(left, out XRHand hand) ||
                !hand.GetJoint(XRHandJointID.Palm).TryGetPose(out palm)) return false;
            Quaternion inverse = Quaternion.Inverse(palm.rotation);
            for (int finger = 0; finger < 5; finger++)
                for (int joint = 0; joint < 4; joint++)
                {
                    if (!hand.GetJoint(FingerJoints[finger, joint]).TryGetPose(out var pose)) return false;
                    offsets[finger * 4 + joint] = inverse * (pose.position - palm.position);
                }
            return true;
        }

        public void UpdateTracking(bool left, float scale = 1f)
        {
            if (TryRead(left, trackedOffsets, out Pose palm))
                Apply(palm.position, palm.rotation, trackedOffsets, scale, true, false);
            else SetVisible(false);
        }

        public void Apply(Vector3 position, Quaternion rotation, Vector3[] offsets, float scale, bool visible, bool solid)
        {
            if (!visible) { SetVisible(false); return; }
            Root.SetLocalPositionAndRotation(position, rotation);
            Root.localScale = Vector3.one * scale;
            for (int finger = 0; finger < 5; finger++)
                for (int segment = 0; segment < 3; segment++)
                {
                    Vector3 start = offsets[finger * 4 + segment];
                    Vector3 end = offsets[finger * 4 + segment + 1];
                    Vector3 direction = end - start;
                    float width = finger == 0 ? .023f : segment == 2 ? .014f : .018f;
                    var part = segments[finger, segment];
                    part.SetLocalPositionAndRotation((start + end) * .5f,
                        direction.sqrMagnitude > .000001f ? Quaternion.FromToRotation(Vector3.up, direction) : Quaternion.identity);
                    part.localScale = new Vector3(width, Mathf.Max(width, direction.magnitude + width) * .5f, width);
                }
            foreach (var collider in colliders)
                if (collider != null) collider.enabled = solid;
            SetVisible(true);
        }

        public bool Owns(Collider collider) => collider != null && collider.transform.IsChildOf(Root);
        public void SetVisible(bool visible) { if (root.activeSelf != visible) root.SetActive(visible); }
        public void Destroy() { if (root) Object.Destroy(root); }
    }
}
