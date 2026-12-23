using UnityEngine;
using UnityEngine.XR;
using Semicolon.Games.BattleArena;

/// <summary>
/// A lightweight VR avatar whose head and hands follow Unity XR devices.
/// When no XR devices are available, it animates a small editor preview instead.
/// Place this object at VRSpawnPoint; tracked poses are applied in its local space.
/// </summary>
[DisallowMultipleComponent]
public sealed class VRTrackedAvatar : MonoBehaviour
{
    [SerializeField] private bool simulateWhenNoTracking = true;
    [SerializeField, Min(0f)] private float simulationSpeed = 1f;

    private Transform head;
    private Transform leftHand;
    private Transform rightHand;
    private float phase;

    private void Reset()
    {
        EnsureVisuals();
    }

    private void Awake()
    {
        EnsureVisuals();
        foreach (string id in new[]{"Head","LeftHand","RightHand","Body"})
        {
            var old=transform.Find(id)?.GetComponent<Renderer>();
            if(old) old.enabled=false;
        }
        ArenaCharacterFactory.BuildVr(transform);
    }

    private void Update()
    {
        phase += Time.deltaTime * simulationSpeed;

        if (simulateWhenNoTracking)
            ApplySimulationPose();

        ApplyTrackedPose(XRNode.Head, head);
        ApplyTrackedPose(XRNode.LeftHand, leftHand);
        ApplyTrackedPose(XRNode.RightHand, rightHand);
    }

    private void ApplySimulationPose()
    {
        if (head == null || leftHand == null || rightHand == null)
            return;

        head.localPosition = new Vector3(0f, 1.65f + Mathf.Sin(phase * 1.7f) * 0.025f, 0.03f);
        head.localRotation = Quaternion.Euler(Mathf.Sin(phase * 0.8f) * 4f, Mathf.Sin(phase * 0.55f) * 10f, 0f);

        leftHand.localPosition = new Vector3(-0.28f, 1.22f + Mathf.Sin(phase * 1.3f) * 0.07f, 0.28f + Mathf.Cos(phase) * 0.06f);
        leftHand.localRotation = Quaternion.Euler(8f, -12f + Mathf.Sin(phase) * 12f, -18f);

        rightHand.localPosition = new Vector3(0.28f, 1.22f + Mathf.Sin(phase * 1.3f + 1f) * 0.07f, 0.28f + Mathf.Cos(phase + 1f) * 0.06f);
        rightHand.localRotation = Quaternion.Euler(-8f, 12f + Mathf.Sin(phase + 1f) * 12f, 18f);
    }

    private static void ApplyTrackedPose(XRNode node, Transform target)
    {
        if (target == null)
            return;

        InputDevice device = InputDevices.GetDeviceAtXRNode(node);
        if (!device.isValid)
            return;

        if (device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position))
            target.localPosition = position;

        if (device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation))
            target.localRotation = rotation;
    }

    private void EnsureVisuals()
    {
        head = EnsureSphere("Head", new Vector3(0f, 1.65f, 0.03f), Vector3.one * 0.24f);
        leftHand = EnsureSphere("LeftHand", new Vector3(-0.28f, 1.22f, 0.28f), Vector3.one * 0.14f);
        rightHand = EnsureSphere("RightHand", new Vector3(0.28f, 1.22f, 0.28f), Vector3.one * 0.14f);

        Transform body = transform.Find("Body");
        if (body == null)
        {
            GameObject bodyObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            bodyObject.name = "Body";
            bodyObject.transform.SetParent(transform, false);
            body = bodyObject.transform;
            RemoveCollider(bodyObject);
        }

        body.localPosition = new Vector3(0f, 0.82f, 0f);
        body.localRotation = Quaternion.identity;
        body.localScale = new Vector3(0.32f, 0.43f, 0.22f);

        SetPreviewColor(head, new Color(0.25f, 0.8f, 1f));
        SetPreviewColor(leftHand, new Color(0.25f, 0.8f, 1f));
        SetPreviewColor(rightHand, new Color(1f, 0.55f, 0.2f));
        SetPreviewColor(body, new Color(0.2f, 0.45f, 0.8f));

    }

    private Transform EnsureSphere(string objectName, Vector3 localPosition, Vector3 localScale)
    {
        Transform child = transform.Find(objectName);
        if (child == null)
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = objectName;
            sphere.transform.SetParent(transform, false);
            child = sphere.transform;
            RemoveCollider(sphere);
        }

        child.localPosition = localPosition;
        child.localRotation = Quaternion.identity;
        child.localScale = localScale;
        return child;
    }

    private static void RemoveCollider(GameObject visual)
    {
        Collider visualCollider = visual.GetComponent<Collider>();
        if (visualCollider == null)
            return;

        if (Application.isPlaying)
            Destroy(visualCollider);
        else
            DestroyImmediate(visualCollider);
    }

    private static void SetPreviewColor(Transform visual, Color color)
    {
        Renderer renderer = visual != null ? visual.GetComponent<Renderer>() : null;
        if (renderer == null)
            return;

        MaterialPropertyBlock properties = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(properties);
        properties.SetColor("_BaseColor", color);
        properties.SetColor("_Color", color);
        renderer.SetPropertyBlock(properties);
    }
}
