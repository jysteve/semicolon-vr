using Semicolon.Core;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR;

namespace Semicolon.Games.BattleArena
{
    [RequireComponent(typeof(NetworkObject))]
    public sealed class BattleArenaSession : NetworkBehaviour
    {
        [SerializeField] private PCPlayerController pc;
        [SerializeField] private PCHealth health;
        [SerializeField] private VRTrackedAvatar avatar;
        [SerializeField] private VRCombatTester combat;
        [SerializeField] private BattleArenaHud hud;
        private readonly NetworkVariable<Vector3> pcPosition = new();
        private readonly NetworkVariable<Quaternion> pcRotation = new(Quaternion.identity);
        private readonly NetworkVariable<float> pcHeight = new(2f);
        private readonly NetworkVariable<float> pcHp = new(100f);
        private readonly NetworkVariable<float> dashRemaining = new();
        private CharacterController pcMotor;
        private Transform remoteBody;
        private QuestConnectionPanel quest;
        private Transform rig;
        private Vector3 oldRigPosition;
        private Quaternion oldRigRotation;
        private bool rigAligned;
        private bool previousFire = true;
        private float nextPoseTime;
        private Transform head, leftHand, rightHand;

        public bool Ready => pc && combat && pcMotor;

        public override void OnNetworkSpawn()
        {
            if (!hud) hud = FindAnyObjectByType<BattleArenaHud>();
            pcMotor = pc.GetComponent<CharacterController>();
            head = avatar.transform.Find("Head");
            leftHand = avatar.transform.Find("LeftHand");
            rightHand = avatar.transform.Find("RightHand");
            avatar.enabled = false;
            avatar.transform.rotation = Quaternion.Euler(0, -90, 0);
            combat.ConfigureNetwork(IsServer, pc.transform);
            pc.SetPlayerInput(IsServer);
            pcMotor.enabled = IsServer;
            pc.transform.rotation = Quaternion.Euler(0, 90, 0);
            if (pc.ViewCamera) pc.ViewCamera.gameObject.SetActive(IsServer);
            if (IsServer)
            {
                pcPosition.Value = pc.transform.position;
                pcRotation.Value = pc.transform.rotation;
                pcHp.Value = health.CurrentHealth;
                combat.ShotFired += OnShotFired;
                hud.Configure(true, null);
            }
            else
            {
                pc.transform.SetPositionAndRotation(pcPosition.Value, pcRotation.Value);
                var model = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                model.name = "Remote PC body";
                remoteBody = model.transform;
                remoteBody.SetParent(pc.transform, false);
                Destroy(model.GetComponent<Collider>());
                model.GetComponent<Renderer>().sharedMaterial = pc.GetComponent<Renderer>().sharedMaterial;
                foreach (var renderer in avatar.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
                quest = QuestConnectionPanel.Instance;
                if (quest && quest.ViewCamera)
                {
                    rig = quest.ViewCamera.transform.parent;
                    oldRigPosition = rig.position;
                    oldRigRotation = rig.rotation;
                    rig.SetPositionAndRotation(avatar.transform.position, avatar.transform.rotation);
                    QuestHandInput.Refresh();
                    hud.Configure(false, quest.ViewCamera);
                }
            }
        }

        private void LateUpdate()
        {
            if (!IsSpawned || !Ready) return;
            if (IsServer)
            {
                if (Vector3.Distance(pcPosition.Value, pc.transform.position) > .01f) pcPosition.Value = pc.transform.position;
                if (Quaternion.Angle(pcRotation.Value, pc.transform.rotation) > .5f) pcRotation.Value = pc.transform.rotation;
                if (Mathf.Abs(pcHeight.Value - pcMotor.height) > .01f) pcHeight.Value = pcMotor.height;
                if (pcHp.Value != health.CurrentHealth) pcHp.Value = health.CurrentHealth;
                if (Mathf.Abs(dashRemaining.Value - pc.DashCooldownRemaining) > .05f) dashRemaining.Value = pc.DashCooldownRemaining;
                return;
            }

            pc.transform.SetPositionAndRotation(Vector3.Lerp(pc.transform.position, pcPosition.Value, Time.deltaTime * 15),
                Quaternion.Slerp(pc.transform.rotation, pcRotation.Value, Time.deltaTime * 15));
            pcMotor.height = pcHeight.Value;
            pcMotor.center = Vector3.up * (pcHeight.Value - 2f) * .5f;
            if (remoteBody)
            {
                remoteBody.localPosition = pcMotor.center;
                remoteBody.localScale = new Vector3(1, pcHeight.Value * .5f, 1);
            }
            health.SetRemoteHealth(pcHp.Value);
            pc.SetRemoteCooldown(dashRemaining.Value);
            if (!quest || !quest.ViewCamera || !quest.IsHeadTracked)
            {
                rigAligned = false;
                previousFire = true;
                return;
            }
            var eye = quest.ViewCamera.transform;
            if (!rigAligned)
            {
                Quaternion rotation = avatar.transform.rotation * Quaternion.Euler(0, -eye.localEulerAngles.y, 0);
                Vector3 headPosition = avatar.transform.position + Vector3.up * 1.65f;
                rig.SetPositionAndRotation(headPosition - rotation * eye.localPosition, rotation);
                rigAligned = true;
            }
            hud.SetVisible(!quest.IsGameMenuOpen);
            bool pressed = false;
            if (QuestHandInput.TryGetAim(false, out _, out bool pinch)) pressed = pinch;
            else
            {
                var controller = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
                if (controller.isValid) controller.TryGetFeatureValue(CommonUsages.triggerButton, out pressed);
            }
            if (!quest.IsGameMenuOpen && pressed && !previousFire) FireRpc();
            previousFire = quest.IsGameMenuOpen || pressed;
            if (Time.unscaledTime < nextPoseTime) return;
            nextPoseTime = Time.unscaledTime + .065f;
            Pose headPose = ToAvatarSpace(new Pose(eye.localPosition, eye.localRotation));
            Pose left = ToAvatarSpace(ReadHand(true));
            Pose right = ToAvatarSpace(ReadHand(false));
            PoseRpc(headPose.position, headPose.rotation, left.position, left.rotation, right.position, right.rotation);
        }

        private Pose ToAvatarSpace(Pose trackingPose) => new(
            avatar.transform.InverseTransformPoint(rig.TransformPoint(trackingPose.position)),
            Quaternion.Inverse(avatar.transform.rotation) * rig.rotation * trackingPose.rotation);

        private static Pose ReadHand(bool left)
        {
            if (QuestHandInput.TryGetPalm(left, out var palm, out _)) return palm;
            var device = InputDevices.GetDeviceAtXRNode(left ? XRNode.LeftHand : XRNode.RightHand);
            if (device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position) &&
                device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation)) return new Pose(position, rotation);
            return new Pose(new Vector3(left ? -.28f : .28f, 1.2f, .28f), Quaternion.identity);
        }

        private bool IsVrSender(ulong id) =>
            IsServer && id != NetworkManager.ServerClientId && NetworkManager.ConnectedClients.TryGetValue(id, out var client) &&
            client.PlayerObject && client.PlayerObject.TryGetComponent<CoopPlayer>(out var player) &&
            player.Role == CoopPlayer.PlayerRole.VR && player.OwnerClientId == id;

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void FireRpc(RpcParams rpc = default)
        {
            if (IsVrSender(rpc.Receive.SenderClientId) && health.CurrentHealth > 0f) combat.Fire();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone, Delivery = RpcDelivery.Unreliable)]
        private void PoseRpc(Vector3 hp, Quaternion hr, Vector3 lp, Quaternion lr, Vector3 rp, Quaternion rr, RpcParams rpc = default)
        {
            if (!IsVrSender(rpc.Receive.SenderClientId)) return;
            ApplyPose(head, hp, hr);
            ApplyPose(leftHand, lp, lr);
            ApplyPose(rightHand, rp, rr);
        }

        private static void ApplyPose(Transform part, Vector3 position, Quaternion rotation)
        {
            if (part && position.sqrMagnitude <= 16f && Mathf.Abs(Quaternion.Dot(rotation, rotation) - 1f) < .1f)
                part.SetLocalPositionAndRotation(position, rotation.normalized);
        }

        private void OnShotFired(Vector3 origin, Vector3 direction) => ShotRpc(origin, direction);

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void ShotRpc(Vector3 origin, Vector3 direction) => combat.PlayRemoteShot(origin, direction);

        public override void OnNetworkDespawn()
        {
            if (combat) combat.ShotFired -= OnShotFired;
            if (rig)
            {
                rig.SetPositionAndRotation(oldRigPosition, oldRigRotation);
                QuestHandInput.Refresh();
            }
        }
    }
}
