using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Semicolon.Core
{
    // 테스트용 IMGUI. Quest에서는 시야에 고정된 UI가 아니므로 실제 기기용 UI로 교체해야 한다.
    public sealed class SessionHud : MonoBehaviour
    {
        [SerializeField] private SessionController session;
        private string address = "127.0.0.1", portText = "7777";
        private Camera bootstrapCamera;
        private AudioListener bootstrapListener;

        private void Awake()
        {
            if (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer || Camera.allCamerasCount > 0) return;
            var cameraObject = new GameObject("PC Bootstrap Camera");
            cameraObject.transform.SetParent(transform, false);
            bootstrapCamera = cameraObject.AddComponent<Camera>();
            bootstrapCamera.clearFlags = CameraClearFlags.SolidColor;
            bootstrapCamera.backgroundColor = new Color(.08f, .12f, .19f);
            bootstrapListener = cameraObject.AddComponent<AudioListener>();
        }

        private void LateUpdate()
        {
            if (bootstrapCamera == null) return;
            bool hasOtherCamera = false;
            foreach (var camera in Camera.allCameras)
                if (camera != bootstrapCamera) { hasOtherCamera = true; break; }
            bootstrapCamera.enabled = !hasOtherCamera;
            bootstrapListener.enabled = !hasOtherCamera;
        }
        private void OnGUI()
        {
            if (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer) return;
            if (SceneManager.GetActiveScene().name == "BattleArena") return;
            GUILayout.BeginArea(new Rect(15, 15, 300, 340), GUI.skin.box);
            GUILayout.Label("Semicolon LAN Test");
            GUILayout.Label(session == null ? "No session" : session.Status);
            if (session != null) GUILayout.Label("Host IP: " + session.LocalAddress + ":" + session.Port);
            GUILayout.Label("Players: " + (NetworkManager.Singleton == null ? 0 : NetworkManager.Singleton.ConnectedClientsIds.Count));
            GUILayout.Label("Scene: " + SceneManager.GetActiveScene().name);
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                address = GUILayout.TextField(address);
                portText = GUILayout.TextField(portText);
                if (session != null && ushort.TryParse(portText, out var port))
                {
                    session.HostAddress = address; session.Port = port;
                    if (GUILayout.Button("Start PC Host")) session.StartHost();
                }
            }
            var gameState = FindAnyObjectByType<CoopGameState>();
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost &&
                NetworkManager.Singleton.ConnectedClientsIds.Count == 2)
                GUILayout.Label("Quest player selects the map.");
            if (gameState != null)
                GUILayout.Label("Game: " + gameState.Phase.Value);
            GUILayout.EndArea();
        }
    }
}
