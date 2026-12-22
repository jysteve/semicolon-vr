using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR.Hands;
using Semicolon.Core;

namespace Semicolon.Games.JumpMap
{
    // Scene NetworkObject: the host owns bridge position and completion.
    public sealed class JumpMapBridge : NetworkBehaviour
    {
        private static readonly XRHandJointID[,] FingerJoints =
        {
            { XRHandJointID.ThumbMetacarpal, XRHandJointID.ThumbProximal, XRHandJointID.ThumbDistal, XRHandJointID.ThumbTip },
            { XRHandJointID.IndexProximal, XRHandJointID.IndexIntermediate, XRHandJointID.IndexDistal, XRHandJointID.IndexTip },
            { XRHandJointID.MiddleProximal, XRHandJointID.MiddleIntermediate, XRHandJointID.MiddleDistal, XRHandJointID.MiddleTip },
            { XRHandJointID.RingProximal, XRHandJointID.RingIntermediate, XRHandJointID.RingDistal, XRHandJointID.RingTip },
            { XRHandJointID.LittleProximal, XRHandJointID.LittleIntermediate, XRHandJointID.LittleDistal, XRHandJointID.LittleTip }
        };
        private const float FingerVisualScale = 3.5f;

        private sealed class HandVisual
        {
            public GameObject root;
            public Transform[,] segments = new Transform[5, 3];
        }

        [SerializeField] private Transform bridge;
        [SerializeField] private Collider grabHandle;
        [SerializeField] private float parkedX = 8f;
        [SerializeField] private float connectedX = 0f;
        [SerializeField] private float bridgeY = 0.25f;
        private readonly NetworkVariable<float> bridgeX = new(8f);
        private readonly NetworkVariable<bool> completed = new(false);
        private readonly NetworkVariable<Vector3> leftPalmPosition = new(new Vector3(0f, .375f, 4f));
        private readonly NetworkVariable<Vector3> rightPalmPosition = new(new Vector3(0f, .375f, 7f));
        private readonly NetworkVariable<bool> leftPalmActive = new(false);
        private readonly NetworkVariable<bool> rightPalmActive = new(false);
        private readonly NetworkVariable<bool> leftHandVisible = new(false);
        private readonly NetworkVariable<bool> rightHandVisible = new(false);
        private readonly NetworkVariable<int> activeSection = new(-1);
        private bool leftGrabbing, rightGrabbing;
        private Camera questCamera;
        private Transform questRig;
        private Vector3 oldRigPosition;
        private Quaternion oldRigRotation;
        private float lastMoveTime;
        private Semicolon.Core.CoopPlayer pcPlayer;
        private LineRenderer leftHandRay, rightHandRay;
        private Material handRayMaterial;
        private Material palmMaterial;
        private GameObject leftPalmPlatform, rightPalmPlatform, handSpan;
        private Collider leftPalmCollider, rightPalmCollider, handSpanCollider;
        private float nextHandSendTime;
        private float lastHandUpdateTime;
        private bool pcPlacedAtStart;
        private QuestConnectionPanel questPanel;
        private GameObject startMarker, finishMarker;
        private Material startMaterial, finishMaterial;
        private Material whiteHandMaterial, fadeMaterial;
        private HandVisual leftHandVisual, rightHandVisual;
        private GameObject fadeScreen;
        private readonly Vector3[] leftFingerOffsets = new Vector3[20];
        private readonly Vector3[] rightFingerOffsets = new Vector3[20];
        private Quaternion leftFingerRotation = Quaternion.identity, rightFingerRotation = Quaternion.identity;
        private bool leftFingerPoseValid, rightFingerPoseValid;
        private float lastLeftFingerTime, lastRightFingerTime, nextFingerSendTime;
        private Renderer fadeRenderer;
        private Coroutine sectionTransition;
        private JumpMapSection pendingSection;
        private JumpMapSection currentSection;
        private int observedSection = -1;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                bridgeX.Value = parkedX;
                completed.Value = false;
                leftPalmActive.Value = false;
                rightPalmActive.Value = false;
                leftHandVisible.Value = false;
                rightHandVisible.Value = false;
                activeSection.Value = -1;
            }
            CreatePalmPlatforms();
            if (IsServer) CreatePcHandVisuals();
            CreateGoalMarkers();
            BindQuestRig();
            ApplyPosition();
        }

        private void BindQuestRig()
        {
            if (IsServer || Application.platform != RuntimePlatform.Android || questCamera != null) return;
            questPanel = QuestConnectionPanel.Instance;
            if (questPanel == null || questPanel.ViewCamera == null) return;
            questCamera = questPanel.ViewCamera;
            questRig = questCamera.transform.parent;
            oldRigPosition = questRig.position;
            oldRigRotation = questRig.rotation;
            questRig.SetPositionAndRotation(new Vector3(9.5f, 1.5f, 5.5f), Quaternion.Euler(0f, -90f, 0f));
            QuestHandInput.Refresh();
            foreach (var player in FindObjectsByType<CoopPlayer>())
                if (player.IsOwner && player.Role == CoopPlayer.PlayerRole.VR)
                    player.transform.position = new Vector3(9.5f, 0f, 5.5f);
            CreateFadeScreen();
            var baseMaterial = Resources.Load<Material>("QuestPanelBase");
            if (baseMaterial != null)
            {
                handRayMaterial = new Material(baseMaterial);
                handRayMaterial.SetColor("_BaseColor", new Color(.2f, .9f, 1f));
                leftHandRay = CreateHandRay("Left hand aim");
                rightHandRay = CreateHandRay("Right hand aim");
            }
        }

        public override void OnNetworkDespawn()
        {
            if (questPanel != null) questPanel.GameMessage = null;
            if (sectionTransition != null) StopCoroutine(sectionTransition);
            if (questRig != null)
            {
                questRig.SetPositionAndRotation(oldRigPosition, oldRigRotation);
                QuestHandInput.Refresh();
            }
            if (fadeScreen != null) Destroy(fadeScreen);
            if (fadeMaterial != null) Destroy(fadeMaterial);
            if (leftHandVisual != null) Destroy(leftHandVisual.root);
            if (rightHandVisual != null) Destroy(rightHandVisual.root);
            if (whiteHandMaterial != null) Destroy(whiteHandMaterial);
            if (leftHandRay != null) Destroy(leftHandRay.gameObject);
            if (rightHandRay != null) Destroy(rightHandRay.gameObject);
            if (handRayMaterial != null) Destroy(handRayMaterial);
            if (leftPalmPlatform != null) Destroy(leftPalmPlatform);
            if (rightPalmPlatform != null) Destroy(rightPalmPlatform);
            if (handSpan != null) Destroy(handSpan);
            if (palmMaterial != null) Destroy(palmMaterial);
            if (startMarker != null) Destroy(startMarker);
            if (finishMarker != null) Destroy(finishMarker);
            if (startMaterial != null) Destroy(startMaterial);
            if (finishMaterial != null) Destroy(finishMaterial);
        }

        private void Update()
        {
            if (!IsSpawned) return;
            BindQuestRig();
            ApplyPosition();
            ApplyPalmPlatforms();
            if (IsServer) ApplyPcHandVisuals();
            if (questPanel != null)
                questPanel.GameMessage = completed.Value ? "GOAL! PC reached the finish" : null;
            if (IsServer)
            {
                if (Time.time - lastHandUpdateTime > .3f)
                {
                    leftPalmActive.Value = false;
                    rightPalmActive.Value = false;
                    leftHandVisible.Value = false;
                    rightHandVisible.Value = false;
                }
                if (pcPlayer == null)
                    foreach (var player in FindObjectsByType<Semicolon.Core.CoopPlayer>())
                        if (player.IsOwner && player.Role == Semicolon.Core.CoopPlayer.PlayerRole.PC)
                            pcPlayer = player;
                if (pcPlayer != null && !pcPlacedAtStart)
                {
                    PlacePcAtStart();
                    pcPlacedAtStart = true;
                }
                if (pcPlayer != null && pcPlayer.transform.position.y < -5f)
                    PlacePcAtStart();
                if (pendingSection != null && FindPcSupport() == null)
                {
                    leftPalmActive.Value = false;
                    rightPalmActive.Value = false;
                    leftHandVisible.Value = false;
                    rightHandVisible.Value = false;
                    currentSection = pendingSection;
                    activeSection.Value = pendingSection.SectionIndex;
                    pendingSection = null;
                }
            }
            if (IsClient && !IsServer && questRig != null && activeSection.Value != observedSection)
            {
                observedSection = activeSection.Value;
                if (observedSection >= 0)
                    foreach (var section in FindObjectsByType<JumpMapSection>(FindObjectsSortMode.None))
                        if (section.SectionIndex == observedSection && section.VrStation != null)
                        {
                            currentSection = section;
                            if (sectionTransition != null) StopCoroutine(sectionTransition);
                            sectionTransition = StartCoroutine(FadeToSection(section.VrStation));
                            break;
                        }
            }
            if (IsClient && !IsServer && questCamera != null && sectionTransition == null)
            {
                SendPalmTracking();
                SendFingerTracking();
                if (completed.Value || (questPanel != null && questPanel.IsGameMenuOpen))
                {
                    leftGrabbing = rightGrabbing = false;
                    if (leftHandRay != null) leftHandRay.enabled = false;
                    if (rightHandRay != null) rightHandRay.enabled = false;
                    return;
                }
                DriveHand(true, ref leftGrabbing, leftHandRay);
                if (leftGrabbing) rightGrabbing = false;
                if (leftGrabbing)
                {
                    if (rightHandRay != null) rightHandRay.enabled = false;
                }
                else DriveHand(false, ref rightGrabbing, rightHandRay);
            }
        }

        private void PlacePcAtStart()
        {
            var motor = pcPlayer.GetComponent<CharacterController>();
            if (motor != null) motor.enabled = false;
            pcPlayer.transform.position = new Vector3(0f, 2f, 0f);
            pcPlayer.transform.rotation = Quaternion.identity;
            if (motor != null) motor.enabled = true;
        }

        public void EnterSection(JumpMapSection section, CoopPlayer player)
        {
            if (!IsServer || section == null || section.VrStation == null || section.SectionIndex < 0 ||
                section.gameObject.scene != gameObject.scene || player == null || !player.IsSpawned ||
                player.Role != CoopPlayer.PlayerRole.PC || player.OwnerClientId != NetworkManager.ServerClientId ||
                section.SectionIndex == activeSection.Value) return;
            pendingSection = section;
        }

        private void CreateFadeScreen()
        {
            var source = Resources.Load<Material>("QuestPanelBase");
            if (source == null || questCamera == null) return;
            fadeMaterial = new Material(source);
            fadeMaterial.renderQueue = 4200;
            fadeMaterial.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0f));
            fadeScreen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fadeScreen.name = "Section transition fade";
            fadeScreen.transform.SetParent(questCamera.transform, false);
            fadeScreen.transform.localPosition = new Vector3(0f, 0f, .3f);
            fadeScreen.transform.localScale = new Vector3(2f, 2f, 1f);
            Destroy(fadeScreen.GetComponent<Collider>());
            fadeRenderer = fadeScreen.GetComponent<Renderer>();
            fadeRenderer.sharedMaterial = fadeMaterial;
            fadeRenderer.enabled = false;
        }

        private IEnumerator FadeToSection(Transform station)
        {
            if (fadeRenderer != null) fadeRenderer.enabled = true;
            for (float t = 0f; t < .18f; t += Time.unscaledDeltaTime)
            {
                SetFade(Mathf.Clamp01(t / .18f));
                yield return null;
            }
            SetFade(1f);
            questRig.SetPositionAndRotation(station.position, station.rotation);
            yield return new WaitForSecondsRealtime(.08f);
            for (float t = 0f; t < .18f; t += Time.unscaledDeltaTime)
            {
                SetFade(1f - Mathf.Clamp01(t / .18f));
                yield return null;
            }
            SetFade(0f);
            if (fadeRenderer != null) fadeRenderer.enabled = false;
            sectionTransition = null;
        }

        private void SetFade(float alpha)
        {
            if (fadeMaterial != null)
                fadeMaterial.SetColor("_BaseColor", new Color(0f, 0f, 0f, alpha));
        }

        private void ApplyPosition()
        {
            if (bridge != null) bridge.position = new Vector3(bridgeX.Value, bridgeY, 5.5f);
        }

        private void CreatePalmPlatforms()
        {
            var source = bridge != null ? bridge.GetComponent<Renderer>().sharedMaterial : null;
            if (source == null) return;
            palmMaterial = new Material(source);
            palmMaterial.SetColor("_BaseColor", new Color(.2f, .9f, .85f));
            leftPalmPlatform = CreatePlatform("Left VR palm", new Vector3(1.4f, .25f, 1.6f));
            rightPalmPlatform = CreatePlatform("Right VR palm", new Vector3(1.4f, .25f, 1.6f));
            handSpan = CreatePlatform("Bridge made by VR hands", new Vector3(1.4f, .25f, 1.6f));
            leftPalmCollider = leftPalmPlatform.GetComponent<Collider>();
            rightPalmCollider = rightPalmPlatform.GetComponent<Collider>();
            handSpanCollider = handSpan.GetComponent<Collider>();
        }

        private void CreatePcHandVisuals()
        {
            var source = bridge != null ? bridge.GetComponent<Renderer>().sharedMaterial : null;
            if (source == null) return;
            whiteHandMaterial = new Material(source);
            whiteHandMaterial.SetColor("_BaseColor", Color.white);
            leftHandVisual = CreateHandVisual("VR left hand");
            rightHandVisual = CreateHandVisual("VR right hand");
            if (leftPalmPlatform != null) leftPalmPlatform.GetComponent<Renderer>().enabled = false;
            if (rightPalmPlatform != null) rightPalmPlatform.GetComponent<Renderer>().enabled = false;
            if (handSpan != null) handSpan.GetComponent<Renderer>().sharedMaterial = whiteHandMaterial;
        }

        private HandVisual CreateHandVisual(string name)
        {
            var visual = new HandVisual { root = new GameObject(name) };
            CreateHandPart(visual.root.transform, "Palm", PrimitiveType.Cube,
                Vector3.zero, new Vector3(.88f, .12f, .62f), Quaternion.identity);
            for (int finger = 0; finger < 4; finger++)
                for (int segment = 0; segment < 3; segment++)
                    visual.segments[finger + 1, segment] = CreateHandPart(visual.root.transform,
                        "Finger " + (finger + 1) + " segment " + segment, PrimitiveType.Capsule,
                        Vector3.zero, Vector3.one * .1f, Quaternion.identity);
            for (int segment = 0; segment < 3; segment++)
                visual.segments[0, segment] = CreateHandPart(visual.root.transform,
                    "Thumb segment " + segment, PrimitiveType.Capsule,
                    Vector3.zero, Vector3.one * .12f, Quaternion.identity);
            visual.root.SetActive(false);
            return visual;
        }

        private Transform CreateHandPart(Transform parent, string name, PrimitiveType shape,
            Vector3 position, Vector3 scale, Quaternion rotation)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.transform.localRotation = rotation;
            Destroy(part.GetComponent<Collider>());
            part.GetComponent<Renderer>().sharedMaterial = whiteHandMaterial;
            return part.transform;
        }

        private void ApplyPcHandVisuals()
        {
            if (leftHandVisual == null || rightHandVisual == null) return;
            ApplyHandVisual(leftHandVisual, leftPalmPosition.Value, leftHandVisible.Value,
                leftFingerRotation, leftFingerOffsets, leftFingerPoseValid && Time.time - lastLeftFingerTime < .3f);
            ApplyHandVisual(rightHandVisual, rightPalmPosition.Value, rightHandVisible.Value,
                rightFingerRotation, rightFingerOffsets, rightFingerPoseValid && Time.time - lastRightFingerTime < .3f);
        }

        private static void ApplyHandVisual(HandVisual hand, Vector3 palmPosition, bool visible,
            Quaternion rotation, Vector3[] offsets, bool fingersValid)
        {
            hand.root.transform.position = palmPosition + Vector3.up * .06f;
            hand.root.transform.rotation = rotation;
            if (hand.root.activeSelf != visible) hand.root.SetActive(visible);
            if (!visible) return;
            for (int finger = 0; finger < 5; finger++)
                for (int segment = 0; segment < 3; segment++)
                {
                    var part = hand.segments[finger, segment];
                    if (part.gameObject.activeSelf != fingersValid) part.gameObject.SetActive(fingersValid);
                    if (!fingersValid) continue;
                    Vector3 start = offsets[finger * 4 + segment];
                    Vector3 end = offsets[finger * 4 + segment + 1];
                    Vector3 direction = end - start;
                    float length = direction.magnitude;
                    part.localPosition = (start + end) * .5f;
                    if (length > .001f) part.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
                    float width = finger == 0 ? .12f : .1f;
                    part.localScale = new Vector3(width, Mathf.Max(.01f, length * .5f), width);
                }
        }

        private void CreateGoalMarkers()
        {
            var source = bridge != null ? bridge.GetComponent<Renderer>().sharedMaterial : null;
            if (source == null) return;
            startMaterial = new Material(source);
            finishMaterial = new Material(source);
            startMaterial.SetColor("_BaseColor", new Color(.12f, .9f, .3f));
            finishMaterial.SetColor("_BaseColor", new Color(1f, .85f, .1f));
            startMarker = CreateMarker("START marker", new Vector3(0f, .55f, 0f), startMaterial);
            finishMarker = CreateMarker("GOAL marker", new Vector3(0f, .55f, 10.3f), finishMaterial);
        }

        private static GameObject CreateMarker(string name, Vector3 position, Material material)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = name;
            marker.transform.position = position;
            marker.transform.localScale = new Vector3(1.25f, .035f, 1.25f);
            marker.GetComponent<Renderer>().sharedMaterial = material;
            Destroy(marker.GetComponent<Collider>());
            return marker;
        }

        private GameObject CreatePlatform(string name, Vector3 scale)
        {
            var platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.name = name;
            platform.layer = 2; // Ignore aim rays while keeping the physical walking collider.
            platform.transform.localScale = scale;
            platform.GetComponent<Renderer>().sharedMaterial = palmMaterial;
            var body = platform.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            platform.SetActive(false);
            return platform;
        }

        private void ApplyPalmPlatforms()
        {
            if (leftPalmPlatform == null) return;
            var support = IsServer ? FindPcSupport() : null;
            Vector3 previousSupportPosition = support != null ? support.transform.position : Vector3.zero;
            SetPlatform(leftPalmPlatform, leftPalmActive.Value, leftPalmPosition.Value, Quaternion.identity);
            SetPlatform(rightPalmPlatform, rightPalmActive.Value, rightPalmPosition.Value, Quaternion.identity);
            bool spanActive = leftPalmActive.Value && rightPalmActive.Value;
            if (spanActive)
            {
                Vector3 delta = rightPalmPosition.Value - leftPalmPosition.Value;
                handSpan.transform.localScale = new Vector3(1.4f, .25f, delta.magnitude + 1.6f);
                SetPlatform(handSpan, true, (leftPalmPosition.Value + rightPalmPosition.Value) * .5f,
                    delta.sqrMagnitude > .01f ? Quaternion.LookRotation(delta, Vector3.up) : Quaternion.identity);
            }
            else handSpan.SetActive(false);
            if (IsServer && (leftPalmActive.Value || rightPalmActive.Value))
            {
                Physics.SyncTransforms();
                if (support != null && support.gameObject.activeSelf && pcPlayer != null)
                {
                    Vector3 movement = support.transform.position - previousSupportPosition;
                    if (movement.sqrMagnitude > .000001f && movement.sqrMagnitude < 1f)
                        pcPlayer.GetComponent<CharacterController>().Move(movement);
                }
            }
        }

        private Collider FindPcSupport()
        {
            if (pcPlayer == null) return null;
            var motor = pcPlayer.GetComponent<CharacterController>();
            if (motor == null || !motor.enabled) return null;
            Vector3 feet = pcPlayer.transform.TransformPoint(motor.center - Vector3.up * (motor.height * .5f));
            if (!Physics.Raycast(feet + Vector3.up * .15f, Vector3.down, out var hit, .35f,
                    ~0, QueryTriggerInteraction.Ignore)) return null;
            return hit.collider == leftPalmCollider || hit.collider == rightPalmCollider ||
                hit.collider == handSpanCollider ? hit.collider : null;
        }

        private static void SetPlatform(GameObject platform, bool active, Vector3 position, Quaternion rotation)
        {
            if (active) platform.transform.SetPositionAndRotation(position, rotation);
            if (platform.activeSelf != active) platform.SetActive(active);
        }

        private void SendPalmTracking()
        {
            if (Time.time < nextHandSendTime) return;
            nextHandSendTime = Time.time + .05f;
            Vector3 leftPosition = Vector3.zero, rightPosition = Vector3.zero;
            bool leftTracked = TryProjectPalm(true, out leftPosition, out bool leftPinching);
            bool rightTracked = TryProjectPalm(false, out rightPosition, out bool rightPinching);
            UpdatePalmsRpc(leftTracked ? leftPosition : Vector3.zero, leftTracked, leftTracked && !leftPinching,
                rightTracked ? rightPosition : Vector3.zero, rightTracked, rightTracked && !rightPinching);
        }

        private void SendFingerTracking()
        {
            if (Time.time < nextFingerSendTime) return;
            nextFingerSendTime = Time.time + .067f;
            if (TryProjectPalm(true, out _, out _) &&
                TryReadFingerJoints(true, leftFingerOffsets, out Quaternion leftRotation))
                UpdateFingerJointsRpc(true, leftRotation, leftFingerOffsets);
            if (TryProjectPalm(false, out _, out _) &&
                TryReadFingerJoints(false, rightFingerOffsets, out Quaternion rightRotation))
                UpdateFingerJointsRpc(false, rightRotation, rightFingerOffsets);
        }

        private bool TryReadFingerJoints(bool left, Vector3[] offsets, out Quaternion rotation)
        {
            rotation = Quaternion.identity;
            if (!QuestHandInput.TryGetTrackedHand(left, out XRHand hand) ||
                !hand.GetJoint(XRHandJointID.Palm).TryGetPose(out Pose palm)) return false;
            Quaternion fromPalm = Quaternion.Inverse(palm.rotation);
            for (int finger = 0; finger < 5; finger++)
                for (int joint = 0; joint < 4; joint++)
                {
                    if (!hand.GetJoint(FingerJoints[finger, joint]).TryGetPose(out Pose pose)) return false;
                    offsets[finger * 4 + joint] =
                        fromPalm * (pose.position - palm.position) * FingerVisualScale;
                }
            rotation = questRig.rotation * palm.rotation;
            return true;
        }

        [Rpc(SendTo.Server)]
        private void UpdateFingerJointsRpc(bool left, Quaternion rotation, Vector3[] offsets,
            RpcParams rpcParams = default)
        {
            if (!IsServer || rpcParams.Receive.SenderClientId == NetworkManager.ServerClientId ||
                NetworkManager.ConnectedClientsIds.Count != 2 || offsets == null || offsets.Length != 20 ||
                !NetworkManager.ConnectedClients.TryGetValue(rpcParams.Receive.SenderClientId, out var client) ||
                client.PlayerObject == null ||
                client.PlayerObject.GetComponent<CoopPlayer>()?.Role != CoopPlayer.PlayerRole.VR ||
                !ValidFingerPose(rotation, offsets)) return;
            float lastTime = left ? lastLeftFingerTime : lastRightFingerTime;
            if (Time.time - lastTime < .035f) return;
            if (left)
            {
                System.Array.Copy(offsets, leftFingerOffsets, 20);
                leftFingerRotation = rotation.normalized;
                leftFingerPoseValid = true;
                lastLeftFingerTime = Time.time;
            }
            else
            {
                System.Array.Copy(offsets, rightFingerOffsets, 20);
                rightFingerRotation = rotation.normalized;
                rightFingerPoseValid = true;
                lastRightFingerTime = Time.time;
            }
        }

        private static bool ValidFingerPose(Quaternion rotation, Vector3[] offsets)
        {
            if (!Finite(rotation.x) || !Finite(rotation.y) ||
                !Finite(rotation.z) || !Finite(rotation.w) ||
                Mathf.Abs(Quaternion.Dot(rotation, rotation) - 1f) > .2f) return false;
            for (int finger = 0; finger < 5; finger++)
                for (int joint = 0; joint < 4; joint++)
                {
                    Vector3 position = offsets[finger * 4 + joint];
                    if (!Finite(position.x) || !Finite(position.y) ||
                        !Finite(position.z) || position.sqrMagnitude > 2.25f) return false;
                    if (joint > 0 &&
                        Vector3.Distance(position, offsets[finger * 4 + joint - 1]) > .65f) return false;
                }
            return true;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private bool TryProjectPalm(bool left, out Vector3 position, out bool pinching)
        {
            position = Vector3.zero;
            pinching = false;
            if (!QuestHandInput.TryGetPalm(left, out Pose palm, out pinching)) return false;
            var worldPalm = questRig.TransformPoint(palm.position);
            if (Vector3.Distance(worldPalm, questCamera.transform.position) > 1.5f) return false;
            if (currentSection != null && currentSection.HandTarget != null)
            {
                var target = currentSection.HandTarget;
                Vector3 handOffset = palm.position - questCamera.transform.localPosition;
                Vector3 right = Vector3.ProjectOnPlane(target.right, Vector3.up).normalized;
                Vector3 forward = Vector3.ProjectOnPlane(target.forward, Vector3.up).normalized;
                var halfSize = currentSection.HandAreaHalfSize;
                float scale = Mathf.Max(.1f, currentSection.HandMotionScale);
                position = target.position +
                    right * Mathf.Clamp(handOffset.x * scale, -halfSize.x, halfSize.x) +
                    forward * Mathf.Clamp(handOffset.z * scale, -halfSize.y, halfSize.y);
                return true;
            }
            position = new Vector3(
                Mathf.Clamp((9.5f - worldPalm.x) * 2f, -1.2f, 1.2f),
                .375f,
                Mathf.Clamp(5.5f + (worldPalm.z - 5.5f) * 4f, 3.3f, 7.7f));
            return true;
        }

        [Rpc(SendTo.Server)]
        private void UpdatePalmsRpc(Vector3 left, bool leftTracked, bool leftSupport,
            Vector3 right, bool rightTracked, bool rightSupport, RpcParams rpcParams = default)
        {
            if (!IsServer || rpcParams.Receive.SenderClientId == NetworkManager.ServerClientId) return;
            if ((leftTracked && !ValidPalmPosition(left)) || (rightTracked && !ValidPalmPosition(right)) ||
                (leftSupport && !leftTracked) || (rightSupport && !rightTracked)) return;
            float now = Time.time;
            float maxStep = 20f * Mathf.Clamp(now - lastHandUpdateTime, 0f, .12f);
            if (leftTracked)
                leftPalmPosition.Value = leftHandVisible.Value ? Vector3.MoveTowards(leftPalmPosition.Value, left, maxStep) : left;
            if (rightTracked)
                rightPalmPosition.Value = rightHandVisible.Value ? Vector3.MoveTowards(rightPalmPosition.Value, right, maxStep) : right;
            leftPalmActive.Value = leftSupport;
            rightPalmActive.Value = rightSupport;
            leftHandVisible.Value = leftTracked;
            rightHandVisible.Value = rightTracked;
            lastHandUpdateTime = now;
        }

        private bool ValidPalmPosition(Vector3 position)
        {
            if (float.IsNaN(position.x) || float.IsInfinity(position.x) ||
                float.IsNaN(position.y) || float.IsInfinity(position.y) ||
                float.IsNaN(position.z) || float.IsInfinity(position.z)) return false;
            if (currentSection != null && currentSection.HandTarget != null)
            {
                var target = currentSection.HandTarget;
                Vector3 delta = position - target.position;
                Vector3 right = Vector3.ProjectOnPlane(target.right, Vector3.up).normalized;
                Vector3 forward = Vector3.ProjectOnPlane(target.forward, Vector3.up).normalized;
                var halfSize = currentSection.HandAreaHalfSize;
                return Mathf.Abs(delta.y) < .01f &&
                       Mathf.Abs(Vector3.Dot(delta, right)) <= halfSize.x + .01f &&
                       Mathf.Abs(Vector3.Dot(delta, forward)) <= halfSize.y + .01f;
            }
            return
                position.x >= -1.2f && position.x <= 1.2f &&
                position.z >= 3.3f && position.z <= 7.7f &&
                Mathf.Abs(position.y - .375f) < .001f;
        }

        private LineRenderer CreateHandRay(string name)
        {
            var ray = new GameObject(name).AddComponent<LineRenderer>();
            ray.useWorldSpace = true;
            ray.positionCount = 2;
            ray.startWidth = .018f;
            ray.endWidth = .008f;
            ray.sharedMaterial = handRayMaterial;
            ray.enabled = false;
            return ray;
        }

        private void DriveHand(bool left, ref bool grabbing, LineRenderer handRay)
        {
            if (!QuestHandInput.TryGetAim(left, out Pose aim, out bool pinching))
            {
                grabbing = false;
                if (handRay != null) handRay.enabled = false;
                return;
            }

            var origin = questRig.TransformPoint(aim.position);
            var direction = questRig.rotation * aim.rotation * Vector3.forward;
            var ray = new Ray(origin, direction);
            bool hitSomething = Physics.Raycast(ray, out var hit, 12f);
            if (handRay != null)
            {
                handRay.SetPosition(0, origin);
                handRay.SetPosition(1, hitSomething ? hit.point : ray.GetPoint(12f));
                handRay.enabled = true;
            }
            if (!pinching) { grabbing = false; return; }
            if (!grabbing)
            {
                if (!hitSomething || hit.collider != grabHandle) return;
                grabbing = true;
            }
            var plane = new Plane(Vector3.up, new Vector3(0f, bridgeY, 0f));
            if (plane.Raycast(ray, out float distance) && distance > 0f && distance < 12f)
                MoveBridgeRpc(Mathf.Clamp(ray.GetPoint(distance).x, connectedX, parkedX));
        }

        [Rpc(SendTo.Server)]
        private void MoveBridgeRpc(float requestedX, RpcParams rpcParams = default)
        {
            if (!IsServer || completed.Value || rpcParams.Receive.SenderClientId == NetworkManager.ServerClientId) return;
            if (float.IsNaN(requestedX) || float.IsInfinity(requestedX) || requestedX < connectedX || requestedX > parkedX) return;
            float now = Time.time;
            bridgeX.Value = Mathf.MoveTowards(bridgeX.Value, requestedX, 5f * Mathf.Clamp(now - lastMoveTime, 0f, .1f));
            lastMoveTime = now;
        }

        public void TryFinish(Collider other)
        {
            if (!IsServer || completed.Value) return;
            var player = other.GetComponentInParent<Semicolon.Core.CoopPlayer>();
            if (player != null && player.IsSpawned && player.Role == Semicolon.Core.CoopPlayer.PlayerRole.PC)
                completed.Value = true;
        }

        private void OnGUI()
        {
            if (!IsSpawned) return;
            var message = completed.Value ? "Jump Map complete!" :
                IsServer ? "Reach the goal using the bridge or your partner's hands." :
                "Open both hands to make a path. Aim and pinch to move the bridge.";
            GUI.Label(new Rect(20, 20, 700, 32), message);
        }
    }
}
