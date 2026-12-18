using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

namespace Semicolon.Core
{
    public sealed class NetworkButton : NetworkBehaviour
    {
        [SerializeField] private UnityEvent onPressed = new UnityEvent();
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void PressRpc(RpcParams rpc = default)
        {
            if (NetworkManager.ConnectedClientsIds.Contains(rpc.Receive.SenderClientId)) PressClientRpc();
        }
        [Rpc(SendTo.ClientsAndHost)] private void PressClientRpc() { onPressed?.Invoke(); }
        public void SetOnPressed(UnityEvent callback) { onPressed = callback; }
    }
}
