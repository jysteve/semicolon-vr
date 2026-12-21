using System.Text;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Semicolon.Core
{
    // PC는 호스트, Quest는 클라이언트로 고정한다.
    public sealed class SessionController : MonoBehaviour
    {
        [SerializeField] private ushort port = 7777;
        [SerializeField] private string hostAddress = "127.0.0.1";
        private bool sceneEventsAttached;
        public string Status { get; private set; } = "Disconnected";
        public string HostAddress { get => hostAddress; set => hostAddress = value; }
        public ushort Port { get => port; set => port = value; }
        public string LocalAddress
        {
            get
            {
                try
                {
                    return Dns.GetHostAddresses(Dns.GetHostName())
                        .FirstOrDefault(ip => ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))?.ToString() ?? "IP unavailable";
                }
                catch (SocketException) { return "IP unavailable"; }
            }
        }
        private NetworkManager Manager => GetComponent<NetworkManager>();

        private void Awake()
        {
            // Returning to Bootstrap loads its scene copy while the active session persists.
            if (NetworkManager.Singleton != null && NetworkManager.Singleton != Manager)
            {
                Destroy(gameObject);
                return;
            }
            DontDestroyOnLoad(gameObject);
        }
        private void Start()
        {
            if (NetworkManager.Singleton != Manager) return;
            Manager.NetworkConfig.ConnectionApproval = true;
            Manager.OnClientConnectedCallback += OnConnected;
            Manager.OnClientDisconnectCallback += OnDisconnected;
            Manager.OnTransportFailure += OnTransportFailure;
            Manager.ConnectionApprovalCallback = Approve;
        }
        private void OnDestroy()
        {
            if (Manager == null) return;
            Manager.OnClientConnectedCallback -= OnConnected;
            Manager.OnClientDisconnectCallback -= OnDisconnected;
            Manager.OnTransportFailure -= OnTransportFailure;
            if (sceneEventsAttached && Manager.SceneManager != null)
                Manager.SceneManager.OnSceneEvent -= OnSceneEvent;
            if (Manager.ConnectionApprovalCallback == Approve) Manager.ConnectionApprovalCallback = null;
        }
        private void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            bool isHost = request.ClientNetworkId == NetworkManager.ServerClientId;
            bool validRole = isHost || Encoding.UTF8.GetString(request.Payload) == "VR";
            bool available = Manager.ConnectedClientsIds.Count < 2;
            response.Approved = validRole && available;
            response.CreatePlayerObject = response.Approved;
            response.Reason = !validRole ? "VR role required" : !available ? "Session full" : "";
        }
        public void StartHost()
        {
            if (Manager.IsListening) return;
            if (SceneManager.GetActiveScene().name != "Bootstrap")
            {
                Status = "Open Bootstrap before starting the host";
                return;
            }
            Manager.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", port, "0.0.0.0");
            bool started = Manager.StartHost();
            Status = started ? "Hosting" : "Host failed";
            if (started) AttachSceneEvents();
        }
        public void StartClient()
        {
            if (Manager.IsListening) return;
            Manager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes("VR");
            Manager.GetComponent<UnityTransport>().SetConnectionData(hostAddress, port);
            bool started = Manager.StartClient();
            Status = started ? "Connecting" : "Client start failed";
            if (started) AttachSceneEvents();
        }
        public void Stop()
        {
            if (sceneEventsAttached && Manager.SceneManager != null)
                Manager.SceneManager.OnSceneEvent -= OnSceneEvent;
            sceneEventsAttached = false;
            if (Manager.IsListening) Manager.Shutdown();
            Status = "Disconnected";
        }
        private void AttachSceneEvents()
        {
            if (sceneEventsAttached || Manager.SceneManager == null) return;
            Manager.SceneManager.OnSceneEvent += OnSceneEvent;
            sceneEventsAttached = true;
        }
        private void OnConnected(ulong id) { Status = "Connected: " + Manager.ConnectedClientsIds.Count + "/2"; }
        private void OnDisconnected(ulong id)
        {
            Status = Manager.IsHost ? "Peer disconnected" :
                string.IsNullOrEmpty(Manager.DisconnectReason) ? "Disconnected or timed out" : Manager.DisconnectReason;
        }
        private void OnTransportFailure() { Status = "Transport failure"; }
        private void OnSceneEvent(SceneEvent sceneEvent)
        {
            if (sceneEvent.SceneEventType != SceneEventType.LoadComplete &&
                sceneEvent.SceneEventType != SceneEventType.LoadEventCompleted) return;
            Debug.Log("Network scene " + sceneEvent.SceneEventType + ": " + sceneEvent.SceneName +
                      " client=" + sceneEvent.ClientId + " local=" + SceneManager.GetActiveScene().name);
            if (sceneEvent.SceneEventType == SceneEventType.LoadEventCompleted)
                Status = "Scene: " + sceneEvent.SceneName + " (" + Manager.ConnectedClientsIds.Count + "/2)";
        }
    }
}
