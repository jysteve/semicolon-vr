using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.InputSystem;
using UnityEngine.XR.Hands;
using CommonUsages = UnityEngine.XR.CommonUsages;

namespace Semicolon.Core
{
    // Quest에서 키보드 없이 IP를 입력하기 위한 최소 3D 패널.
    public sealed class QuestConnectionPanel : MonoBehaviour
    {
        [SerializeField] private SessionController session;
        [SerializeField] private bool previewInEditor;
        private readonly List<(Collider collider, string key)> keys = new();
        private readonly List<XRNodeState> nodeStates = new();
        private Camera questCamera;
        private TextMesh addressLabel, statusLabel, inputLabel;
        private string address = "";
        private GameObject panel;
        private bool panelPlaced;
        private float previewYaw, previewPitch;
        private Material panelMaterial;
        private Pointer leftPointer, rightPointer, leftHandPointer, rightHandPointer;

        private sealed class Pointer
        {
            public XRNode node;
            public LineRenderer line;
            public GameObject hand, dot;
            public bool wasPressed;
        }

        private void Awake()
        {
            if (Application.platform != RuntimePlatform.Android && !previewInEditor) { enabled = false; return; }
            if (session == null) session = GetComponent<SessionController>();
            var rig = new GameObject("QuestCameraRig");
            rig.transform.SetParent(transform, false);
            var cameraObject = new GameObject("QuestCamera");
            cameraObject.transform.SetParent(rig.transform, false);
            questCamera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            questCamera.nearClipPlane = .05f;
            var baseMaterial = Resources.Load<Material>("QuestPanelBase");
            if (baseMaterial == null)
            {
                Debug.LogError("Quest panel material is missing from Resources.");
                enabled = false;
                return;
            }
            panelMaterial = new Material(baseMaterial);
            BuildPanel();
            leftPointer = CreatePointer(XRNode.LeftHand, "Left");
            rightPointer = CreatePointer(XRNode.RightHand, "Right");
            leftHandPointer = CreatePointer(XRNode.LeftHand, "Left Hand");
            rightHandPointer = CreatePointer(XRNode.RightHand, "Right Hand");
        }

        private void BuildPanel()
        {
            panel = new GameObject("QuestConnectionPanel");
            PlacePanel();
            var background = GameObject.CreatePrimitive(PrimitiveType.Cube);
            background.name = "Background";
            background.transform.SetParent(panel.transform, false);
            background.transform.localScale = new Vector3(1.3f, 1.05f, .025f);
            SetColor(background, new Color(.08f, .12f, .2f));
            Label("PC IP (UDP 7777)", new Vector3(0, .44f, -.03f), .055f);
            addressLabel = Label(address, new Vector3(0, .32f, -.03f), .065f);
            statusLabel = Label("Disconnected", new Vector3(0, -.39f, -.03f), .045f);
            inputLabel = Label("Aim + pinch or trigger", new Vector3(0, -.48f, -.03f), .035f);
            string[] rows = { "123", "456", "789", ".0<" };
            for (int row = 0; row < rows.Length; row++)
                for (int col = 0; col < 3; col++)
                    Key(rows[row][col].ToString(), new Vector3(-.42f + col * .24f, .17f - row * .13f, -.035f), .20f);
            Key("CONNECT", new Vector3(.39f, .04f, -.035f), .30f);
            Key("STOP", new Vector3(.39f, -.14f, -.035f), .30f);
        }

        private void PlacePanel()
        {
            // 초기 시선 앞에 놓되 카메라의 자식으로 만들지 않아 머리 움직임을 따라가지 않는다.
            panel.transform.SetPositionAndRotation(
                questCamera.transform.position + questCamera.transform.forward * 1.7f,
                questCamera.transform.rotation);
        }

        private TextMesh Label(string value, Vector3 position, float size)
        {
            var obj = new GameObject("Label_" + value);
            obj.transform.SetParent(panel.transform, false);
            obj.transform.localPosition = position;
            obj.transform.localRotation = Quaternion.identity;
            var label = obj.AddComponent<TextMesh>();
            label.text = value;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.fontSize = 64;
            label.characterSize = size * .2f;
            label.color = Color.white;
            return label;
        }

        private void Key(string value, Vector3 position, float width)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = "Key_" + value;
            obj.transform.SetParent(panel.transform, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = new Vector3(width, .11f, .035f);
            SetColor(obj, new Color(.18f, .3f, .48f));
            keys.Add((obj.GetComponent<Collider>(), value));
            Label(value, position + new Vector3(0, 0, -.025f), .045f);
        }

        private void SetColor(GameObject obj, Color color)
        {
            var material = new Material(panelMaterial);
            material.SetColor("_BaseColor", color);
            obj.GetComponent<Renderer>().sharedMaterial = material;
        }

        private Pointer CreatePointer(XRNode node, string side)
        {
            var pointer = new Pointer { node = node };
            var rayObject = new GameObject(side + " Controller Ray");
            rayObject.transform.SetParent(transform, false);
            pointer.line = rayObject.AddComponent<LineRenderer>();
            pointer.line.useWorldSpace = true;
            pointer.line.positionCount = 2;
            pointer.line.startWidth = .008f;
            pointer.line.endWidth = .004f;
            pointer.line.sharedMaterial = new Material(panelMaterial);
            pointer.line.sharedMaterial.SetColor("_BaseColor", new Color(.2f, .9f, 1f));
            pointer.line.enabled = false;
            pointer.hand = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pointer.hand.name = side + " Controller";
            pointer.hand.transform.SetParent(transform, false);
            pointer.hand.transform.localScale = Vector3.one * .055f;
            Destroy(pointer.hand.GetComponent<Collider>());
            SetColor(pointer.hand, new Color(.2f, .9f, 1f));
            pointer.hand.SetActive(false);
            pointer.dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pointer.dot.name = side + " Aim Dot";
            pointer.dot.transform.SetParent(transform, false);
            pointer.dot.transform.localScale = Vector3.one * .022f;
            Destroy(pointer.dot.GetComponent<Collider>());
            SetColor(pointer.dot, new Color(1f, .85f, .2f));
            pointer.dot.SetActive(false);
            return pointer;
        }

        private bool UpdatePointer(Pointer pointer)
        {
            var device = InputDevices.GetDeviceAtXRNode(pointer.node);
            if (!device.isValid ||
                (device.characteristics & InputDeviceCharacteristics.HandTracking) != 0 ||
                !device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position) ||
                !device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation))
            {
                HidePointer(pointer);
                return false;
            }
            var origin = transform.TransformPoint(position);
            var ray = new Ray(origin, transform.rotation * rotation * Vector3.forward);
            bool pressed = device.TryGetFeatureValue(CommonUsages.triggerButton, out bool trigger) && trigger;
            DrawPointer(pointer, ray, pressed);
            return true;
        }

        private bool UpdateHandPointer(Pointer pointer, MetaAimHand hand)
        {
            if (hand == null || !hand.added || !hand.isTracked.isPressed ||
                ((MetaAimFlags)hand.aimFlags.ReadValue() & MetaAimFlags.Valid) == 0)
            {
                HidePointer(pointer);
                return false;
            }
            var origin = transform.TransformPoint(hand.devicePosition.ReadValue());
            var direction = transform.rotation * hand.deviceRotation.ReadValue() * Vector3.forward;
            DrawPointer(pointer, new Ray(origin, direction), hand.indexPressed.isPressed);
            return true;
        }

        private void HidePointer(Pointer pointer)
        {
            pointer.line.enabled = false;
            pointer.hand.SetActive(false);
            pointer.dot.SetActive(false);
            pointer.wasPressed = false;
        }

        private void DrawPointer(Pointer pointer, Ray ray, bool pressed)
        {
            var origin = ray.origin;
            bool hitSomething = Physics.Raycast(ray, out var hit, 5f);
            var end = hitSomething ? hit.point : ray.GetPoint(3f);
            pointer.line.SetPosition(0, origin);
            pointer.line.SetPosition(1, end);
            pointer.line.enabled = true;
            pointer.hand.transform.position = origin;
            pointer.hand.SetActive(true);
            pointer.dot.transform.position = end;
            pointer.dot.SetActive(hitSomething);
            string target = null;
            if (hitSomething)
                foreach (var key in keys)
                    if (key.collider == hit.collider)
                    {
                        target = key.key;
                        key.collider.GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor", new Color(.35f, .55f, .8f));
                        break;
                    }
            if (pressed && !pointer.wasPressed && target != null) Activate(target);
            pointer.wasPressed = pressed;
        }

        private void OnDestroy()
        {
            if (panel != null) Destroy(panel);
            if (panelMaterial != null) Destroy(panelMaterial);
        }

        private void Update()
        {
            if (Application.isEditor && previewInEditor) UpdatePreviewPose();
            else
            {
                InputTracking.GetNodeStates(nodeStates);
                foreach (var state in nodeStates)
                    if (state.nodeType == XRNode.Head)
                    {
                        bool hasPosition = state.TryGetPosition(out var position);
                        bool hasRotation = state.TryGetRotation(out var rotation);
                        if (hasPosition) questCamera.transform.localPosition = position;
                        if (hasRotation) questCamera.transform.localRotation = rotation;
                        if (!panelPlaced && hasPosition && hasRotation)
                        {
                            PlacePanel();
                            panelPlaced = true;
                        }
                    }
            }
            if (statusLabel != null && session != null) statusLabel.text = session.Status;
            if (previewInEditor && Application.platform != RuntimePlatform.Android && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                var mouseRay = questCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
                if (Physics.Raycast(mouseRay, out var mouseHit, 5f))
                    foreach (var key in keys) if (key.collider == mouseHit.collider) { Activate(key.key); break; }
            }
            foreach (var key in keys)
                key.collider.GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor", new Color(.18f, .3f, .48f));
            bool leftTracked = UpdatePointer(leftPointer);
            bool rightTracked = UpdatePointer(rightPointer);
            bool leftHandTracked = UpdateHandPointer(leftHandPointer, MetaAimHand.left);
            bool rightHandTracked = UpdateHandPointer(rightHandPointer, MetaAimHand.right);
            inputLabel.text = leftHandTracked || rightHandTracked ? "Hand: aim + pinch" :
                leftTracked && rightTracked ? "L/R: aim + trigger" :
                leftTracked ? "Left: aim + trigger" :
                rightTracked ? "Right: aim + trigger" : "Show hands to headset";
        }

        private void UpdatePreviewPose()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            float turn = (keyboard.rightArrowKey.isPressed ? 1f : 0f) - (keyboard.leftArrowKey.isPressed ? 1f : 0f);
            float tilt = (keyboard.downArrowKey.isPressed ? 1f : 0f) - (keyboard.upArrowKey.isPressed ? 1f : 0f);
            previewYaw += turn * 90f * Time.deltaTime;
            previewPitch = Mathf.Clamp(previewPitch + tilt * 90f * Time.deltaTime, -80f, 80f);
            questCamera.transform.localRotation = Quaternion.Euler(previewPitch, previewYaw, 0f);
            var move = new Vector3(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                (keyboard.eKey.isPressed ? 1f : 0f) - (keyboard.qKey.isPressed ? 1f : 0f),
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f));
            if (move.sqrMagnitude > 0f)
                questCamera.transform.localPosition += questCamera.transform.localRotation * move.normalized * Time.deltaTime;
        }

        private void Activate(string key)
        {
            if (key == "CONNECT")
            {
                if (System.Net.IPAddress.TryParse(address, out var ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                { session.HostAddress = address; session.StartClient(); }
                else statusLabel.text = "Invalid IPv4 address";
            }
            else if (key == "STOP") session.Stop();
            else if (key == "<") { if (address.Length > 0) address = address.Substring(0, address.Length - 1); }
            else if (address.Length < 15) address += key;
            addressLabel.text = address;
        }
    }
}
