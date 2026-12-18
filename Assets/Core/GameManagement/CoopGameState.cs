using Unity.Netcode;
using UnityEngine;

namespace Semicolon.Core
{
    public enum MatchPhase { Waiting, Playing, Won, Lost }
    public sealed class CoopGameState : NetworkBehaviour
    {
        public readonly NetworkVariable<MatchPhase> Phase = new();
        public void Begin() { if (IsServer && NetworkManager.ConnectedClientsIds.Count == 2) Phase.Value = MatchPhase.Playing; }
        public void Win() { if (IsServer && Phase.Value == MatchPhase.Playing) Phase.Value = MatchPhase.Won; }
        public void Lose() { if (IsServer && Phase.Value == MatchPhase.Playing) Phase.Value = MatchPhase.Lost; }
        public void Restart() { if (IsServer) Phase.Value = MatchPhase.Waiting; }
    }
}
