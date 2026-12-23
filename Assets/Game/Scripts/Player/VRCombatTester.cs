using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using Unity.Netcode;
using Keyboard = UnityEngine.InputSystem.Keyboard;
using Key = UnityEngine.InputSystem.Key;


public sealed class VRCombatTester : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float projectileSpeed = 12f;
    [SerializeField] private float damage = 25f;
    [SerializeField] private float missedShotDamage = 10f;
    [SerializeField] private float fireCooldown = 0.4f;
    [SerializeField] private KeyCode testFireKey = KeyCode.T;
    [Header("PC VR Simulator (no headset)")]
    [SerializeField] private bool allowKeyboardSimulator = true;
    [SerializeField] private float simulatorMoveSpeed = 5f;
    [SerializeField] private float simulatorTurnSpeed = 100f;
    private float bonusDamage;
    private float speedMultiplier = 1.365f;
    private float radiusMultiplier = 1f;
    private float missDamageReduction;
    private float cooldownAdjustment;
    private readonly HashSet<GameObject> thrownShots = new();
    private bool gripWasPressed;
    public const float ExplosionRadius = 2.5f;
    private float cooldownPenalty;
    private bool overchargeMiss;
    private bool guidanceEnabled;
    private bool warningSensorEnabled;
    public string WarningDirection { get; private set; }
    public const float BaseRadius = .135f;
    public const float GuidanceRange = 6f;
    private readonly Dictionary<GameObject, float> shotBornAt = new Dictionary<GameObject, float>();
    private float nextFireTime;
    private bool triggerWasPressed;
    private bool fastAttackHeld;
    private VRHealth vrHealth;
    private bool roundControlEnabled = true;
    private BattleArenaNetworkSession networkSession;
    private BattleArenaAudio audioEffects;
    public float AttackCooldownRemaining => Mathf.Max(0f, nextFireTime - Time.time);
    public float AttackCooldownReady => (Mathf.Max(.05f, fireCooldown + cooldownAdjustment)) <= 0f ? 1f : 1f - Mathf.Clamp01(AttackCooldownRemaining / (Mathf.Max(.05f, fireCooldown + cooldownAdjustment)));
    public float NetworkDamage => damage + bonusDamage;
    public float NetworkProjectileSpeed => projectileSpeed * speedMultiplier;
    public float NetworkProjectileRadius => BaseRadius * radiusMultiplier;
    public float NetworkAttackCooldown => (Mathf.Max(.05f, fireCooldown + cooldownAdjustment)) + cooldownPenalty;
    public float NetworkBaseAttackCooldown => Mathf.Max(.05f, fireCooldown + cooldownAdjustment);
    public float NetworkCooldownPenalty => cooldownPenalty;
    public bool NetworkGuidanceEnabled => guidanceEnabled;
    public void ApplyNetworkMissPenalty() => ApplyMissPenalty("server authoritative miss");
    private readonly List<GameObject> shots = new List<GameObject>();
    private readonly List<Vector3> previous = new List<Vector3>();

    private void Start()
    {
        networkSession = FindAnyObjectByType<BattleArenaNetworkSession>();
        audioEffects = FindAnyObjectByType<BattleArenaAudio>();
        vrHealth = GetComponent<VRHealth>();
        if (vrHealth == null) vrHealth = gameObject.AddComponent<VRHealth>();
        if (target == null) { var pc = GameObject.Find("PCPlayer"); if (pc != null) target = pc.transform; }
    }

    private void Update()
    {
        if (!roundControlEnabled || (networkSession && networkSession.IsNetworkLive)) return;
        WarningDirection = "";
        SimulateRigWithKeyboard();
        if (Keyboard.current != null && System.Enum.TryParse(testFireKey.ToString(), out Key key) && Keyboard.current[key].wasPressedThisFrame) Fire();
        if (Keyboard.current?.gKey.wasPressedThisFrame == true) Fire(true);
        UnityEngine.XR.InputDevice rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        bool triggerPressed = rightHand.isValid && rightHand.TryGetFeatureValue(CommonUsages.triggerButton, out bool pressed) && pressed;
        if (triggerPressed && !triggerWasPressed) Fire();
        triggerWasPressed = triggerPressed;
        bool grip = rightHand.isValid && rightHand.TryGetFeatureValue(CommonUsages.gripButton, out bool held) && held;
        if (grip && !gripWasPressed) Fire(true);
        gripWasPressed = grip;
        fastAttackHeld = triggerPressed;
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            var shot = shots[i];
            if (shot == null) { shots.RemoveAt(i); previous.RemoveAt(i); continue; }
            Vector3 from = previous[i];
            if (warningSensorEnabled && target != null && Vector3.Distance(target.position, shot.transform.position) < 6f)
            {
                Vector3 relative = target.InverseTransformPoint(shot.transform.position);
                WarningDirection = Mathf.Abs(relative.x) > Mathf.Abs(relative.z) ? (relative.x > 0f ? "오른쪽" : "왼쪽") : (relative.z > 0f ? "앞" : "뒤");
            }
            Vector3 velocity = projectileVelocities[shot];
            if (thrownShots.Contains(shot)) velocity += Physics.gravity * Time.deltaTime;
            if (guidanceEnabled && target != null && Vector3.Distance(shot.transform.position, target.position + Vector3.up) <= GuidanceRange)
            {
                Vector3 aim = (target.position + Vector3.up - shot.transform.position).normalized;
                velocity = Vector3.Slerp(velocity.normalized, aim, Time.deltaTime * 4f).normalized * velocity.magnitude;
                projectileVelocities[shot] = velocity;
            }
            projectileVelocities[shot] = velocity;
            Vector3 to = from + velocity * Time.deltaTime;
            Vector3 delta = to - from;
            if (delta.sqrMagnitude > 0.000001f && TryGetFirstImpact(from, delta, out RaycastHit hit))
            {
                var health = hit.collider.GetComponentInParent<PCHealth>();
                if (thrownShots.Remove(shot)) Explode(hit.point);
                else if (health != null)
                {
                    bool blocked = health.TryTakeProjectileDamage(damage + bonusDamage);
                    if (blocked) ApplyMissPenalty("PC emergency shield");
                    else if (health.ConsumeDrownPlate()) vrHealth?.TakeDamage(30f);
                    audioEffects?.PlayImpact(hit.point);
                }
                else { ApplyMissPenalty($"hit {hit.collider.name}"); audioEffects?.PlayImpact(hit.point); }
                Destroy(shot); projectileVelocities.Remove(shot); shotBornAt.Remove(shot); shots.RemoveAt(i); previous.RemoveAt(i); continue;
            }
            shot.transform.forward = velocity.normalized;
            shot.transform.position = to; previous[i] = to;
            if (to.y < -1f || Mathf.Abs(to.x) > 18f || Mathf.Abs(to.z) > 13f || Vector3.Distance(to, transform.position) > 80f)
            {
                ApplyMissPenalty("left the arena");
                Destroy(shot); projectileVelocities.Remove(shot); shotBornAt.Remove(shot); shots.RemoveAt(i); previous.RemoveAt(i);
            }
        }
    }

    private void SimulateRigWithKeyboard()
    {
        if (!allowKeyboardSimulator || XRSettings.isDeviceActive) return;
        float turn = (Keyboard.current?.oKey.isPressed == true ? 1f : 0f) - (Keyboard.current?.uKey.isPressed == true ? 1f : 0f);
        transform.Rotate(Vector3.up, turn * simulatorTurnSpeed * Time.deltaTime, Space.World);
        float forward = (Keyboard.current?.iKey.isPressed == true ? 1f : 0f) - (Keyboard.current?.kKey.isPressed == true ? 1f : 0f);
        float strafe = (Keyboard.current?.lKey.isPressed == true ? 1f : 0f) - (Keyboard.current?.jKey.isPressed == true ? 1f : 0f);
        Vector3 move = transform.forward * forward + transform.right * strafe;
        if (move.sqrMagnitude > 1f) move.Normalize();
        transform.position += move * simulatorMoveSpeed * Time.deltaTime;
    }

    public void SetRoundControlEnabled(bool enabled) => roundControlEnabled = enabled;
    public void ApplyItem(BattleItemId id)
    {
        switch (id)
        {
            case BattleItemId.VrPressureLauncher: bonusDamage += 10f; break;
            case BattleItemId.VrLightProjectile: speedMultiplier *= 1.2f; break;
            case BattleItemId.VrExpandedWarhead: radiusMultiplier *= 1.2f; break;
            case BattleItemId.VrRapidFire: cooldownAdjustment -= .15f; break;
            case BattleItemId.VrSteadyGrip: cooldownAdjustment += .15f; speedMultiplier *= 1.4f; break;
            case BattleItemId.VrShield: missDamageReduction += 1f; break;
            case BattleItemId.VrGuidance: guidanceEnabled = true; break;
            case BattleItemId.PcWarningSensor: warningSensorEnabled = true; break;
            case BattleItemId.VrOvercharge: bonusDamage += 25f; overchargeMiss = true; break;
            case BattleItemId.VrQuickReload: cooldownAdjustment -= .25f; missDamageReduction += 3f; break;
            case BattleItemId.VrBreakerShot: bonusDamage += 25f; speedMultiplier *= 1.15f; cooldownPenalty += .5f; break;
        }
    }
    public void EnableWarningSensor() => warningSensorEnabled = true;

    public void ResetForRound(Vector3 spawnPosition)
    {
        foreach (GameObject shot in shots) if (shot != null) Destroy(shot);
        thrownShots.Clear(); gripWasPressed = false;
        shots.Clear(); previous.Clear(); projectileVelocities.Clear(); shotBornAt.Clear();
        nextFireTime = 0f; triggerWasPressed = false; fastAttackHeld = false;
        transform.SetPositionAndRotation(spawnPosition, Quaternion.LookRotation(Vector3.left));
    }

    private void ApplyMissPenalty(string reason)
    {
        float amount = Mathf.Max(0f, missedShotDamage - missDamageReduction + (overchargeMiss ? 10f : 0f));
        if (vrHealth != null) vrHealth.TakeDamage(amount);
        if (networkSession == null || !networkSession.IsNetworkLive) audioEffects?.PlayMiss(transform.position);
        Debug.Log($"VR missed shot ({reason}) and took {amount:0.#} damage.", this);
    }

    public void Fire() => Fire(false);

    public void Fire(bool thrown) => Fire(thrown, null);
    public void FireTracked(Vector3 direction, bool fast, bool thrown)
    {
        fastAttackHeld = fast;
        Fire(thrown, direction);
    }

    private void Fire(bool thrown, Vector3? trackedDirection)
    {
        if (!roundControlEnabled) return;
        if (Time.time < nextFireTime) return;
        float cooldown = Mathf.Max(.05f, fireCooldown + cooldownAdjustment);
        nextFireTime = Time.time + (cooldown / (fastAttackHeld ? 1.5f : 1f) + cooldownPenalty) / (thrown ? .9f : 1f);
        Vector3 origin = transform.position + Vector3.up * 1.25f + transform.forward * 0.6f;
        Vector3 direction = transform.forward;
        UnityEngine.XR.InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        if (head.isValid && head.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 headPosition) &&
            head.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion headRotation))
        {
            Quaternion worldHeadRotation = transform.rotation * headRotation;
            origin = transform.TransformPoint(headPosition) + worldHeadRotation * Vector3.forward * 0.2f;
            direction = (worldHeadRotation * Vector3.forward).normalized;
        }
        if (trackedDirection.HasValue) direction = trackedDirection.Value.normalized;
        if (networkSession != null && networkSession.IsNetworkLive && !networkSession.IsServer)
        {
            networkSession.RequestProjectile(direction, damage + bonusDamage, projectileSpeed * speedMultiplier, radiusMultiplier, fastAttackHeld, thrown);
            return;
        }
        audioEffects?.PlayShot(origin);
        var shot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shot.name = "PracticeProjectile"; shot.transform.position = origin; shot.transform.localScale = Vector3.one * (2f * NetworkProjectileRadius);
        Collider projectileCollider = shot.GetComponent<Collider>();
        if (projectileCollider != null) { projectileCollider.enabled=false; Destroy(projectileCollider); }
        if (!thrown) audioEffects?.GetComponent<Semicolon.Games.BattleArena.ArenaStage>()?.Bolt(shot,direction);
        if (thrown) { thrownShots.Add(shot); TintThrown(shot); }
        shots.Add(shot); previous.Add(origin);
        shot.transform.forward = direction;
        // Store velocity on the projectile transform scale-free by using a lightweight component-free map.
        projectileVelocities[shot] = direction * projectileSpeed * speedMultiplier;
        shotBornAt[shot] = Time.time;
    }

    public static void TintThrown(GameObject shot)
    {
        var renderer = shot.GetComponent<Renderer>();
        var properties = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(properties);
        properties.SetColor("_BaseColor", new Color32(8, 48, 150, 255));
        renderer.SetPropertyBlock(properties);

        var halo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        halo.name = "Thrown Projectile / Sky Blue Shell";
        halo.transform.SetParent(shot.transform, false);
        halo.transform.localScale = Vector3.one * 1.34f;
        var collider = halo.GetComponent<Collider>();
        if (collider) Destroy(collider);
        var haloRenderer = halo.GetComponent<Renderer>();
        haloRenderer.GetPropertyBlock(properties);
        properties.SetColor("_BaseColor", new Color32(70, 220, 255, 255));
        haloRenderer.SetPropertyBlock(properties);
    }

    public void Explode(Vector3 point)
    {
        var victims = new HashSet<PCHealth>();
        foreach (var collider in Physics.OverlapSphere(point, ExplosionRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        {
            var health = collider.GetComponentInParent<PCHealth>();
            if (health) victims.Add(health);
        }
        bool hit = false;
        foreach (var health in victims)
        {
            bool blocked = health.TryTakeProjectileDamage(Mathf.Max(0f, NetworkDamage - 5f));
            if (!blocked) hit = true;
            if (!blocked && health.ConsumeDrownPlate()) vrHealth?.TakeDamage(30f);
        }
        if (!hit) ApplyNetworkMissPenalty();
        audioEffects?.PlayImpact(point);
    }

    private readonly Dictionary<GameObject, Vector3> projectileVelocities = new Dictionary<GameObject, Vector3>();

    private bool TryGetFirstImpact(Vector3 from, Vector3 delta, out RaycastHit closestHit)
    {
        closestHit = default;
        RaycastHit[] standardHits = Physics.SphereCastAll(from, BaseRadius, delta.normalized, delta.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        float nearestWorldDistance = float.MaxValue;
        RaycastHit nearestWorld = default;
        float nearestPcDistance = float.MaxValue;
        RaycastHit nearestPc = default;
        foreach (RaycastHit hit in standardHits)
        {
            if (hit.collider == null || hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.collider.GetComponentInParent<PCHealth>() != null)
            {
                if (hit.distance < nearestPcDistance) { nearestPcDistance = hit.distance; nearestPc = hit; }
            }
            else if (hit.distance < nearestWorldDistance) { nearestWorldDistance = hit.distance; nearestWorld = hit; }
        }

        if (radiusMultiplier > 1f)
        {
            RaycastHit[] enlargedHits = Physics.SphereCastAll(from, BaseRadius * radiusMultiplier, delta.normalized, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            foreach (RaycastHit hit in enlargedHits)
                if (hit.collider != null && !hit.collider.transform.IsChildOf(transform) &&
                    hit.collider.GetComponentInParent<PCHealth>() != null && hit.distance < nearestPcDistance)
                { nearestPcDistance = hit.distance; nearestPc = hit; }
        }

        if (nearestPcDistance < nearestWorldDistance) { closestHit = nearestPc; return true; }
        if (nearestWorldDistance < float.MaxValue) { closestHit = nearestWorld; return true; }
        if (nearestPcDistance < float.MaxValue) { closestHit = nearestPc; return true; }
        return false;
    }
}
