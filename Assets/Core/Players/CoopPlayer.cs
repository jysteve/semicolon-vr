using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Semicolon.Core
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class CoopPlayer : NetworkBehaviour
    {
        public enum PlayerRole { PC, VR }
        public PlayerRole Role => OwnerClientId == NetworkManager.ServerClientId ? PlayerRole.PC : PlayerRole.VR;
        [SerializeField] private float speed = 4f, sprintSpeed = 7f, jumpHeight = 1.2f, mouseSensitivity = 0.1f, interactDistance = 3f;
        [SerializeField] private Camera playerCamera;
        private CharacterController motor;
        private float verticalSpeed, pitch;
        private readonly NetworkVariable<Vector3> sharedPosition = new(writePerm: NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<Quaternion> sharedRotation = new(writePerm: NetworkVariableWritePermission.Owner);
        private float lastSceneRequestTime;
        private GameObject avatar;
        private void Awake() { motor = GetComponent<CharacterController>(); }
        public override void OnNetworkSpawn()
        {
            if (playerCamera != null) playerCamera.gameObject.SetActive(IsOwner && Role == PlayerRole.PC);
            if (IsOwner && Role == PlayerRole.PC) Cursor.lockState = CursorLockMode.Locked;
            if (motor != null) motor.enabled = Role == PlayerRole.PC;
            BuildAvatar();
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (IsOwner) PlaceForScene(SceneManager.GetActiveScene().name);
        }
        public override void OnNetworkDespawn()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (avatar != null) Destroy(avatar);
            if (IsOwner && Role == PlayerRole.PC) Cursor.lockState = CursorLockMode.None;
        }

        private void BuildAvatar()
        {
            var oldRenderer = GetComponent<Renderer>();
            var oldMaterial = oldRenderer != null ? oldRenderer.sharedMaterial : null;
            if (oldRenderer != null) oldRenderer.enabled = false;
            if (IsOwner || Role != PlayerRole.PC) return;
            avatar = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            avatar.name = "PC character body";
            avatar.transform.SetParent(transform, false);
            avatar.transform.localScale = new Vector3(.75f, .9f, .75f);
            Destroy(avatar.GetComponent<Collider>());
            if (oldMaterial != null) avatar.GetComponent<Renderer>().sharedMaterial = oldMaterial;
            string scene = SceneManager.GetActiveScene().name;
            avatar.SetActive(scene != "PuzzleStation" && scene != "BattleArena");
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (avatar != null) avatar.SetActive(scene.name != "PuzzleStation" && scene.name != "BattleArena");
            if (IsSpawned && IsOwner) PlaceForScene(scene.name);
        }

        private void PlaceForScene(string sceneName)
        {
            if (Role == PlayerRole.VR)
            {
                if (sceneName == "PuzzleStation" || sceneName == "Bootstrap")
                    transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                return;
            }
            bool inBattle = sceneName == "BattleArena";
            if (playerCamera != null) playerCamera.gameObject.SetActive(!inBattle);
            if (inBattle)
            {
                motor.enabled = false;
                verticalSpeed = 0f;
                return;
            }
            if (sceneName != "JumpMap" && sceneName != "PuzzleStation" && sceneName != "TestRoom" && sceneName != "Bootstrap") return;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (motor != null) motor.enabled = false;
            transform.SetPositionAndRotation(sceneName == "JumpMap" ? new Vector3(0f, 2f, 0f) : Vector3.zero, Quaternion.identity);
            verticalSpeed = 0f;
            pitch = 0f;
            if (playerCamera != null) playerCamera.transform.localRotation = Quaternion.identity;
            if (motor != null) motor.enabled = true;
        }
        private void Update()
        {
            if (!IsSpawned) return;
            if (!IsOwner) { transform.SetPositionAndRotation(Vector3.Lerp(transform.position, sharedPosition.Value, Time.deltaTime * 15), Quaternion.Slerp(transform.rotation, sharedRotation.Value, Time.deltaTime * 15)); return; }
            if (Role == PlayerRole.PC && motor.enabled) DrivePc();
            if (Vector3.Distance(sharedPosition.Value, transform.position) > .01f) sharedPosition.Value = transform.position;
            if (Quaternion.Angle(sharedRotation.Value, transform.rotation) > .5f) sharedRotation.Value = transform.rotation;
        }
        private void DrivePc()
        {
            var keyboard = Keyboard.current; var mouse = Mouse.current;
            if (keyboard == null) return;
            Vector2 look = mouse != null ? mouse.delta.ReadValue() * mouseSensitivity : Vector2.zero;
            transform.Rotate(Vector3.up, look.x);
            pitch = Mathf.Clamp(pitch - look.y, -85, 85);
            if (playerCamera != null) playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            Vector3 move = Vector3.zero;
            if (keyboard.wKey.isPressed) move += transform.forward;
            if (keyboard.sKey.isPressed) move -= transform.forward;
            if (keyboard.dKey.isPressed) move += transform.right;
            if (keyboard.aKey.isPressed) move -= transform.right;
            bool sprinting = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            motor.Move(move.normalized * (sprinting ? sprintSpeed : speed) * Time.deltaTime);
            if (motor.isGrounded && verticalSpeed < 0) verticalSpeed = -1;
            if (motor.isGrounded && keyboard.spaceKey.wasPressedThisFrame) verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * Physics.gravity.y);
            verticalSpeed += Physics.gravity.y * Time.deltaTime;
            motor.Move(Vector3.up * verticalSpeed * Time.deltaTime);
            if (keyboard.eKey.wasPressedThisFrame && playerCamera != null && Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward, out var hit, interactDistance))
                hit.collider.GetComponentInParent<NetworkButton>()?.PressRpc();
            if (keyboard.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void RequestSceneRpc(string sceneName, bool restart = false, RpcParams rpcParams = default)
        {
            string currentScene = SceneManager.GetActiveScene().name;
            if (!IsServer || Role != PlayerRole.VR || rpcParams.Receive.SenderClientId != OwnerClientId ||
                NetworkManager.ConnectedClientsIds.Count != 2 ||
                (sceneName != "JumpMap" && sceneName != "PuzzleStation" && sceneName != "BattleArena" && sceneName != "TestRoom" && sceneName != "Bootstrap") ||
                (restart ? (currentScene != "JumpMap" && currentScene != "PuzzleStation" && currentScene != "BattleArena") || sceneName != currentScene : sceneName == currentScene) ||
                !Application.CanStreamedLevelBeLoaded(sceneName) ||
                (lastSceneRequestTime > 0f && Time.time - lastSceneRequestTime < .2f)) return;
            var result = NetworkManager.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            if (result != Unity.Netcode.SceneEventProgressStatus.Started)
                Debug.LogError("Network scene load failed: " + sceneName + " (" + result + ")");
            else lastSceneRequestTime = Time.time;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void RequestGameActionRpc(bool begin, RpcParams rpcParams = default)
        {
            if (!IsServer || Role != PlayerRole.VR || rpcParams.Receive.SenderClientId != OwnerClientId ||
                NetworkManager.ConnectedClientsIds.Count != 2 || SceneManager.GetActiveScene().name != "TestRoom") return;
            var game = FindAnyObjectByType<CoopGameState>();
            if (game == null) return;
            if (begin) game.Begin();
            else game.Restart();
        }
    }
}
