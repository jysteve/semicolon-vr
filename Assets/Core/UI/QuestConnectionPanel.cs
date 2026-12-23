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
        private GameObject panel, mapPanel, gamePanel, testPanel, puzzlePanel, battlePanel, resultPanel, currentPanel;
        private TextMesh mapStatusLabel, gameStatusLabel;
        private TextMesh resultTitleLabel, resultMessageLabel, resultDetailLabel;
        private bool resultActive;
        private bool gameMenuOpen;
        public static QuestConnectionPanel Instance { get; private set; }
        public Camera ViewCamera => questCamera;
<<<<<<< Updated upstream
        public bool IsGameMenuOpen => gameMenuOpen;
=======
        public XRInputSubsystem TrackingInputSubsystem => inputSubsystem;
        public bool IsGameMenuOpen => gameMenuOpen || resultActive;
>>>>>>> Stashed changes
        public bool IsHeadTracked => headTrackedLastFrame || (Application.isEditor && previewInEditor);
        private readonly List<XRInputSubsystem> inputSubsystems = new();
        private readonly List<XRDisplaySubsystem> displaySubsystems = new();
        private readonly List<UnityEngine.XR.InputDevice> leftControllers = new();
        private XRInputSubsystem inputSubsystem;
        private XRDisplaySubsystem displaySubsystem;
        private bool headTrackedLastFrame, headsetWasAbsent, trackingRefreshPending;
        private float lastPoseUpdate;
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
            // Bootstrap can be loaded again while its original network manager persists.
            if (Instance != null && Instance != this) { enabled = false; return; }
            Instance = this;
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
            Font.textureRebuilt += RefreshResultFont;
            leftPointer = CreatePointer(XRNode.LeftHand, "Left");
            rightPointer = CreatePointer(XRNode.RightHand, "Right");
            leftHandPointer = CreatePointer(XRNode.LeftHand, "Left Hand");
            rightHandPointer = CreatePointer(XRNode.RightHand, "Right Hand");
            SceneManager.sceneLoaded += OnSceneLoaded;
            Application.onBeforeRender += UpdateHeadPoseBeforeRender;
            QuestHandInput.Refresh();
        }

        private void BuildPanel()
        {
            panel = new GameObject("QuestConnectionPanel");
            AttachToView(panel);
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
            AttachToView(mapPanel);
            currentPanel = mapPanel;
            var background = GameObject.CreatePrimitive(PrimitiveType.Cube);
            background.transform.SetParent(mapPanel.transform, false);
            background.transform.localScale = new Vector3(1.3f, 1.05f, .025f);
            SetColor(background, new Color(.08f, .12f, .2f));
            Label("CHOOSE MAP", new Vector3(0f, .41f, -.03f), .06f);
            mapStatusLabel = Label("Connected to PC host", new Vector3(0f, .29f, -.03f), .04f);
            Key("JUMP MAP", new Vector3(0f, .12f, -.035f), .75f);
            Key("PUZZLE", new Vector3(0f, -.02f, -.035f), .75f);
            Key("BATTLE", new Vector3(0f, -.16f, -.035f), .75f);
            Key("TEST ROOM", new Vector3(0f, -.30f, -.035f), .75f);
            Key("STOP", new Vector3(0f, -.44f, -.035f), .50f);

            gamePanel = new GameObject("QuestGamePanel");
            AttachToView(gamePanel);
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
            AttachToView(testPanel);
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
            puzzlePanel = new GameObject("QuestPuzzlePanel");
            AttachToView(puzzlePanel);
            currentPanel = puzzlePanel;
            background = GameObject.CreatePrimitive(PrimitiveType.Cube);
            background.transform.SetParent(puzzlePanel.transform, false);
            background.transform.localScale = new Vector3(1.3f, .85f, .025f);
            SetColor(background, new Color(.08f, .12f, .2f));
            Label("PUZZLE", new Vector3(0f, .30f, -.03f), .06f);
            Key("RESTART", new Vector3(0f, .10f, -.035f), .7f);
            Key("MAP SELECT", new Vector3(0f, -.08f, -.035f), .7f);
            Key("RESUME", new Vector3(0f, -.26f, -.035f), .7f);
            battlePanel = new GameObject("QuestBattlePanel");
            AttachToView(battlePanel);
            currentPanel = battlePanel;
            background = GameObject.CreatePrimitive(PrimitiveType.Cube);
            background.transform.SetParent(battlePanel.transform, false);
            background.transform.localScale = new Vector3(1.3f, .85f, .025f);
            SetColor(background, new Color(.08f, .12f, .2f));
            Label("BATTLE", new Vector3(0f, .30f, -.03f), .06f);
            Key("RESTART", new Vector3(0f, .10f, -.035f), .7f);
            Key("MAP SELECT", new Vector3(0f, -.08f, -.035f), .7f);
            Key("RESUME", new Vector3(0f, -.26f, -.035f), .7f);
            BuildResultPanel();
            currentPanel = panel;
        }

        private void BuildResultPanel()
        {
            resultPanel = new GameObject("QuestGameResultPanel");
            AttachToView(resultPanel);
            currentPanel = resultPanel;
            var background = GameObject.CreatePrimitive(PrimitiveType.Cube);
            background.name = "Result background";
            background.transform.SetParent(resultPanel.transform, false);
            background.transform.localScale = new Vector3(1.28f, .94f, .025f);
            SetColor(background, new Color(.055f, .085f, .15f));
            var accent = GameObject.CreatePrimitive(PrimitiveType.Cube);
            accent.name = "Success accent";
            accent.transform.SetParent(resultPanel.transform, false);
            accent.transform.localPosition = new Vector3(0f, .445f, -.025f);
            accent.transform.localScale = new Vector3(1.28f, .035f, .01f);
            SetColor(accent, new Color(.25f, .9f, .65f), BackgroundQueue + 1);
            Destroy(accent.GetComponent<Collider>());
            resultTitleLabel = Label("", new Vector3(0f, .29f, -.03f), .067f);
            resultTitleLabel.GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor", new Color(.36f, 1f, .76f));
            resultMessageLabel = Label("", new Vector3(0f, .17f, -.03f), .038f);
            resultDetailLabel = Label("", new Vector3(0f, -.015f, -.03f), .058f);
            Key("RESTART", new Vector3(-.29f, -.29f, -.035f), .51f);
            Key("MAP SELECT", new Vector3(.29f, -.29f, -.035f), .51f);
        }

        public void ShowGameResult(string title, string message, string detail)
        {
            if (resultPanel == null) return;
            if (!resultActive)
            {
                resultActive = true;
                gameMenuOpen = false;
                foreach (var pointer in new[] { leftPointer, rightPointer, leftHandPointer, rightHandPointer })
                    if (pointer != null) pointer.wasPressed = true;
            }
            if (resultTitleLabel.text != title) resultTitleLabel.text = title;
            if (resultMessageLabel.text != message) resultMessageLabel.text = message;
            if (resultDetailLabel.text != detail) resultDetailLabel.text = detail;
        }

        private void RefreshResultFont(Font font)
        {
            foreach (var label in new[] { resultTitleLabel, resultMessageLabel, resultDetailLabel })
                if (label != null && label.font == font)
                    label.GetComponent<Renderer>().sharedMaterial.mainTexture = font.material.mainTexture;
        }

        public void ClearGameResult()
        {
            resultActive = false;
            if (resultPanel != null) resultPanel.SetActive(false);
        }

        private void AttachToView(GameObject view)
        {
            view.transform.SetParent(questCamera.transform, false);
            view.transform.localPosition = new Vector3(0f, 0f, 1.35f);
            view.transform.localRotation = Quaternion.identity;
            view.SetActive(false);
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
                (device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && !tracked) ||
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
            pointer.wasPressed = true;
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
            if (Instance != this) return;
            Instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Font.textureRebuilt -= RefreshResultFont;
            Application.onBeforeRender -= UpdateHeadPoseBeforeRender;
            if (inputSubsystem != null) inputSubsystem.trackingOriginUpdated -= OnTrackingOriginUpdated;
            if (displaySubsystem != null) displaySubsystem.displayFocusChanged -= OnDisplayFocusChanged;
            if (panel != null) Destroy(panel);
            if (mapPanel != null) Destroy(mapPanel);
            if (gamePanel != null) Destroy(gamePanel);
            if (testPanel != null) Destroy(testPanel);
            if (puzzlePanel != null) Destroy(puzzlePanel);
            if (battlePanel != null) Destroy(battlePanel);
            if (resultPanel != null) Destroy(resultPanel);
            if (panelMaterial != null) Destroy(panelMaterial);
        }

        private void OnApplicationPause(bool paused)
        {
            if (Instance != this) return;
            if (paused) headTrackedLastFrame = false;
            else RefreshTracking();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (Instance != this) return;
            if (!focused) headTrackedLastFrame = false;
            else RefreshTracking();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            gameMenuOpen = false;
            ClearGameResult();
            GameMessage = null;
            RefreshTracking();
        }

<<<<<<< Updated upstream
        private void RefreshTracking() => QuestHandInput.Refresh();
=======
        private void RefreshTracking() => trackingRefreshPending = true;

        private void ApplyTrackingRefresh()
        {
            if (!trackingRefreshPending) return;
            trackingRefreshPending = false;
            QuestHandInput.Refresh();
            TrackingRevision++;
            previousMenuPressed = true;
            if (leftPointer != null) leftPointer.wasPressed = true;
            if (rightPointer != null) rightPointer.wasPressed = true;
            if (leftHandPointer != null) leftHandPointer.wasPressed = true;
            if (rightHandPointer != null) rightHandPointer.wasPressed = true;
        }
>>>>>>> Stashed changes

        private void OnTrackingOriginUpdated(XRInputSubsystem subsystem) => RefreshTracking();

        private void OnDisplayFocusChanged(bool focused)
        {
            if (focused) RefreshTracking();
        }

        private void WatchTrackingLifecycle()
        {
            if (inputSubsystem == null || !inputSubsystem.running)
            {
                var previous = inputSubsystem;
                if (previous != null) previous.trackingOriginUpdated -= OnTrackingOriginUpdated;
                SubsystemManager.GetSubsystems(inputSubsystems);
                inputSubsystem = inputSubsystems.Find(subsystem => subsystem.running);
                if (inputSubsystem != null)
                {
                    inputSubsystem.trackingOriginUpdated += OnTrackingOriginUpdated;
                    if (inputSubsystem != previous) RefreshTracking();
                }
            }
            if (displaySubsystem == null || !displaySubsystem.running)
            {
                var previous = displaySubsystem;
                if (previous != null) previous.displayFocusChanged -= OnDisplayFocusChanged;
                SubsystemManager.GetSubsystems(displaySubsystems);
                displaySubsystem = displaySubsystems.Find(subsystem => subsystem.running);
                if (displaySubsystem != null)
                {
                    displaySubsystem.displayFocusChanged += OnDisplayFocusChanged;
                    if (displaySubsystem != previous) RefreshTracking();
                }
            }
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (head.TryGetFeatureValue(CommonUsages.userPresence, out bool present))
            {
                if (present && headsetWasAbsent) RefreshTracking();
                headsetWasAbsent = !present;
            }
            else if (headsetWasAbsent)
            {
                headsetWasAbsent = false;
                RefreshTracking();
            }
        }

        private void WatchHeadPose(bool tracked)
        {
            float now = Time.realtimeSinceStartup;
            if (tracked && (!headTrackedLastFrame || now - lastPoseUpdate > .75f)) RefreshTracking();
            if (tracked)
            {
                lastPoseUpdate = now;
            }
            headTrackedLastFrame = tracked;
        }

        private bool ReadHeadPose()
        {
            bool positionTracked = false, rotationTracked = false;
            Vector3 position = questCamera.transform.localPosition;
            Quaternion rotation = questCamera.transform.localRotation;
            InputTracking.GetNodeStates(nodeStates);
            foreach (var state in nodeStates)
            {
                if (state.nodeType != XRNode.Head || !state.tracked) continue;
                if (state.TryGetPosition(out var trackedPosition))
                { position = trackedPosition; positionTracked = true; }
                if (state.TryGetRotation(out var trackedRotation))
                { rotation = trackedRotation; rotationTracked = true; }
            }
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            bool deviceTracked = head.isValid &&
                (!head.TryGetFeatureValue(CommonUsages.isTracked, out bool isTracked) || isTracked);
            if (!positionTracked && deviceTracked && head.TryGetFeatureValue(CommonUsages.devicePosition, out var headPosition))
            { position = headPosition; positionTracked = true; }
            if (!rotationTracked && deviceTracked && head.TryGetFeatureValue(CommonUsages.deviceRotation, out var headRotation))
            { rotation = headRotation; rotationTracked = true; }
            // Presence can remain stale when the runtime replaces its head device. Pose validity
            // determines whether the tracking origin can be updated; presence is a refresh signal.
            if (!positionTracked || !rotationTracked || float.IsNaN(position.sqrMagnitude) ||
                float.IsInfinity(position.sqrMagnitude) || !(Mathf.Abs(Quaternion.Dot(rotation, rotation) - 1f) < .1f))
                return false;
            questCamera.transform.SetLocalPositionAndRotation(position, rotation.normalized);
            return true;
        }

        private void UpdateHeadPoseBeforeRender()
        {
            if (!(Application.isEditor && previewInEditor) && questCamera != null) ReadHeadPose();
        }

        private bool LeftControllerMenuPressed()
        {
            InputDevices.GetDevicesAtXRNode(XRNode.LeftHand, leftControllers);
            foreach (var controller in leftControllers)
            {
                if (!controller.isValid ||
                    (controller.characteristics & InputDeviceCharacteristics.HandTracking) != 0 ||
                    (controller.characteristics & InputDeviceCharacteristics.Controller) == 0) continue;
                if (controller.TryGetFeatureValue(CommonUsages.menuButton, out bool pressed) && pressed) return true;
            }
            foreach (var device in InputSystem.devices)
            {
                if (device is not UnityEngine.XR.OpenXR.Features.Interactions.OculusTouchControllerProfile.OculusTouchController touch)
                    continue;
                foreach (var usage in touch.usages)
                    if (usage == UnityEngine.InputSystem.CommonUsages.LeftHand && touch.menu.isPressed) return true;
            }
            return false;
        }

        private void Update()
        {
            if (Application.isEditor && previewInEditor) UpdatePreviewPose();
            else
            {
                WatchTrackingLifecycle();
                WatchHeadPose(ReadHeadPose());
            }
            ApplyTrackingRefresh();
            bool connected = Unity.Netcode.NetworkManager.Singleton != null &&
                Unity.Netcode.NetworkManager.Singleton.IsConnectedClient;
            string scene = SceneManager.GetActiveScene().name;
            bool inLobby = scene == "Bootstrap";
            if (inLobby) gameMenuOpen = false;
<<<<<<< Updated upstream
            bool menuPressed = LeftControllerMenuPressed();
            if (menuPressed && !previousMenuPressed && !inLobby && connected) gameMenuOpen = !gameMenuOpen;
=======
            if (!connected || inLobby) ClearGameResult();
            bool showResult = resultActive && connected && !inLobby;
            bool menuPressed = LeftMenuButtonPressed();
            if (menuPressed && !previousMenuPressed && !inLobby && connected && !showResult) gameMenuOpen = !gameMenuOpen;
>>>>>>> Stashed changes
            previousMenuPressed = menuPressed;
            panel.SetActive(!connected);
            mapPanel.SetActive(inLobby && connected);
            gamePanel.SetActive(scene == "JumpMap" && connected && gameMenuOpen && !showResult);
            testPanel.SetActive(scene == "TestRoom" && connected && gameMenuOpen && !showResult);
            puzzlePanel.SetActive(scene == "PuzzleStation" && connected && gameMenuOpen && !showResult);
            battlePanel.SetActive(scene == "BattleArena" && connected && gameMenuOpen && !showResult);
            resultPanel.SetActive(showResult);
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
<<<<<<< Updated upstream
            if ((scene == "PuzzleStation" || scene == "BattleArena") && connected && !gameMenuOpen)
=======
            if ((scene == "JumpMap" || scene == "PuzzleStation" || scene == "BattleArena") && connected && !IsGameMenuOpen)
>>>>>>> Stashed changes
            {
                HidePointer(leftPointer);
                HidePointer(rightPointer);
                HidePointer(leftHandPointer);
                HidePointer(rightHandPointer);
                return;
            }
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
            if (key == "RESUME") gameMenuOpen = false;
            else if (key == "CONNECT")
            {
                if (System.Net.IPAddress.TryParse(address, out var ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                { session.HostAddress = address; session.StartClient(); }
                else statusLabel.text = "Invalid IPv4 address";
            }
            else if (key == "STOP") session.Stop();
            else if (key == "JUMP MAP" || key == "PUZZLE" || key == "BATTLE" || key == "TEST ROOM" || key == "RESTART" || key == "MAP SELECT" ||
                     key == "START GAME" || key == "RESET GAME")
            {
                bool sent = false;
                foreach (var player in FindObjectsByType<CoopPlayer>())
                    if (player.IsSpawned && player.IsOwner && player.Role == CoopPlayer.PlayerRole.VR)
                    {
                        if (key == "START GAME" || key == "RESET GAME")
                            player.RequestGameActionRpc(key == "START GAME");
                        else
                        {
                            string target = key == "RESTART" ? SceneManager.GetActiveScene().name :
                                key == "MAP SELECT" ? "Bootstrap" : key == "TEST ROOM" ? "TestRoom" :
                                key == "PUZZLE" ? "PuzzleStation" : key == "BATTLE" ? "BattleArena" : "JumpMap";
                            player.RequestSceneRpc(target, key == "RESTART");
                            gameMenuOpen = false;
                        }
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
