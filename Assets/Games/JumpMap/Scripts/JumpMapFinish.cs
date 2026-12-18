using UnityEngine;

namespace Semicolon.Games.JumpMap
{
    public sealed class JumpMapFinish : MonoBehaviour
    {
        [SerializeField] private JumpMapBridge map;
        private void OnTriggerEnter(Collider other) { if (map != null) map.TryFinish(other); }
    }
}
