using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Semicolon.Core
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class CoopPlayer : NetworkBehaviour
    {
        public enum PlayerRole { PC, VR }
        public PlayerRole Role => OwnerClientId == NetworkManager.ServerClientId ? PlayerRole.PC : PlayerRole.VR;
        [SerializeField] private float speed = 4f, jumpHeight = 1.2f, mouseSensitivity = 0.1f, interactDistance = 3f;
        [SerializeField] private Camera playerCamera;
        private CharacterController motor;
        private float verticalSpeed, pitch;
        private readonly NetworkVariable<Vector3> sharedPosition = new(writePerm: NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<Quaternion> sharedRotation = new(writePerm: NetworkVariableWritePermission.Owner);
        private void Awake() { motor = GetComponent<CharacterController>(); }
        public override void OnNetworkSpawn()
        {
            if (playerCamera != null) playerCamera.gameObject.SetActive(IsOwner && Role == PlayerRole.PC);
            if (IsOwner && Role == PlayerRole.PC) Cursor.lockState = CursorLockMode.Locked;
        }
        private void Update()
        {
            if (!IsSpawned) return;
            if (!IsOwner) { transform.SetPositionAndRotation(Vector3.Lerp(transform.position, sharedPosition.Value, Time.deltaTime * 15), Quaternion.Slerp(transform.rotation, sharedRotation.Value, Time.deltaTime * 15)); return; }
            if (Role == PlayerRole.PC) DrivePc();
            if (Vector3.Distance(sharedPosition.Value, transform.position) > .01f) sharedPosition.Value = transform.position;
            if (Quaternion.Angle(sharedRotation.Value, transform.rotation) > .5f) sharedRotation.Value = transform.rotation;
        }
        private void DrivePc()
        {
            var keyboard = Keyboard.current; var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;
            Vector2 look = mouse.delta.ReadValue() * mouseSensitivity;
            transform.Rotate(Vector3.up, look.x);
            pitch = Mathf.Clamp(pitch - look.y, -85, 85);
            if (playerCamera != null) playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            Vector3 move = Vector3.zero;
            if (keyboard.wKey.isPressed) move += transform.forward;
            if (keyboard.sKey.isPressed) move -= transform.forward;
            if (keyboard.dKey.isPressed) move += transform.right;
            if (keyboard.aKey.isPressed) move -= transform.right;
            motor.Move(move.normalized * speed * Time.deltaTime);
            if (motor.isGrounded && verticalSpeed < 0) verticalSpeed = -1;
            if (motor.isGrounded && keyboard.spaceKey.wasPressedThisFrame) verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * Physics.gravity.y);
            verticalSpeed += Physics.gravity.y * Time.deltaTime;
            motor.Move(Vector3.up * verticalSpeed * Time.deltaTime);
            if (keyboard.eKey.wasPressedThisFrame && playerCamera != null && Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward, out var hit, interactDistance))
                hit.collider.GetComponentInParent<NetworkButton>()?.PressRpc();
            if (keyboard.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
        }
    }
}
