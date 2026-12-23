using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR;
using Semicolon.Core;

/// <summary>Host-authoritative position, health and projectile bridge for the static BattleArena scene actors.</summary>
public sealed class BattleArenaNetworkSession : NetworkBehaviour
{
    private readonly NetworkVariable<Vector3> pcPosition = new();
    private readonly NetworkVariable<Quaternion> pcRotation = new();
    private readonly NetworkVariable<float> pcHeight = new(2f);
    private readonly NetworkVariable<float> dashRemaining = new();
    private readonly NetworkVariable<int> roundGeneration = new();
    private readonly NetworkVariable<Vector3> vrPosition = new();
    private readonly NetworkVariable<Quaternion> vrRotation = new();
    private readonly NetworkVariable<float> pcHealthState = new();
    private readonly NetworkVariable<float> pcMaxHealthState = new();
    private readonly NetworkVariable<float> vrHealthState = new();
    private readonly NetworkVariable<int> pcRoundWins = new();
    private readonly NetworkVariable<int> vrRoundWins = new();
    private readonly NetworkVariable<int> selectedItem = new(-1);
    private readonly NetworkVariable<int> offerA = new(-1);
    private readonly NetworkVariable<int> offerB = new(-1);
    private readonly NetworkVariable<int> offerC = new(-1);
    private PCPlayerController pcController;
    private VRCombatTester vrCombat;
    private PCHealth pcHealth;
    private VRHealth vrHealth;
    private BattleArenaAudio audioEffects;
    private Transform pcPlayer;
    private Transform vrPlayer;
    private Transform vrHead;
    private Transform vrLeftHand;
    private Transform vrRightHand;
    private VRTrackedAvatar trackedAvatar;
    private CharacterController pcMotor;
    private BattleArenaHud hud;
    private QuestConnectionPanel quest;
    private Transform rig;
    private Vector3 oldRigPosition;
    private Quaternion oldRigRotation;
    private bool rigAligned;
    private int trackingRevision = -1;
    private bool previousFire = true, previousThrow = true;
    private float poseSendAt;
    private float nextServerShotAt;
    private bool roundScored;
    public const float RoundDuration = 120f;
    private readonly NetworkVariable<float> roundSeconds = new(RoundDuration);
    private float serverRoundSeconds = RoundDuration;
    public float RoundSecondsRemaining => roundSeconds.Value;
    private readonly List<ServerProjectile> projectiles = new List<ServerProjectile>();
    private readonly Dictionary<ulong, VisualProjectile> visualProjectiles = new Dictionary<ulong, VisualProjectile>();
    private ulong nextProjectileId = 1;
    private struct ServerProjectile { public ulong id; public Vector3 position, velocity; public bool thrown; public float born; public ServerProjectile(ulong id, Vector3 p, Vector3 v, float born, bool thrown) { this.thrown = thrown; this.id = id; position = p; velocity = v; this.born = born; } }
    private struct VisualProjectile { public GameObject view; public Vector3 velocity; public float born; public bool thrown; }
    public string WarningDirection { get; private set; }

    public bool IsNetworkLive => IsSpawned && NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
    public int RoundGeneration => roundGeneration.Value;
    public int PcRoundWins => pcRoundWins.Value;
    public int VrRoundWins => vrRoundWins.Value;
    public BattleItemId? LastSelectedItem => selectedItem.Value < 0 ? null : (BattleItemId)selectedItem.Value;
    public int[] CurrentOffer => new[] { offerA.Value, offerB.Value, offerC.Value };

    public override void OnNetworkSpawn()
    {
        pcPlayer = GameObject.Find("PCPlayer")?.transform;
        vrPlayer = GameObject.Find("VRPlayer")?.transform;
        pcController = pcPlayer != null ? pcPlayer.GetComponent<PCPlayerController>() : null;
        pcHealth = pcPlayer != null ? pcPlayer.GetComponent<PCHealth>() : null;
        vrCombat = vrPlayer != null ? vrPlayer.GetComponent<VRCombatTester>() : null;
        vrHealth = vrPlayer != null ? vrPlayer.GetComponent<VRHealth>() : null;
        audioEffects = FindAnyObjectByType<BattleArenaAudio>();
        vrHead = vrPlayer != null ? vrPlayer.Find("Head") : null;
        vrLeftHand = vrPlayer != null ? vrPlayer.Find("LeftHand") : null;
        vrRightHand = vrPlayer != null ? vrPlayer.Find("RightHand") : null;
        trackedAvatar = vrPlayer != null ? vrPlayer.GetComponent<VRTrackedAvatar>() : null;
        hud = FindAnyObjectByType<BattleArenaHud>();
        if (pcController)
        {
            pcMotor = pcController.GetComponent<CharacterController>();
            pcController.SetRoundControlEnabled(IsServer);
            if (pcMotor) pcMotor.enabled = IsServer;
            if (pcController.ViewCamera) pcController.ViewCamera.gameObject.SetActive(IsServer);
        }
        if (trackedAvatar) trackedAvatar.enabled = false;
        if (vrCombat) vrCombat.SetRoundControlEnabled(!IsServer);
        if (IsServer)
        {
            hud?.ConfigureNetworkView(true, pcController ? pcController.ViewCamera : null);
            if (pcMotor) pcHeight.Value = pcMotor.height;
            serverRoundSeconds = RoundDuration;
            roundSeconds.Value = RoundDuration;
            if (pcPlayer != null) { pcPosition.Value = pcPlayer.position; pcRotation.Value = pcPlayer.rotation; }
            if (vrPlayer != null) { vrPosition.Value = vrPlayer.position; vrRotation.Value = vrPlayer.rotation; }
            if (pcHealth != null) pcHealthState.Value = pcHealth.CurrentHealth;
            if (pcHealth != null) pcMaxHealthState.Value = pcHealth.MaxHealth;
            if (vrHealth != null) vrHealthState.Value = vrHealth.CurrentHealth;
            if (vrCombat != null) vrCombat.SetRoundControlEnabled(false);
            if (trackedAvatar != null) trackedAvatar.enabled = false;
        }
        else
        {
            quest = QuestConnectionPanel.Instance;
            if (quest && quest.ViewCamera)
            {
                rig = quest.ViewCamera.transform.parent;
                oldRigPosition = rig.position;
                oldRigRotation = rig.rotation;
                QuestHandInput.Refresh();
                hud?.ConfigureNetworkView(false, quest.ViewCamera);
            }
            else
            {
                if (pcController && pcController.ViewCamera) pcController.ViewCamera.gameObject.SetActive(true);
                hud?.ConfigureNetworkView(false, pcController ? pcController.ViewCamera : null);
            }
        }
    }

    private void Update()
    {
        if (!IsNetworkLive || pcPlayer == null || vrPlayer == null) return;
        UpdateProjectileVisuals();
        if (IsServer)
        {
            if (!roundScored && pcHealth != null && vrHealth != null && pcHealth.CurrentHealth > 0f && vrHealth.CurrentHealth > 0f)
            {
                serverRoundSeconds = Mathf.Max(0f, serverRoundSeconds - Time.deltaTime);
                roundSeconds.Value = Mathf.Ceil(serverRoundSeconds * 10f) / 10f;
                if (serverRoundSeconds <= 0f) vrHealth.DefeatByTimeout();
            }
            if (Time.time >= poseSendAt)
            {
                poseSendAt = Time.time + 1f / 20f;
                pcPosition.Value = pcPlayer.position; pcRotation.Value = pcPlayer.rotation;
                vrPosition.Value = vrPlayer.position; vrRotation.Value = vrPlayer.rotation;
                if (pcMotor) pcHeight.Value = pcMotor.height;
                if (pcController) dashRemaining.Value = pcController.DashCooldownRemaining;
            }
            if (pcHealth != null && Mathf.Abs(pcHealthState.Value - pcHealth.CurrentHealth) > .01f) pcHealthState.Value = pcHealth.CurrentHealth;
            if (pcHealth != null && Mathf.Abs(pcMaxHealthState.Value - pcHealth.MaxHealth) > .01f) pcMaxHealthState.Value = pcHealth.MaxHealth;
            if (vrHealth != null && Mathf.Abs(vrHealthState.Value - vrHealth.CurrentHealth) > .01f) vrHealthState.Value = vrHealth.CurrentHealth;
            if (!roundScored && pcHealth != null && vrHealth != null && pcHealth.CurrentHealth > 0f && vrHealth.CurrentHealth > 0f)
                SimulateServerProjectiles();
            else
                for (int i = projectiles.Count - 1; i >= 0; i--) RemoveServerProjectile(i, projectiles[i].id);
            if (!roundScored && pcHealth != null && vrHealth != null && (pcHealth.CurrentHealth <= 0f || vrHealth.CurrentHealth <= 0f))
            {
                roundScored = true;
                if (pcHealth.CurrentHealth > 0f) pcRoundWins.Value++; else vrRoundWins.Value++;
            }
        }
        else
        {
            pcPlayer.SetPositionAndRotation(Vector3.Lerp(pcPlayer.position, pcPosition.Value, Time.deltaTime * 15f), Quaternion.Slerp(pcPlayer.rotation, pcRotation.Value, Time.deltaTime * 15f));
            pcController?.SetRemotePose(pcHeight.Value, dashRemaining.Value);
            if (pcHealth != null) { pcHealth.SetReplicatedMaxHealth(pcMaxHealthState.Value); pcHealth.SetReplicatedHealth(pcHealthState.Value); }
            if (vrHealth != null) vrHealth.SetReplicatedHealth(vrHealthState.Value);
            if (vrPlayer) vrPlayer.SetPositionAndRotation(vrPosition.Value, vrRotation.Value);
        }
    }

    public void RequestProjectile(Vector3 direction, float ignoredDamage, float ignoredSpeed, float ignoredRadius, bool fast, bool thrown = false)
    {
        if (IsNetworkLive && !IsServer) FireProjectileRpc(direction.normalized, fast, thrown);
    }

    public void ReportSelectedItem(BattleItemId item)
    {
        if (!IsNetworkLive) return;
        if (IsServer)
        {
            if (selectedItem.Value >= 0 || !OfferContains((int)item)) return;
            selectedItem.Value = (int)item;
            if (IsVrItem(item)) vrCombat?.ApplyItem(item);
        }
        else SubmitSelectedItemRpc((int)item);
    }

    public void ClearSelectedItem()
    {
        if (IsServer && IsNetworkLive) { selectedItem.Value = -1; offerA.Value = offerB.Value = offerC.Value = -1; }
    }

    public void PublishItemOffer(IReadOnlyList<int> ids)
    {
        if (!IsServer || !IsNetworkLive || ids == null || ids.Count != 3) return;
        offerA.Value = ids[0]; offerB.Value = ids[1]; offerC.Value = ids[2];
    }

    private static bool IsVrItem(BattleItemId item) => (int)item >= (int)BattleItemId.VrPressureLauncher;

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SubmitSelectedItemRpc(int itemValue, RpcParams rpc = default)
    {
        if (!IsVrSender(rpc.Receive.SenderClientId) || itemValue < 0 || itemValue >= System.Enum.GetValues(typeof(BattleItemId)).Length) return;
        BattleItemId item = (BattleItemId)itemValue;
        if (!IsVrItem(item) || selectedItem.Value >= 0 || !OfferContains(itemValue) || vrHealth == null || vrHealth.CurrentHealth > 0f) return;
        selectedItem.Value = itemValue;
        vrCombat?.ApplyItem(item);
    }

    private bool OfferContains(int itemValue) => itemValue == offerA.Value || itemValue == offerB.Value || itemValue == offerC.Value;

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone, Delivery = RpcDelivery.Unreliable)]
    private void SubmitVrPoseRpc(Vector3 position, Quaternion rotation, Vector3 headLocalPosition, Quaternion headLocalRotation,
        Vector3 leftLocalPosition, Quaternion leftLocalRotation, Vector3 rightLocalPosition, Quaternion rightLocalRotation, RpcParams rpc = default)
    {
        if (!IsVrSender(rpc.Receive.SenderClientId) || vrPlayer == null) return;
        if (!ValidPose(headLocalPosition, headLocalRotation) || !ValidPose(leftLocalPosition, leftLocalRotation) || !ValidPose(rightLocalPosition, rightLocalRotation) || !(Mathf.Abs(Quaternion.Dot(rotation, rotation) - 1f) < .1f) || float.IsNaN(position.sqrMagnitude)) return;
        if (Mathf.Abs(position.x) > 18.2f || Mathf.Abs(position.z) > 13.2f || position.y < -1f || position.y > 5f)
        { vrHealth?.DefeatByLeavingArena(); return; }
        if (Vector3.Distance(vrPlayer.position, position) > 1.5f) return;
        vrPlayer.SetPositionAndRotation(position, rotation);
        if (vrHead != null) vrHead.SetLocalPositionAndRotation(headLocalPosition, headLocalRotation);
        if (vrLeftHand != null) vrLeftHand.SetLocalPositionAndRotation(leftLocalPosition, leftLocalRotation);
        if (vrRightHand != null) vrRightHand.SetLocalPositionAndRotation(rightLocalPosition, rightLocalRotation);
    }

    private void LateUpdate()
    {
        if (!IsNetworkLive || IsServer || !quest || !rig || !vrPlayer) return;
        hud?.SetVisible(!quest.IsGameMenuOpen);
        if (!quest.IsHeadTracked && !rigAligned)
        {
            previousFire = previousThrow = true;
            return;
        }
        Transform eye = quest.ViewCamera.transform;
        if (quest.IsHeadTracked && (!rigAligned || trackingRevision != quest.TrackingRevision))
        {
            Quaternion rotation = vrPlayer.rotation * Quaternion.Euler(0, -eye.localEulerAngles.y, 0);
            rig.SetPositionAndRotation(vrPlayer.position + Vector3.up * 1.65f - rotation * eye.localPosition, rotation);
            trackingRevision = quest.TrackingRevision;
            rigAligned = true;
        }
        if (quest.IsHeadTracked) vrHead?.SetPositionAndRotation(eye.position, eye.rotation);
        TrackHand(true, vrLeftHand);
        TrackHand(false, vrRightHand);
        if (Time.time >= poseSendAt && vrHead && vrLeftHand && vrRightHand)
        {
            poseSendAt = Time.time + 1f / 20f;
            SubmitVrPoseRpc(vrPlayer.position, vrPlayer.rotation,
                vrHead.localPosition, vrHead.localRotation, vrLeftHand.localPosition, vrLeftHand.localRotation,
                vrRightHand.localPosition, vrRightHand.localRotation);
        }

        var controller = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        bool controllerTracked = controller.isValid &&
            (controller.characteristics & InputDeviceCharacteristics.HandTracking) == 0 &&
            (!controller.TryGetFeatureValue(CommonUsages.isTracked, out bool isTracked) || isTracked);
        bool fire = QuestHandInput.TryGetAim(false, out _, out bool pinch) ? pinch :
            controllerTracked && controller.TryGetFeatureValue(CommonUsages.triggerButton, out bool trigger) && trigger;
        bool thrown = QuestHandInput.TryGetAim(true, out _, out bool leftPinch) ? leftPinch :
            controllerTracked && controller.TryGetFeatureValue(CommonUsages.gripButton, out bool grip) && grip;
        bool blocked = quest.IsGameMenuOpen || QuestHandInput.LeftSystemMenuPressed() || (hud && hud.IsChoosingItem);
        if (!blocked && fire && !previousFire) vrCombat?.FireTracked(eye.forward, true, false);
        if (!blocked && thrown && !previousThrow) vrCombat?.FireTracked(eye.forward, false, true);
        previousFire = blocked || fire;
        previousThrow = blocked || thrown;
    }

    private void TrackHand(bool left, Transform hand)
    {
        if (!hand) return;
        if (QuestHandInput.TryGetPalm(left, out Pose pose, out _))
        {
            hand.SetPositionAndRotation(rig.TransformPoint(pose.position), rig.rotation * pose.rotation);
            return;
        }
        var device = InputDevices.GetDeviceAtXRNode(left ? XRNode.LeftHand : XRNode.RightHand);
        if (device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 p) &&
            device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion r))
            hand.SetPositionAndRotation(rig.TransformPoint(p), rig.rotation * r);
    }

    public void ResetRound()
    {
        rigAligned = false;
        previousFire = previousThrow = true;
        if (!IsNetworkLive || !IsServer) return;
        serverRoundSeconds = RoundDuration;
        roundSeconds.Value = RoundDuration;
        roundScored = false;
        nextServerShotAt = 0f;
        ClearSelectedItem();
        pcHealthState.Value = pcHealth.CurrentHealth;
        pcMaxHealthState.Value = pcHealth.MaxHealth;
        vrHealthState.Value = vrHealth.CurrentHealth;
        pcPosition.Value = pcPlayer.position;
        pcRotation.Value = pcPlayer.rotation;
        vrPosition.Value = vrPlayer.position;
        vrRotation.Value = vrPlayer.rotation;
        roundGeneration.Value++;
    }

    public override void OnNetworkDespawn()
    {
        foreach (var visual in visualProjectiles.Values)
            if (visual.view) Destroy(visual.view);
        visualProjectiles.Clear();
        if (rig)
        {
            rig.SetPositionAndRotation(oldRigPosition, oldRigRotation);
            QuestHandInput.Refresh();
        }
    }

    private bool IsVrSender(ulong id) =>
        IsServer && id != NetworkManager.ServerClientId &&
        NetworkManager.ConnectedClients.TryGetValue(id, out var client) &&
        client.PlayerObject && client.PlayerObject.TryGetComponent<CoopPlayer>(out var player) &&
        player.Role == CoopPlayer.PlayerRole.VR && player.OwnerClientId == id;

    private static bool ValidPose(Vector3 p, Quaternion q) =>
        p.sqrMagnitude <= 16f && Mathf.Abs(Quaternion.Dot(q, q) - 1f) < .1f;

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void FireProjectileRpc(Vector3 direction, bool fast, bool thrown, RpcParams rpc = default)
    {
        if (!IsVrSender(rpc.Receive.SenderClientId) || vrPlayer == null || pcHealth == null || vrHealth == null) return;
        if (roundScored || pcHealth.CurrentHealth <= 0f || vrHealth.CurrentHealth <= 0f) return;
        // Fast trigger affects only the base attack interval; item cooldown penalties remain additive.
        float cadence = vrCombat != null
            ? vrCombat.NetworkBaseAttackCooldown / (fast ? 1.5f : 1f) + vrCombat.NetworkCooldownPenalty
            : .5f / (fast ? 1.5f : 1f);
        if (Time.time < nextServerShotAt || !(direction.sqrMagnitude >= .8f && direction.sqrMagnitude <= 1.2f)) return;
        nextServerShotAt = Time.time + cadence / (thrown ? .9f : 1f);
        Vector3 origin = (vrHead ? vrHead.position : vrPlayer.position + Vector3.up * 1.25f) + direction.normalized * .6f;
        ulong projectileId = nextProjectileId++;
        Vector3 velocity = direction.normalized * (vrCombat != null ? vrCombat.NetworkProjectileSpeed : 15.6f);
        projectiles.Add(new ServerProjectile(projectileId, origin, velocity, Time.time, thrown));
        SpawnProjectileVisualRpc(projectileId, origin, velocity, vrCombat != null ? vrCombat.NetworkProjectileRadius : VRCombatTester.BaseRadius, thrown);
        BroadcastSoundRpc(0, origin);
    }

    private void SimulateServerProjectiles()
    {
        WarningDirection = "";
        for (int i = projectiles.Count - 1; i >= 0; i--)
        {
            ServerProjectile projectile = projectiles[i];
            if (projectile.thrown) projectile.velocity += Physics.gravity * Time.deltaTime;
            if (vrCombat != null && vrCombat.NetworkGuidanceEnabled && Vector3.Distance(projectile.position, pcPlayer.position + Vector3.up) <= VRCombatTester.GuidanceRange)
            {
                Vector3 aim = (pcPlayer.position + Vector3.up - projectile.position).normalized;
                projectile.velocity = Vector3.Slerp(projectile.velocity.normalized, aim, Time.deltaTime * 4f).normalized * projectile.velocity.magnitude;
            }
            Vector3 delta = projectile.velocity * Time.deltaTime;
            RaycastHit closest = default;
            bool found = TryFindServerImpact(projectile.position, delta, out closest);
            if (found)
            {
                PCHealth hitPlayer = closest.collider.GetComponentInParent<PCHealth>();
                if (projectile.thrown)
                {
                    vrCombat.Explode(closest.point);
                    BroadcastSoundRpc(1, closest.point);
                }
                else if (hitPlayer != null)
                {
                    bool blocked = hitPlayer.TryTakeProjectileDamage(vrCombat != null ? vrCombat.NetworkDamage : 25f);
                    if (blocked) { vrCombat?.ApplyNetworkMissPenalty(); BroadcastSoundRpc(3, projectile.position); }
                    else if (hitPlayer.ConsumeDrownPlate()) vrHealth.TakeDamage(30f);
                    BroadcastSoundRpc(1, closest.point);
                }
                else { vrCombat?.ApplyNetworkMissPenalty(); BroadcastSoundRpc(3, closest.point); BroadcastSoundRpc(1, closest.point); }
                WarningDirection = "";
                RemoveServerProjectile(i, projectile.id);
            }
            else if (projectile.position.y < -1f || Mathf.Abs(projectile.position.x) > 18f || Mathf.Abs(projectile.position.z) > 13f)
            { vrCombat?.ApplyNetworkMissPenalty(); BroadcastSoundRpc(3, projectile.position); RemoveServerProjectile(i, projectile.id); }
            else if (Time.time - projectile.born > 8f)
            { vrCombat?.ApplyNetworkMissPenalty(); BroadcastSoundRpc(3, projectile.position); RemoveServerProjectile(i, projectile.id); }
            else
            {
                if (projectiles.Count > 0 && vrCombat != null && vrPlayer != null && Vector3.Distance(pcPlayer.position, projectile.position) < 6f)
                {
                    Vector3 relative = pcPlayer.InverseTransformPoint(projectile.position);
                    WarningDirection = Mathf.Abs(relative.x) > Mathf.Abs(relative.z) ? (relative.x > 0f ? "오른쪽" : "왼쪽") : (relative.z > 0f ? "앞" : "뒤");
                }
                projectile.position += delta;
                projectiles[i] = projectile;
            }
        }
    }

    private void RemoveServerProjectile(int index, ulong projectileId)
    {
        projectiles.RemoveAt(index);
        DestroyProjectileVisualRpc(projectileId);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void BroadcastSoundRpc(int soundKind, Vector3 position)
    {
        if (audioEffects == null) audioEffects = FindAnyObjectByType<BattleArenaAudio>();
        if (audioEffects == null) return;
        switch (soundKind)
        {
            case 0: audioEffects.PlayShot(position); break;
            case 1: audioEffects.PlayImpact(position); break;
            case 3: audioEffects.PlayMiss(position); break;
        }
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void SpawnProjectileVisualRpc(ulong projectileId, Vector3 origin, Vector3 velocity, float radius, bool thrown)
    {
        if (visualProjectiles.ContainsKey(projectileId)) return;
        GameObject view = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        view.name = "NetworkProjectileVisual";
        view.transform.position = origin;
        view.transform.localScale = Vector3.one * Mathf.Clamp(radius * 2f, .2f, 1f);
        Collider collider = view.GetComponent<Collider>();
        if (collider != null) { collider.enabled=false; Destroy(collider); }
        if (thrown) VRCombatTester.TintThrown(view);
        else GetComponent<Semicolon.Games.BattleArena.ArenaStage>()?.Bolt(view,velocity.normalized);
        visualProjectiles.Add(projectileId, new VisualProjectile { view = view, velocity = velocity, born = Time.time, thrown = thrown });
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void DestroyProjectileVisualRpc(ulong projectileId)
    {
        if (!visualProjectiles.TryGetValue(projectileId, out VisualProjectile visual)) return;
        if (visual.view != null) Destroy(visual.view);
        visualProjectiles.Remove(projectileId);
    }

    private void UpdateProjectileVisuals()
    {
        if (visualProjectiles.Count == 0) return;
        List<ulong> expired = null;
        var keys = new List<ulong>(visualProjectiles.Keys);
        foreach (ulong id in keys)
        {
            VisualProjectile visual = visualProjectiles[id];
            if (visual.view == null || Time.time - visual.born > 9f)
            { if (visual.view != null) Destroy(visual.view); (expired ??= new List<ulong>()).Add(id); continue; }
            if (visual.thrown) visual.velocity += Physics.gravity * Time.deltaTime;
            visual.view.transform.position += visual.velocity * Time.deltaTime;
            visualProjectiles[id] = visual;
        }
        if (expired != null) foreach (ulong id in expired) visualProjectiles.Remove(id);
    }

    private bool TryFindServerImpact(Vector3 origin, Vector3 delta, out RaycastHit closest)
    {
        closest = default;
        float worldDistance = float.MaxValue;
        float pcDistance = float.MaxValue;
        RaycastHit worldHit = default, pcHit = default;
        RaycastHit[] hits = Physics.SphereCastAll(origin, VRCombatTester.BaseRadius, delta.normalized, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null || hit.collider.transform.IsChildOf(vrPlayer)) continue;
            if (hit.collider.GetComponentInParent<PCHealth>() != null)
            { if (hit.distance < pcDistance) { pcDistance = hit.distance; pcHit = hit; } }
            else if (hit.distance < worldDistance) { worldDistance = hit.distance; worldHit = hit; }
        }
        if (vrCombat != null && vrCombat.NetworkProjectileRadius > VRCombatTester.BaseRadius)
        {
            RaycastHit[] enlarged = Physics.SphereCastAll(origin, vrCombat.NetworkProjectileRadius, delta.normalized, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            foreach (RaycastHit hit in enlarged)
                if (hit.collider != null && !hit.collider.transform.IsChildOf(vrPlayer) && hit.collider.GetComponentInParent<PCHealth>() != null && hit.distance < pcDistance)
                { pcDistance = hit.distance; pcHit = hit; }
        }
        if (worldDistance == float.MaxValue && pcDistance == float.MaxValue) return false;
        closest = pcDistance < worldDistance ? pcHit : worldHit;
        return true;
    }
}
