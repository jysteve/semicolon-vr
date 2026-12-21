using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.InputSystem;
using UnityEngine.XR.Hands;
using UnityEngine.SceneManagement;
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
        private GameObject panel, mapPanel, gamePanel, testPanel, menuButtonPanel, currentPanel;
        private TextMesh mapStatusLabel, gameStatusLabel;
        private bool connectionPanelPlaced, gameMenuOpen;
        private readonly List<XRInputSubsystem> inputSubsystems = new();
        private readonly List<XRDisplaySubsystem> displaySubsystems = new();
        private XRInputSubsystem inputSubsystem;
        private XRDisplaySubsystem displaySubsystem;
        private bool headTrackedLastFrame, headsetWasAbsent;
        private float nextConnectionPanelPlacement, lastPoseUpdate;
        private Vector3 previousHeadPosition;
        private Quaternion previousHeadRotation;
        private float rightSystemPinchStart = -1f;
        private bool rightSystemPinchRecentered;
        private bool previousMenuPressed;
        private float previewYaw, previewPitch;
        private Material panelMaterial;
        private const int BackgroundQueue = 4100;
        private const int ButtonQueue = 4110;
        private const int TextQueue = 4120;
        private const int PointerQueue = 4130;
        public string GameMessage { get; set; }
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
            BuildMapPanels();
            BuildMenuButton();
            leftPointer = CreatePointer(XRNode.LeftHand, "Left");
            rightPointer = CreatePointer(XRNode.RightHand, "Right");
            leftHandPointer = CreatePointer(XRNode.LeftHand, "Left Hand");
            rightHandPointer = CreatePointer(XRNode.RightHand, "Right Hand");
        }

        private void BuildPanel()
        {
            panel = new GameObject("QuestConnectionPanel");
            panel.transform.SetParent(transform, false);
            currentPanel = panel;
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

        private void BuildMapPanels()
        {
            mapPanel = new GameObject("QuestMapSelectionPanel");
            mapPanel.transform.SetParent(transform, false);
            currentPanel = mapPanel;
            var background = GameObject.CreatePrimitive(PrimitiveType.Cube);
            background.transform.SetParent(mapPanel.transform, false);
            background.transform.localScale = new Vector3(1.3f, .85f, .025f);
            SetColor(background, new Color(.08f, .12f, .2f));
            Label("CHOOSE MAP", new Vector3(0f, .31f, -.03f), .06f);
            mapStatusLabel = Label("Connected to PC host", new Vector3(0f, .20f, -.03f), .04f);
            Key("JUMP MAP", new Vector3(0f, .05f, -.035f), .75f);
            Key("TEST ROOM", new Vector3(0f, -.13f, -.035f), .75f);
            Key("STOP", new Vector3(0f, -.30f, -.035f), .50f);

            gamePanel = new GameObject("QuestGamePanel");
            gamePanel.transform.SetParent(transform, false);
            currentPanel = gamePanel;
            background = GameObject.CreatePrimitive(PrimitiveType.Cube);
            background.transform.SetParent(gamePanel.transform, false);
            background.transform.localScale = new Vector3(1.3f, .65f, .025f);
            SetColor(background, new Color(.08f, .12f, .2f));
            Label("JUMP MAP", new Vector3(0f, .22f, -.03f), .06f);
            gameStatusLabel = Label("Open hands to build a bridge", new Vector3(0f, .08f, -.03f), .04f);
            Key("RESTART", new Vector3(0f, -.15f, -.035f), .7f);
            Key("MAP SELECT", new Vector3(0f, -.30f, -.035f), .7f);
            Key("RESUME", new Vector3(0f, -.45f, -.035f), .7f);
            background.transform.localScale = new Vector3(1.3f, 1.05f, .025f);

            testPanel = new GameObject("QuestTestRoomPanel");
            testPanel.transform.SetParent(transform, false);
            currentPanel = testPanel;
            background = GameObject.CreatePrimitive(PrimitiveType.Cube);
            background.transform.SetParent(testPanel.transform, false);
            background.transform.localScale = new Vector3(1.3f, .65f, .025f);
            SetColor(background, new Color(.08f, .12f, .2f));
            Label("TEST ROOM", new Vector3(0f, .22f, -.03f), .06f);
            Key("START GAME", new Vector3(0f, .04f, -.035f), .7f);
            Key("RESET GAME", new Vector3(0f, -.15f, -.035f), .7f);
            Key("MAP SELECT", new Vector3(0f, -.30f, -.035f), .7f);
            Key("RESUME", new Vector3(0f, -.45f, -.035f), .7f);
            background.transform.localScale = new Vector3(1.3f, 1.05f, .025f);
            currentPanel = panel;
        }

        private void BuildMenuButton()
        {
            menuButtonPanel = new GameObject("QuestMenuButtonPanel");
            menuButtonPanel.transform.SetParent(transform, false);
            currentPanel = menuButtonPanel;
            Key("MENU", Vector3.zero, .35f);
            currentPanel = panel;
        }

        private void PlacePanels(bool headTracked)
        {
            var head = questCamera.transform;
            Quaternion rotation = head.rotation;
            // The IP keypad stays at its first world position; the other panels follow the view.
            if (!connectionPanelPlaced && headTracked && Time.realtimeSinceStartup >= nextConnectionPanelPlacement)
            {
                panel.transform.SetPositionAndRotation(head.position + head.forward * 1.35f, rotation);
                connectionPanelPlaced = true;
            }
            Vector3 menuPosition = head.position + head.forward * 1.35f;
            mapPanel.transform.SetPositionAndRotation(menuPosition, rotation);
            gamePanel.transform.SetPositionAndRotation(menuPosition, rotation);
            testPanel.transform.SetPositionAndRotation(menuPosition, rotation);
            menuButtonPanel.transform.SetPositionAndRotation(
                head.position + head.forward * 1.2f + head.up * -.28f, rotation);
        }

        private TextMesh Label(string value, Vector3 position, float size)
        {
            var obj = new GameObject("Label_" + value);
            obj.transform.SetParent(currentPanel.transform, false);
            obj.transform.localPosition = position;
            obj.transform.localRotation = Quaternion.identity;
            var label = obj.AddComponent<TextMesh>();
            label.text = value;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.fontSize = 64;
            label.characterSize = size * .2f;
            label.color = Color.white;
            var textMaterial = new Material(panelMaterial);
            textMaterial.mainTexture = label.font.material.mainTexture;
            textMaterial.SetColor("_BaseColor", Color.white);
            textMaterial.SetFloat("_AlphaMask", 1f);
            textMaterial.renderQueue = TextQueue;
            obj.GetComponent<Renderer>().sharedMaterial = textMaterial;
            return label;
        }

        private void Key(string value, Vector3 position, float width)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = "Key_" + value;
            obj.transform.SetParent(currentPanel.transform, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = new Vector3(width, .11f, .035f);
            SetColor(obj, new Color(.18f, .3f, .48f), ButtonQueue);
            keys.Add((obj.GetComponent<Collider>(), value));
            Label(value, position + new Vector3(0, 0, -.025f), .045f);
        }

        private void SetColor(GameObject obj, Color color, int renderQueue = BackgroundQueue)
        {
            obj.layer = 2; // Menu rays include this layer; bridge grab rays ignore it.
            var material = new Material(panelMaterial);
            material.SetColor("_BaseColor", color);
            material.renderQueue = renderQueue;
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
            pointer.line.sharedMaterial.renderQueue = PointerQueue;
            pointer.line.enabled = false;
            pointer.hand = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pointer.hand.name = side + " Controller";
            pointer.hand.transform.SetParent(transform, false);
            pointer.hand.transform.localScale = Vector3.one * .055f;
            Destroy(pointer.hand.GetComponent<Collider>());
            SetColor(pointer.hand, new Color(.2f, .9f, 1f), PointerQueue);
            pointer.hand.SetActive(false);
            pointer.dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pointer.dot.name = side + " Aim Dot";
            pointer.dot.transform.SetParent(transform, false);
            pointer.dot.transform.localScale = Vector3.one * .022f;
            Destroy(pointer.dot.GetComponent<Collider>());
            SetColor(pointer.dot, new Color(1f, .85f, .2f), PointerQueue + 1);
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
            var rig = questCamera.transform.parent;
            var origin = rig.TransformPoint(position);
            var ray = new Ray(origin, rig.rotation * rotation * Vector3.forward);
            bool pressed = device.TryGetFeatureValue(CommonUsages.triggerButton, out bool trigger) && trigger;
            DrawPointer(pointer, ray, pressed);
            return true;
        }

        private bool UpdateHandPointer(Pointer pointer, bool left)
        {
            if (!QuestHandInput.TryGetAim(left, out Pose aim, out bool pinching))
            {
                HidePointer(pointer);
                return false;
            }
            var rig = questCamera.transform.parent;
            var origin = rig.TransformPoint(aim.position);
            var direction = rig.rotation * aim.rotation * Vector3.forward;
            DrawPointer(pointer, new Ray(origin, direction), pinching);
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
            // A game collider can be in front of a head-locked menu.
            string target = FindKey(ray, out var hit);
            bool hitSomething = target != null || Physics.Raycast(ray, out hit, 5f, ~0);
            var end = hitSomething ? hit.point : ray.GetPoint(3f);
            pointer.line.SetPosition(0, origin);
            pointer.line.SetPosition(1, end);
            pointer.line.enabled = true;
            pointer.hand.transform.position = origin;
            pointer.hand.SetActive(true);
            pointer.dot.transform.position = end;
            pointer.dot.SetActive(hitSomething);
            if (target != null)
                hit.collider.GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor", new Color(.35f, .55f, .8f));
            if (pressed && !pointer.wasPressed && target != null) Activate(target);
            pointer.wasPressed = pressed;
        }

        private string FindKey(Ray ray, out RaycastHit hit)
        {
            hit = default;
            string target = null;
            float nearest = 5f;
            foreach (var key in keys)
            {
                if (!key.collider.gameObject.activeInHierarchy ||
                    !key.collider.Raycast(ray, out var candidate, nearest)) continue;
                nearest = candidate.distance;
                hit = candidate;
                target = key.key;
            }
            return target;
        }

        private void OnDestroy()
        {
            if (inputSubsystem != null) inputSubsystem.trackingOriginUpdated -= OnTrackingOriginUpdated;
            if (displaySubsystem != null) displaySubsystem.displayFocusChanged -= OnDisplayFocusChanged;
            if (panel != null) Destroy(panel);
            if (mapPanel != null) Destroy(mapPanel);
            if (gamePanel != null) Destroy(gamePanel);
            if (testPanel != null) Destroy(testPanel);
            if (menuButtonPanel != null) Destroy(menuButtonPanel);
            if (panelMaterial != null) Destroy(panelMaterial);
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) RequestRecenter();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) RequestRecenter();
        }

        private void RequestRecenter()
        {
            QuestHandInput.Refresh();
            connectionPanelPlaced = false;
            // Wait until the runtime has delivered the current tracked head pose.
            nextConnectionPanelPlacement = Time.realtimeSinceStartup + .35f;
        }

        private void OnTrackingOriginUpdated(XRInputSubsystem subsystem) => RequestRecenter();

        private void OnDisplayFocusChanged(bool focused)
        {
            if (focused) RequestRecenter();
        }

        private void WatchTrackingLifecycle()
        {
            if (inputSubsystem == null || !inputSubsystem.running)
            {
                if (inputSubsystem != null) inputSubsystem.trackingOriginUpdated -= OnTrackingOriginUpdated;
                SubsystemManager.GetSubsystems(inputSubsystems);
                inputSubsystem = inputSubsystems.Find(subsystem => subsystem.running);
                if (inputSubsystem != null) inputSubsystem.trackingOriginUpdated += OnTrackingOriginUpdated;
            }
            if (displaySubsystem == null || !displaySubsystem.running)
            {
                if (displaySubsystem != null) displaySubsystem.displayFocusChanged -= OnDisplayFocusChanged;
                SubsystemManager.GetSubsystems(displaySubsystems);
                displaySubsystem = displaySubsystems.Find(subsystem => subsystem.running);
                if (displaySubsystem != null) displaySubsystem.displayFocusChanged += OnDisplayFocusChanged;
            }
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (head.TryGetFeatureValue(CommonUsages.userPresence, out bool present))
            {
                if (present && headsetWasAbsent) RequestRecenter();
                headsetWasAbsent = !present;
            }
        }

        private void WatchHeadPose(bool tracked)
        {
            float now = Time.realtimeSinceStartup;
            var head = questCamera.transform;
            if (tracked && (!headTrackedLastFrame || now - lastPoseUpdate > .75f ||
                Vector3.Distance(previousHeadPosition, head.localPosition) > .65f ||
                Quaternion.Angle(previousHeadRotation, head.localRotation) > 65f))
                RequestRecenter();
            if (tracked)
            {
                previousHeadPosition = head.localPosition;
                previousHeadRotation = head.localRotation;
                lastPoseUpdate = now;
            }
            headTrackedLastFrame = tracked;
        }

        private void WatchRightSystemPinch()
        {
            var hand = MetaAimHand.right;
            bool held = hand != null && hand.added && hand.isTracked.isPressed &&
                (((MetaAimFlags)hand.aimFlags.ReadValue() & MetaAimFlags.SystemGesture) != 0) &&
                hand.indexPressed.isPressed;
            if (!held)
            {
                rightSystemPinchStart = -1f;
                rightSystemPinchRecentered = false;
                return;
            }
            if (rightSystemPinchStart < 0f) rightSystemPinchStart = Time.realtimeSinceStartup;
            if (!rightSystemPinchRecentered && Time.realtimeSinceStartup - rightSystemPinchStart >= .75f)
            {
                rightSystemPinchRecentered = true;
                RequestRecenter();
            }
        }

        private void Update()
        {
            bool headTracked = true;
            if (Application.isEditor && previewInEditor) UpdatePreviewPose();
            else
            {
                WatchTrackingLifecycle();
                bool headPositionTracked = false, headRotationTracked = false;
                InputTracking.GetNodeStates(nodeStates);
                foreach (var state in nodeStates)
                    if (state.nodeType == XRNode.Head)
                    {
                        bool hasPosition = state.TryGetPosition(out var position);
                        bool hasRotation = state.TryGetRotation(out var rotation);
                        if (hasPosition) { questCamera.transform.localPosition = position; headPositionTracked = true; }
                        if (hasRotation) { questCamera.transform.localRotation = rotation; headRotationTracked = true; }
                    }
                if (!headPositionTracked || !headRotationTracked)
                {
                    var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
                    if (head.isValid && !headPositionTracked &&
                        head.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position))
                    { questCamera.transform.localPosition = position; headPositionTracked = true; }
                    if (head.isValid && !headRotationTracked &&
                        head.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation))
                    { questCamera.transform.localRotation = rotation; headRotationTracked = true; }
                }
                headTracked = headPositionTracked && headRotationTracked && !headsetWasAbsent;
                WatchHeadPose(headTracked);
                WatchRightSystemPinch();
            }
            PlacePanels(headTracked);
            bool connected = Unity.Netcode.NetworkManager.Singleton != null &&
                Unity.Netcode.NetworkManager.Singleton.IsConnectedClient;
            string scene = SceneManager.GetActiveScene().name;
            bool inLobby = scene == "Bootstrap";
            if (inLobby) gameMenuOpen = false;
            bool menuPressed = false;
            var leftAim = MetaAimHand.left;
            if (leftAim != null && leftAim.added && leftAim.isTracked.isPressed)
                menuPressed = ((MetaAimFlags)leftAim.aimFlags.ReadValue() & MetaAimFlags.MenuPressed) != 0;
            var leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            if (leftController.isValid && leftController.TryGetFeatureValue(CommonUsages.menuButton, out bool controllerMenu))
                menuPressed |= controllerMenu;
            if (menuPressed && !previousMenuPressed && !inLobby && connected) gameMenuOpen = !gameMenuOpen;
            previousMenuPressed = menuPressed;
            panel.SetActive(inLobby && !connected && connectionPanelPlaced);
            mapPanel.SetActive(inLobby && connected);
            bool inGame = (scene == "JumpMap" || scene == "TestRoom") && connected;
            menuButtonPanel.SetActive(inGame && !gameMenuOpen);
            gamePanel.SetActive(scene == "JumpMap" && connected && gameMenuOpen);
            testPanel.SetActive(scene == "TestRoom" && connected && gameMenuOpen);
            Physics.SyncTransforms();
            if (statusLabel != null && session != null) statusLabel.text = session.Status;
            if (mapStatusLabel != null) mapStatusLabel.text = connected ? "Choose a map with your hands" : "Waiting for host";
            if (previewInEditor && Application.platform != RuntimePlatform.Android && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                var mouseRay = questCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
                string target = FindKey(mouseRay, out _);
                if (target != null) Activate(target);
            }
            foreach (var key in keys)
                key.collider.GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor", new Color(.18f, .3f, .48f));
            bool leftTracked = UpdatePointer(leftPointer);
            bool rightTracked = UpdatePointer(rightPointer);
            bool leftHandTracked = UpdateHandPointer(leftHandPointer, true);
            bool rightHandTracked = UpdateHandPointer(rightHandPointer, false);
            inputLabel.text = leftHandTracked || rightHandTracked ? "Hand: aim + pinch" :
                leftTracked && rightTracked ? "L/R: aim + trigger" :
                leftTracked ? "Left: aim + trigger" :
                rightTracked ? "Right: aim + trigger" : "Show hands to headset";
            if (gameStatusLabel != null)
                gameStatusLabel.text = !string.IsNullOrEmpty(GameMessage) ? GameMessage :
                    QuestHandInput.TryGetPalm(true, out _, out _) || QuestHandInput.TryGetPalm(false, out _, out _) ?
                    "Hands tracked: make a bridge" : "Show hands to headset";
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
            if (key == "MENU") gameMenuOpen = true;
            else if (key == "RESUME") gameMenuOpen = false;
            else if (key == "CONNECT")
            {
                if (System.Net.IPAddress.TryParse(address, out var ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                { session.HostAddress = address; session.StartClient(); }
                else statusLabel.text = "Invalid IPv4 address";
            }
            else if (key == "STOP") session.Stop();
            else if (key == "JUMP MAP" || key == "TEST ROOM" || key == "RESTART" || key == "MAP SELECT" ||
                     key == "START GAME" || key == "RESET GAME")
            {
                bool sent = false;
                foreach (var player in FindObjectsByType<CoopPlayer>())
                    if (player.IsSpawned && player.IsOwner && player.Role == CoopPlayer.PlayerRole.VR)
                    {
                        if (key == "START GAME" || key == "RESET GAME")
                            player.RequestGameActionRpc(key == "START GAME");
                        else
                            player.RequestSceneRpc(key == "MAP SELECT" ? "Bootstrap" :
                                key == "TEST ROOM" ? "TestRoom" : "JumpMap");
                        sent = true;
                        break;
                    }
                if (!sent && mapStatusLabel != null) mapStatusLabel.text = "Wait for PC host connection";
            }
            else if (key == "<") { if (address.Length > 0) address = address.Substring(0, address.Length - 1); }
            else if (address.Length < 15) address += key;
            addressLabel.text = address;
        }
    }
}
