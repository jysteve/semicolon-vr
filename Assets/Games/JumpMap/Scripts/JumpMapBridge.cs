using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR;

namespace Semicolon.Games.JumpMap
{
    // Scene NetworkObject: the host owns bridge position and completion.
    public sealed class JumpMapBridge : NetworkBehaviour
    {
        [SerializeField] private Transform bridge;
        [SerializeField] private Collider grabHandle;
        [SerializeField] private float parkedX = 8f;
        [SerializeField] private float connectedX = 0f;
        [SerializeField] private float bridgeY = 0.25f;
        private readonly NetworkVariable<float> bridgeX = new(8f);
        private readonly NetworkVariable<bool> completed = new(false);
        private bool leftGrabbing, rightGrabbing;
        private Camera questCamera;
        private Transform questRig;
        private GameObject connectionPanel;
        private Vector3 oldRigPosition;
        private Quaternion oldRigRotation;
        private float lastMoveTime;
        private Semicolon.Core.CoopPlayer pcPlayer;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                bridgeX.Value = parkedX;
                completed.Value = false;
            }
            if (!IsServer && Application.platform == RuntimePlatform.Android)
            {
                foreach (var player in FindObjectsByType<Semicolon.Core.CoopPlayer>())
                    if (player.IsOwner && player.Role == Semicolon.Core.CoopPlayer.PlayerRole.VR)
                        player.transform.position = new Vector3(9.5f, 0f, 5.5f);
                var cameraObject = GameObject.Find("QuestCamera");
                if (cameraObject != null)
                {
                    questCamera = cameraObject.GetComponent<Camera>();
                    questRig = cameraObject.transform.parent;
                    oldRigPosition = questRig.position;
                    oldRigRotation = questRig.rotation;
                    questRig.SetPositionAndRotation(new Vector3(9.5f, 1.5f, 5.5f), Quaternion.Euler(0f, -90f, 0f));
                }
                connectionPanel = GameObject.Find("QuestConnectionPanel");
                if (connectionPanel != null) connectionPanel.SetActive(false);
            }
            ApplyPosition();
        }

        public override void OnNetworkDespawn()
        {
            if (questRig != null) questRig.SetPositionAndRotation(oldRigPosition, oldRigRotation);
            if (connectionPanel != null) connectionPanel.SetActive(true);
        }

        private void Update()
        {
            if (!IsSpawned) return;
            ApplyPosition();
            if (IsServer)
            {
                if (pcPlayer == null)
                    foreach (var player in FindObjectsByType<Semicolon.Core.CoopPlayer>())
                        if (player.IsOwner && player.Role == Semicolon.Core.CoopPlayer.PlayerRole.PC)
                            pcPlayer = player;
                if (pcPlayer != null && pcPlayer.transform.position.y < -5f)
                {
                    var motor = pcPlayer.GetComponent<CharacterController>();
                    motor.enabled = false;
                    pcPlayer.transform.position = new Vector3(0f, 2f, 0f);
                    motor.enabled = true;
                }
            }
            if (IsClient && !IsServer && questCamera != null && !completed.Value)
            {
                DriveController(XRNode.LeftHand, ref leftGrabbing);
                DriveController(XRNode.RightHand, ref rightGrabbing);
            }
        }

        private void ApplyPosition()
        {
            if (bridge != null) bridge.position = new Vector3(bridgeX.Value, bridgeY, 5.5f);
        }

        private void DriveController(XRNode node, ref bool grabbing)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (!device.isValid ||
                !device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 localPosition) ||
                !device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion localRotation))
            {
                grabbing = false;
                return;
            }
            bool pressed = device.TryGetFeatureValue(CommonUsages.triggerButton, out bool trigger) && trigger;
            if (!pressed) { grabbing = false; return; }

            var origin = questRig.TransformPoint(localPosition);
            var direction = questRig.rotation * localRotation * Vector3.forward;
            var ray = new Ray(origin, direction);
            if (!grabbing)
            {
                if (!Physics.Raycast(ray, out var hit, 12f) || hit.collider != grabHandle) return;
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
            if (!IsServer || completed.Value || Mathf.Abs(bridgeX.Value - connectedX) > .25f) return;
            var player = other.GetComponentInParent<Semicolon.Core.CoopPlayer>();
            if (player != null && player.IsSpawned && player.Role == Semicolon.Core.CoopPlayer.PlayerRole.PC)
                completed.Value = true;
        }

        private void OnGUI()
        {
            if (!IsSpawned) return;
            var message = completed.Value ? "Jump Map complete!" :
                IsServer ? "Reach the goal. Your VR partner can move the bridge." :
                "Point at the bridge and hold a controller trigger to connect the path.";
            GUI.Label(new Rect(20, 20, 700, 32), message);
        }
    }
}
