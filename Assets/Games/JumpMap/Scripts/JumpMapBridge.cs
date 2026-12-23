using System.Collections;
using Unity.Netcode;
using UnityEngine;
using Semicolon.Core;

namespace Semicolon.Games.JumpMap
{
    // The host owns the walkable hands, the assistance station, and completion.
    [DefaultExecutionOrder(-30)]
    public sealed class JumpMapBridge : NetworkBehaviour
    {
        private const float HandScale = 4.5f;
        private const float HandSizeMultiplier = 2f;
        private const float MaxHandDistance = 8f;
        private const float HandTimeout = .75f;
        private const float FollowDistance = 1.7f;
        private const float FollowHeight = .85f;
        private const float FollowInterval = .7f;
        [SerializeField] private Transform bridge;
        private static readonly Vector3 StartPosition = new(1f, 1f, -7.5f);
        private Vector3 worldStartPosition;

        private readonly NetworkVariable<bool> completed = new();
        private readonly NetworkVariable<Vector3> handAnchor = new();
        private readonly NetworkVariable<Vector3> stationEye = new();
        private readonly NetworkVariable<Quaternion> stationRotation = new(Quaternion.identity);
        private readonly NetworkVariable<int> stationRevision = new();
        private readonly NetworkVariable<float> stationScale = new(HandScale);
        private readonly NetworkVariable<Vector2> handHalfArea = new(new Vector2(MaxHandDistance, MaxHandDistance));
        private readonly NetworkVariable<Quaternion> handAreaRotation = new(Quaternion.identity);

        private sealed class HandState
        {
            public QuestHandVisual visual;
            public readonly Vector3[] offsets = new Vector3[QuestHandVisual.JointCount];
            public Vector3 position;
            public Quaternion rotation = Quaternion.identity;
            public Vector3 renderedPosition;
            public Quaternion renderedRotation = Quaternion.identity;
            public bool visible, solid;
            public bool rendered;
            public void Clear() { visible = solid = rendered = false; visual?.SetVisible(false); }
        }

        private readonly HandState left = new(), right = new();
        private readonly JumpMapAssistanceRoute route = new();
        private readonly Vector3[] localLeft = new Vector3[QuestHandVisual.JointCount];
        private readonly Vector3[] localRight = new Vector3[QuestHandVisual.JointCount];
        private CoopPlayer pcPlayer;
        private QuestConnectionPanel questPanel;
        private Camera questCamera;
        private Transform questRig;
        private Vector3 oldRigPosition, oldRigScale;
        private Quaternion oldRigRotation;
        private GameObject handLink, startMarker, finishMarker, fadeScreen;
        private Material whiteHandMaterial, startMaterial, finishMaterial, fadeMaterial;
        private Collider handLinkCollider;
        private Renderer fadeRenderer;
        private Coroutine stationTransition;
        private JumpMapSection pendingSection, currentSection;
        private int observedStation = -1, observedTracking = -1;
        private int routeIndex = -1;
        private bool pcPlacedAtStart;
        private Vector3 lastFollowFeet;
        private float lastStationMove;
        private JumpMapFinish finishTrigger;
        private float nextHandSendTime, lastHandUpdateTime;

        public override void OnNetworkSpawn()
        {
            // The former grab-and-move test bridge is no longer gameplay.
            if (bridge != null) bridge.gameObject.SetActive(false);
            worldStartPosition = StartPosition;
            foreach (var root in gameObject.scene.GetRootGameObjects())
                if (root.name == "Tower Foundation")
                {
                    worldStartPosition = root.transform.TransformPoint(StartPosition);
                    break;
                }
            Physics.SyncTransforms();
            route.FindTower(gameObject.scene);
            foreach (var root in gameObject.scene.GetRootGameObjects())
                if (root.TryGetComponent<JumpMapFinish>(out var finish))
                {
                    finishTrigger = finish;
                    finish.ConfigureLanding(route.TopLanding);
                    break;
                }
            Physics.SyncTransforms();
            CreateGoalMarkers();
            if (IsServer)
            {
                completed.Value = false;
                stationRevision.Value = 0;
                CreatePcHands();
                Physics.SyncTransforms();
                route.Build(gameObject.scene);
            }
            BindQuestRig();
        }

        private void BindQuestRig()
        {
            if (IsServer || Application.platform != RuntimePlatform.Android || questCamera != null) return;
            questPanel = QuestConnectionPanel.Instance;
            if (questPanel == null || questPanel.ViewCamera == null) return;
            questPanel.HandVisualScale = HandSizeMultiplier;
            questCamera = questPanel.ViewCamera;
            questRig = questCamera.transform.parent;
            oldRigPosition = questRig.position;
            oldRigRotation = questRig.rotation;
            oldRigScale = questRig.localScale;
            CreateFadeScreen();
            // The host station can arrive several frames after the rig is bound.
            Vector3 feet = worldStartPosition - Vector3.up * .5f;
            if (!route.TryView(feet, Vector3.forward, feet, HandScale, false, out initialEye, out initialFacing))
            {
                initialEye = route.ClampEye(feet + Vector3.up * 1.6f, feet);
                initialFacing = Quaternion.identity;
            }
            ApplyStation();
            Application.onBeforeRender += ConstrainEye;
        }

        public override void OnNetworkDespawn()
        {
            Application.onBeforeRender -= ConstrainEye;
            if (questPanel != null)
            {
                questPanel.GameMessage = null;
                questPanel.HandVisualScale = 1f;
            }
            if (stationTransition != null) StopCoroutine(stationTransition);
            if (questRig != null)
            {
                questRig.localScale = oldRigScale;
                questRig.SetPositionAndRotation(oldRigPosition, oldRigRotation);
                QuestHandInput.Refresh();
            }
            left.visual?.Destroy();
            right.visual?.Destroy();
            if (handLink != null) Destroy(handLink);
            if (whiteHandMaterial != null) Destroy(whiteHandMaterial);
            if (fadeScreen != null) Destroy(fadeScreen);
            if (fadeMaterial != null) Destroy(fadeMaterial);
            if (startMarker != null) Destroy(startMarker);
            if (finishMarker != null) Destroy(finishMarker);
            if (startMaterial != null) Destroy(startMaterial);
            if (finishMaterial != null) Destroy(finishMaterial);
        }

        private void Update()
        {
            if (!IsSpawned) return;
            if (IsServer)
            {
                UpdateHost();
                return;
            }
            BindQuestRig();
            if (questPanel != null) questPanel.GameMessage = completed.Value ? "GOAL! PC reached the finish" : null;
            if (questRig == null || stationRevision.Value == 0) return;
            if (!questPanel.IsHeadTracked) return;
            if (observedStation < 0)
            {
                ApplyStation();
                observedStation = stationRevision.Value;
                observedTracking = questPanel.TrackingRevision;
            }
            if (stationTransition == null &&
                (observedStation != stationRevision.Value ||
                 questPanel.IsHeadTracked && observedTracking != questPanel.TrackingRevision))
            {
                observedStation = stationRevision.Value;
                observedTracking = questPanel.TrackingRevision;
                stationTransition = StartCoroutine(FadeToStation());
            }
            if (stationTransition == null) SendHandTracking();
        }

        private void UpdateHost()
        {
            if (pcPlayer == null)
                foreach (var player in FindObjectsByType<CoopPlayer>())
                    if (player.IsOwner && player.Role == CoopPlayer.PlayerRole.PC) { pcPlayer = player; break; }
            if (pcPlayer != null && (!pcPlacedAtStart || pcPlayer.transform.position.y < -5f))
            {
                PlacePcAtStart();
                pcPlacedAtStart = true;
                currentSection = pendingSection = null;
                routeIndex = -1;
                UpdateAutomaticStation(true);
            }
            if (pcPlayer == null) return;
            var support = FindPcSupport();
            if (pendingSection != null && support == null)
            {
                currentSection = pendingSection;
                pendingSection = null;
                routeIndex = -1;
                Transform target = currentSection.HandTarget;
                Transform station = currentSection.VrStation;
                Vector3 anchor = target != null ? target.position : PcFeet();
                float scale = Mathf.Clamp(currentSection.HandMotionScale * HandScale / 2f, 1f, 12f);
                Vector3 eye = route.ClampEye(station.position, PcFeet());
                Vector3 direction = Vector3.ProjectOnPlane(anchor-PcFeet(),Vector3.up);
                if (direction.sqrMagnitude<.01f) direction=pcPlayer.transform.forward;
                if (JumpMapAssistanceRoute.IsBesidePath(eye,PcFeet(),direction) && route.IsSafeView(eye, PcFeet()))
                    SetStation(anchor, station.rotation, eye, scale);
                else if (route.TryView(anchor, direction, PcFeet(), scale, true, out eye, out var rotation))
                    SetStation(anchor, rotation, eye, scale);
            }
            else if (support == null && pcPlayer.IsGrounded) UpdateAutomaticStation(false);

            if (Time.time - lastHandUpdateTime > (support != null ? 1.5f : HandTimeout))
            {
                left.Clear();
                right.Clear();
            }
            ApplyHandPlatforms(support);
        }

        private void UpdateAutomaticStation(bool force)
        {
            Vector3 feet = PcFeet();
            if (currentSection != null)
            {
                Vector3 delta = feet - handAnchor.Value;
                if (delta.sqrMagnitude <= MaxHandDistance * MaxHandDistance && Mathf.Abs(delta.y) <= 3.5f) return;
                currentSection = null;
                force = true;
            }
            Collider ground = null;
            if (Physics.Raycast(feet + Vector3.up * .2f, Vector3.down, out var hit, .6f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) ground = hit.collider;
            if (routeIndex >= 0)
            {
                // Keep both hands and the camera stable on the departure platform and while crossing.
                // Landing on another solid platform (including falling back) releases the old station.
                if (!ground || JumpMapAssistanceRoute.SamePlatform(ground, route[routeIndex].From)) return;
                routeIndex = -1;
                force = true;
            }
            int next = route.FindOutgoing(ground);
            Vector3 moved = feet - lastFollowFeet;
            Vector3 direction = next >= 0 ? route.DirectionFrom(next, feet) :
                Vector3.ProjectOnPlane(moved, Vector3.up).sqrMagnitude > .25f ? moved : pcPlayer.transform.forward;
            if (next >= 0 && route[next].RequiresHelp)
            {
                var station = route[next];
                if (route.TryView(station.Anchor, direction, feet, station.Scale, true, out var eye, out var rotation))
                {
                    routeIndex = next;
                    SetStation(station.Anchor, rotation, eye, station.Scale);
                    return;
                }
            }
            bool beside = JumpMapAssistanceRoute.IsBesidePath(stationEye.Value, feet, direction);
            if (!force && stationRevision.Value != 0 && beside && route.IsSafeView(stationEye.Value, feet) &&
                (Time.time - lastStationMove < FollowInterval ||
                 (Vector3.ProjectOnPlane(moved, Vector3.up).sqrMagnitude < FollowDistance * FollowDistance &&
                  Mathf.Abs(moved.y) < FollowHeight))) return;
            if (route.TryView(feet, direction, feet, HandScale, false, out var followEye, out var facing))
            {
                lastFollowFeet = feet;
                SetStation(feet, facing, followEye, HandScale);
            }
        }

        private Vector3 initialEye;
        private Quaternion initialFacing;

        // Keep the previous viewpoint until the fade has fully covered the switch.
        private Vector3 appliedEye;

        private void ApplyStation()
        {
            bool ready = stationRevision.Value > 0 && route.InsideTower(stationEye.Value);
            Quaternion facing = ready ? stationRotation.Value : initialFacing;
            questRig.localScale = oldRigScale * (ready ? stationScale.Value : 1f);
            questRig.rotation = facing * Quaternion.Euler(0f, -questCamera.transform.localEulerAngles.y, 0f);
            appliedEye = ready ? stationEye.Value : initialEye;
            questRig.position += appliedEye - questCamera.transform.position;
            QuestHandInput.Refresh();
        }

        private void LateUpdate() => ConstrainEye();

        private void ConstrainEye()
        {
            if (!questRig || !questCamera || !IsSpawned) return;
            Vector3 eye = questCamera.transform.position;
            Vector3 target = appliedEye;
            // A delayed floor-origin pose is multiplied by the hand scale.
            // At 4.5x tracking scale even a small lean can put the viewer in the jump lane.
            Vector3 lean = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(eye - target, Vector3.up), .65f);
            Vector3 safe = route.ClampEye(target + lean + Vector3.up * (eye.y - target.y), target);
            if (observedStation < 0 || Mathf.Abs(eye.y - target.y) > 2.5f)
                safe = target;
            questRig.position += safe - eye;
        }

        private Vector3 PcFeet()
        {
            var motor = pcPlayer.GetComponent<CharacterController>();
            return pcPlayer.transform.TransformPoint(motor.center - Vector3.up * motor.height * .5f);
        }

        private void PlacePcAtStart()
        {
            var motor = pcPlayer.GetComponent<CharacterController>();
            motor.enabled = false;
            Vector3 position = worldStartPosition;
            if (Physics.Raycast(position, Vector3.down, out var ground, motor.height, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                position.y = Mathf.Max(position.y, ground.point.y + motor.height * .5f - motor.center.y + motor.skinWidth);
            pcPlayer.transform.SetPositionAndRotation(position, Quaternion.identity);
            pcPlayer.ResetMovement();
            motor.enabled = true;
        }

        public void EnterSection(JumpMapSection section, CoopPlayer player)
        {
            if (!IsServer || section == null || section.VrStation == null || section.SectionIndex < 0 ||
                section.gameObject.scene != gameObject.scene || player == null || !player.IsSpawned ||
                player.Role != CoopPlayer.PlayerRole.PC || player.OwnerClientId != NetworkManager.ServerClientId ||
                section == currentSection) return;
            pendingSection = section;
        }

        private void SetStation(Vector3 anchor, Quaternion facing, Vector3 eye, float scale)
        {
            left.Clear();
            right.Clear();
            if (handLink != null) handLink.SetActive(false);
            handAnchor.Value = anchor;
            var yaw = Quaternion.Euler(0f, facing.eulerAngles.y, 0f);
            stationRotation.Value = yaw;
            stationScale.Value = scale;
            handHalfArea.Value = currentSection != null ? currentSection.HandAreaHalfSize : new Vector2(MaxHandDistance, MaxHandDistance);
            handAreaRotation.Value = currentSection != null && currentSection.HandTarget != null
                ? Quaternion.Euler(0f, currentSection.HandTarget.eulerAngles.y, 0f) : Quaternion.identity;
            stationEye.Value = eye;
            stationRevision.Value++;
            lastStationMove = Time.time;
            lastHandUpdateTime = 0f;
            Debug.Log($"JumpMap assistance station {stationRevision.Value}: eye={eye}, gap={anchor}");
        }

        private IEnumerator FadeToStation()
        {
            if (fadeRenderer != null) fadeRenderer.enabled = true;
            for (float t = 0; t < .18f; t += Time.unscaledDeltaTime)
            {
                SetFade(Mathf.Clamp01(t / .18f));
                yield return null;
            }
            SetFade(1f);
            ApplyStation();
            observedStation = stationRevision.Value;
            observedTracking = questPanel.TrackingRevision;
            yield return new WaitForSecondsRealtime(.08f);
            for (float t = 0; t < .18f; t += Time.unscaledDeltaTime)
            {
                SetFade(1f - Mathf.Clamp01(t / .18f));
                yield return null;
            }
            SetFade(0f);
            if (fadeRenderer != null) fadeRenderer.enabled = false;
            stationTransition = null;
        }

        private void CreateFadeScreen()
        {
            var source = Resources.Load<Material>("QuestPanelBase");
            if (source == null || questCamera == null) return;
            fadeMaterial = new Material(source);
            fadeMaterial.renderQueue = 4200;
            fadeScreen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fadeScreen.name = "Assistance station fade";
            fadeScreen.transform.SetParent(questCamera.transform, false);
            fadeScreen.transform.localPosition = new Vector3(0, 0, .3f);
            fadeScreen.transform.localScale = new Vector3(2f, 2f, 1f);
            var collider = fadeScreen.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            fadeRenderer = fadeScreen.GetComponent<Renderer>();
            fadeRenderer.sharedMaterial = fadeMaterial;
            fadeRenderer.enabled = false;
            SetFade(0f);
        }

        private void SetFade(float alpha)
        {
            if (fadeMaterial != null) fadeMaterial.SetColor("_BaseColor", new Color(0f, 0f, 0f, alpha));
        }

        private void CreatePcHands()
        {
            var source = bridge != null ? bridge.GetComponent<Renderer>()?.sharedMaterial : null;
            if (source == null) source = Resources.Load<Material>("QuestPanelBase");
            whiteHandMaterial = new Material(source);
            whiteHandMaterial.SetColor("_BaseColor", Color.white);
            left.visual = new QuestHandVisual("VR left hand", null, whiteHandMaterial, true);
            right.visual = new QuestHandVisual("VR right hand", null, whiteHandMaterial, true);
            handLink = GameObject.CreatePrimitive(PrimitiveType.Cube);
            handLink.name = "Joined fingertips";
            handLink.layer = 2;
            handLink.GetComponent<Renderer>().sharedMaterial = whiteHandMaterial;
            handLinkCollider = handLink.GetComponent<Collider>();
            var body = handLink.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            handLink.SetActive(false);
        }

        private void SendHandTracking()
        {
            if (Time.time < nextHandSendTime) return;
            nextHandSendTime = Time.time + .05f;
            bool menu = questPanel.IsGameMenuOpen;
            bool l = ReadWorldHand(true, localLeft, out Pose lp, out bool ls);
            bool r = ReadWorldHand(false, localRight, out Pose rp, out bool rs);
            UpdateHandsRpc(observedStation, menu, l, ls, lp.position, lp.rotation, localLeft,
                r, rs, rp.position, rp.rotation, localRight);
        }

        private bool ReadWorldHand(bool isLeft, Vector3[] offsets, out Pose world, out bool solid)
        {
            world = default;
            solid = false;
            if (!QuestHandVisual.TryRead(isLeft, offsets, out Pose palm)) return false;
            world = new Pose(questRig.TransformPoint(palm.position), questRig.rotation * palm.rotation);
            if (!InsideHandArea(world.position)) return false;
            if (QuestHandInput.TryGetPalm(isLeft, out _, out bool pinch)) solid = !pinch;
            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone, Delivery = RpcDelivery.Unreliable)]
        private void UpdateHandsRpc(int revision, bool menu,
            bool l, bool ls, Vector3 lp, Quaternion lr, Vector3[] lo,
            bool r, bool rs, Vector3 rp, Quaternion rr, Vector3[] ro, RpcParams rpc = default)
        {
            ulong id = rpc.Receive.SenderClientId;
            if (!IsServer || id == NetworkManager.ServerClientId || revision != stationRevision.Value ||
                !NetworkManager.ConnectedClients.TryGetValue(id, out var client) || !client.PlayerObject ||
                !client.PlayerObject.TryGetComponent<CoopPlayer>(out var player) ||
                player.Role != CoopPlayer.PlayerRole.VR || player.OwnerClientId != id) return;
            float now = Time.time;
            if (lastHandUpdateTime > 0f && now - lastHandUpdateTime < .025f) return;
            float maxStep = 22f * Mathf.Clamp(now - lastHandUpdateTime, .04f, .2f);
            lastHandUpdateTime = now;
            // Opening an in-game menu temporarily holds the current walking surface.
            if (menu) return;
            ReadRemoteHand(left, l, ls, lp, lr, lo, maxStep);
            ReadRemoteHand(right, r, rs, rp, rr, ro, maxStep);
        }

        private void ReadRemoteHand(HandState hand, bool tracked, bool solid, Vector3 position,
            Quaternion rotation, Vector3[] offsets, float maxStep)
        {
            if (!tracked)
            {
                hand.visible = hand.solid = hand.rendered = false;
                return;
            }
            if (!ValidHand(position, rotation, offsets)) { hand.Clear(); return; }
            hand.position = hand.visible ? Vector3.MoveTowards(hand.position, position, maxStep) : position;
            hand.rotation = rotation.normalized;
            System.Array.Copy(offsets, hand.offsets, QuestHandVisual.JointCount);
            hand.visible = true;
            hand.solid = solid;
        }

        private bool ValidHand(Vector3 position, Quaternion rotation, Vector3[] offsets)
        {
            if (!Finite(position) || !InsideHandArea(position) ||
                !Finite(rotation.x) || !Finite(rotation.y) || !Finite(rotation.z) || !Finite(rotation.w) ||
                Mathf.Abs(Quaternion.Dot(rotation, rotation) - 1f) > .2f ||
                offsets == null || offsets.Length != QuestHandVisual.JointCount) return false;
            for (int i = 0; i < offsets.Length; i++)
                if (!Finite(offsets[i]) || offsets[i].sqrMagnitude > .16f ||
                    (i % 4 != 0 && Vector3.Distance(offsets[i], offsets[i - 1]) > .14f)) return false;
            return true;
        }

        private bool InsideHandArea(Vector3 position)
        {
            Vector3 local = Quaternion.Inverse(handAreaRotation.Value) * (position - handAnchor.Value);
            Vector2 size = handHalfArea.Value;
            return local.sqrMagnitude <= MaxHandDistance * MaxHandDistance &&
                Mathf.Abs(local.x) <= Mathf.Max(.1f, size.x) && Mathf.Abs(local.z) <= Mathf.Max(.1f, size.y);
        }

        private static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private void ApplyHandPlatforms(Collider support)
        {
            if (left.visual == null) return;
            Vector3 feet = PcFeet();
            Vector3 supportLocal = support != null ? support.transform.InverseTransformPoint(feet) : Vector3.zero;
            ApplyHand(left);
            ApplyHand(right);
            ApplyHandLink();
            Physics.SyncTransforms();
            if (support != null && support.enabled && support.gameObject.activeInHierarchy)
            {
                Vector3 carry = support.transform.TransformPoint(supportLocal) - feet;
                if (carry.sqrMagnitude > .000001f && carry.sqrMagnitude < 1.21f)
                    pcPlayer.CarryByPlatform(carry);
            }
        }

        private void ApplyHand(HandState hand)
        {
            if (hand.visible)
            {
                hand.renderedPosition = hand.rendered ? Vector3.MoveTowards(hand.renderedPosition, hand.position, 22f * Time.deltaTime) : hand.position;
                hand.renderedRotation = hand.rendered ? Quaternion.Slerp(hand.renderedRotation, hand.rotation, Time.deltaTime * 20f) : hand.rotation;
            }
            hand.visual.Apply(hand.renderedPosition, hand.renderedRotation, hand.offsets, stationScale.Value * HandSizeMultiplier, hand.visible, hand.solid);
            hand.rendered = hand.visible;
        }

        private void ApplyHandLink()
        {
            if (!left.visible || !left.solid || !right.visible || !right.solid)
            { handLink.SetActive(false); return; }
            // Only fill the short seam between palms or fingertips that are actually touching.
            Vector3 a = left.renderedPosition, b = right.renderedPosition;
            float nearest = (a - b).sqrMagnitude;
            float scale = stationScale.Value * HandSizeMultiplier;
            for (int i = 0; i < 5; i++)
                for (int j = 0; j < 5; j++)
                {
                    Vector3 p = left.renderedPosition + left.renderedRotation * (left.offsets[i * 4 + 3] * scale);
                    Vector3 q = right.renderedPosition + right.renderedRotation * (right.offsets[j * 4 + 3] * scale);
                    float distance = (p - q).sqrMagnitude;
                    if (distance < nearest) { nearest = distance; a = p; b = q; }
                }
            float palmDistance = scale * .115f;
            float seamDistance = scale * .06f;
            bool closePalms = (left.renderedPosition - right.renderedPosition).sqrMagnitude < palmDistance * palmDistance;
            bool connected = (nearest <= seamDistance * seamDistance || closePalms) && Mathf.Abs(a.y - b.y) <= scale * .04f;
            handLink.SetActive(connected);
            if (!connected) return;
            Vector3 delta = Vector3.ProjectOnPlane(b - a, Vector3.up);
            handLink.transform.SetPositionAndRotation((a + b) * .5f,
                delta.sqrMagnitude > .001f ? Quaternion.LookRotation(delta.normalized) : Quaternion.identity);
            handLink.transform.localScale = new Vector3(scale * .087f, scale * .016f, delta.magnitude + scale * .027f);
        }

        private Collider FindPcSupport()
        {
            if (pcPlayer == null || left.visual == null) return null;
            var motor = pcPlayer.GetComponent<CharacterController>();
            if (!motor.enabled) return null;
            Vector3 origin = PcFeet() + Vector3.up * .25f;
            if (Physics.Raycast(origin, Vector3.down, out var hit, .45f, ~0, QueryTriggerInteraction.Ignore) &&
                IsHandSupport(hit.collider)) return hit.collider;
            if (Physics.SphereCast(origin, .14f, Vector3.down, out hit, .35f, ~0, QueryTriggerInteraction.Ignore) &&
                IsHandSupport(hit.collider)) return hit.collider;
            return null;
        }

        private bool IsHandSupport(Collider collider) => left.visual.Owns(collider) ||
            right.visual.Owns(collider) || collider == handLinkCollider;

        private void CreateGoalMarkers()
        {
            var source = bridge != null ? bridge.GetComponent<Renderer>()?.sharedMaterial : null;
            if (source == null && route.TopLanding != null) source = route.TopLanding.GetComponent<Renderer>()?.sharedMaterial;
            if (source == null) source = Resources.Load<Material>("QuestPanelBase");
            if (source == null) return;
            startMaterial = new Material(source);
            finishMaterial = new Material(source);
            startMaterial.SetColor("_BaseColor", new Color(.12f, .9f, .3f));
            finishMaterial.SetColor("_BaseColor", new Color(1f, .85f, .1f));
            Vector3 markerPosition = worldStartPosition;
            if (Physics.Raycast(markerPosition, Vector3.down, out var ground, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                markerPosition.y = ground.point.y + .05f;
            startMarker = CreateMarker("START marker", markerPosition, startMaterial);
            if (finishTrigger != null)
                finishMarker = CreateMarker("GOAL marker", finishTrigger.MarkerPosition, finishMaterial);
        }

        private static GameObject CreateMarker(string name, Vector3 position, Material material)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = name;
            marker.transform.position = position;
            marker.transform.localScale = new Vector3(1.25f, .035f, 1.25f);
            marker.GetComponent<Renderer>().sharedMaterial = material;
            var collider = marker.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            return marker;
        }

        public void TryFinish(Collider other, Collider landing = null)
        {
            if (!IsServer || completed.Value) return;
            var player = other.GetComponentInParent<CoopPlayer>();
            if (player == null || !player.IsSpawned || player.Role != CoopPlayer.PlayerRole.PC) return;
            if (landing != null)
            {
                var motor = player.GetComponent<CharacterController>();
                Vector3 feet = player.transform.TransformPoint(motor.center - Vector3.up * motor.height * .5f);
                if (!player.IsGrounded || !Physics.Raycast(feet + Vector3.up * .2f, Vector3.down, out var hit, .6f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider != landing) return;
            }
            completed.Value = true;
        }

        private void OnGUI()
        {
            if (!IsSpawned || !IsServer) return;
            GUI.Label(new Rect(20, 20, 700, 32), completed.Value ? "Jump Map complete!" :
                "WASD / Space / Shift  -  Walk across your partner's hands.");
        }
    }
}
