using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.InputSystem;

public sealed class VRCombatTester : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float projectileSpeed = 12f;
    [SerializeField] private float damage = 10f;
    [SerializeField] private float fireCooldown = 0.5f;
    [SerializeField] private KeyCode testFireKey = KeyCode.T;
    private float nextFireTime;
    private bool triggerWasPressed;
    private bool fastAttackHeld;
    private bool networkMode;
    private bool authoritative;
    public event System.Action<Vector3, Vector3> ShotFired;
    public float AttackCooldownRemaining => Mathf.Max(0f, nextFireTime - Time.time);
    public float AttackCooldownReady => fireCooldown <= 0f ? 1f : 1f - Mathf.Clamp01(AttackCooldownRemaining / fireCooldown);
    private readonly List<GameObject> shots = new List<GameObject>();
    private readonly List<Vector3> previous = new List<Vector3>();

    private void Start()
    {
        if (target == null) { var pc = GameObject.Find("PCPlayer"); if (pc != null) target = pc.transform; }
    }

    private void Update()
    {
        if (!networkMode)
        {
            if (System.Enum.TryParse<Key>(testFireKey.ToString(), true, out var key) &&
                key != Key.None && Keyboard.current?[key].wasPressedThisFrame == true) Fire();
            UnityEngine.XR.InputDevice rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            bool triggerPressed = rightHand.isValid && rightHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out bool pressed) && pressed;
            fastAttackHeld = triggerPressed;
            if (triggerPressed && !triggerWasPressed) Fire();
            triggerWasPressed = triggerPressed;
        }
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            var shot = shots[i];
            if (shot == null) { shots.RemoveAt(i); previous.RemoveAt(i); continue; }
            Vector3 from = previous[i];
            Vector3 to = from + projectileVelocities[shot] * Time.deltaTime;
            Vector3 delta = to - from;
            if (delta.sqrMagnitude > 0.000001f && TryGetFirstImpact(from, delta, out RaycastHit hit))
            {
                var health = hit.collider.GetComponentInParent<PCHealth>();
                if (health != null && (!networkMode || authoritative)) health.TakeDamage(damage);
                Destroy(shot); projectileVelocities.Remove(shot); shots.RemoveAt(i); previous.RemoveAt(i); continue;
            }
            shot.transform.position = to; previous[i] = to;
            if (to.y < -5f || Vector3.Distance(to, transform.position) > 80f) { Destroy(shot); projectileVelocities.Remove(shot); shots.RemoveAt(i); previous.RemoveAt(i); }
        }
    }

    public void Fire()
    {
        if (networkMode && !authoritative) return;
        if (Time.time < nextFireTime) return;
        nextFireTime = Time.time + fireCooldown / (fastAttackHeld ? 1.5f : 1f);
        Vector3 origin = transform.position + Vector3.up * 1.25f + transform.forward * 0.6f;
        Vector3 direction = target != null ? (target.position - origin).normalized : transform.forward;
        SpawnProjectile(origin, direction);
        ShotFired?.Invoke(origin, direction);
    }

    public void ConfigureNetwork(bool server, Transform pc)
    {
        networkMode = true;
        authoritative = server;
        target = pc;
        fastAttackHeld = true;
    }

    public void PlayRemoteShot(Vector3 origin, Vector3 direction)
    {
        if (!networkMode || authoritative) return;
        nextFireTime = Time.time + fireCooldown / 1.5f;
        SpawnProjectile(origin, direction);
    }

    private void SpawnProjectile(Vector3 origin, Vector3 direction)
    {
        var shot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shot.name = "PracticeProjectile"; shot.transform.position = origin; shot.transform.localScale = Vector3.one * 0.3f;
        Collider projectileCollider = shot.GetComponent<Collider>();
        if (projectileCollider != null) Destroy(projectileCollider);
        shots.Add(shot); previous.Add(origin);
        shot.transform.forward = direction;
        // Store velocity on the projectile transform scale-free by using a lightweight component-free map.
        projectileVelocities[shot] = direction * projectileSpeed;
    }

    private void OnDestroy()
    {
        foreach (var shot in shots) if (shot) Destroy(shot);
        shots.Clear();
        previous.Clear();
        projectileVelocities.Clear();
    }

    private readonly Dictionary<GameObject, Vector3> projectileVelocities = new Dictionary<GameObject, Vector3>();

    private bool TryGetFirstImpact(Vector3 from, Vector3 delta, out RaycastHit closestHit)
    {
        closestHit = default;
        RaycastHit[] hits = Physics.SphereCastAll(from, 0.15f, delta.normalized, delta.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        if (hits.Length == 0) return false;

        int closestIndex = -1;
        float closestDistance = float.MaxValue;
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider == null || hits[i].collider.transform.IsChildOf(transform)) continue;
            if (hits[i].distance >= closestDistance) continue;
            closestDistance = hits[i].distance;
            closestIndex = i;
        }
        if (closestIndex < 0) return false;
        closestHit = hits[closestIndex];
        return true;
    }
}
