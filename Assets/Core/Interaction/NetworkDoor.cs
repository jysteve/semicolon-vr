using Unity.Netcode;
using UnityEngine;

namespace Semicolon.Core
{
    public sealed class NetworkDoor : NetworkBehaviour
    {
        [SerializeField] private Vector3 openOffset = new(0, 3, 0);
        private Vector3 closedPosition;
        private readonly NetworkVariable<bool> open = new();
        private void Awake() { closedPosition = transform.position; }
        private void Update() { transform.position = Vector3.Lerp(transform.position, closedPosition + (open.Value ? openOffset : Vector3.zero), Time.deltaTime * 5); }
        public void Toggle() { if (IsServer) open.Value = !open.Value; }
        public void SetOpen(bool value) { if (IsServer) open.Value = value; }
    }
}
