using System.Text;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using System.Net.NetworkInformation;

namespace Semicolon.Core
{
    // PC는 호스트, Quest는 클라이언트로 고정한다.
    public sealed class SessionController : MonoBehaviour
    {
        [SerializeField] private ushort port = 7777;
        [SerializeField] private string hostAddress = "127.0.0.1";
        public string Status { get; private set; } = "Disconnected";
        public string HostAddress { get => hostAddress; set => hostAddress = value; }
        public ushort Port { get => port; set => port = value; }
        public string LocalAddress
        {
            get
            {
                try
                {
                    return NetworkInterface.GetAllNetworkInterfaces()
                        .Where(nic =>
                            nic.OperationalStatus == OperationalStatus.Up &&
                            nic.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                        .SelectMany(nic => nic.GetIPProperties().UnicastAddresses)
                        .Select(info => info.Address)
                        .FirstOrDefault(ip =>
                            ip.AddressFamily == AddressFamily.InterNetwork &&
                            !IPAddress.IsLoopback(ip) &&
                            !ip.ToString().StartsWith("169.254."))
                        ?.ToString() ?? "IP unavailable";
                }
                catch (System.Exception)
                {
                    return "IP unavailable";
                }
            }
        }

        private NetworkManager Manager => GetComponent<NetworkManager>();

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }
        private void Start()
        {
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
            Manager.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", port, "0.0.0.0");
            Status = Manager.StartHost() ? "Hosting" : "Host failed";
        }
        public void StartClient()
        {
            if (Manager.IsListening) return;
            Manager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes("VR");
            Manager.GetComponent<UnityTransport>().SetConnectionData(hostAddress, port);
            Status = Manager.StartClient() ? "Connecting" : "Client start failed";
        }
        public void Stop()
        {
            if (Manager.IsListening) Manager.Shutdown();
            Status = "Disconnected";
        }
        private void OnConnected(ulong id) { Status = "Connected: " + Manager.ConnectedClientsIds.Count + "/2"; }
        private void OnDisconnected(ulong id)
        {
            Status = Manager.IsHost ? "Peer disconnected" :
                string.IsNullOrEmpty(Manager.DisconnectReason) ? "Disconnected or timed out" : Manager.DisconnectReason;
        }
        private void OnTransportFailure() { Status = "Transport failure"; }
    }
}
