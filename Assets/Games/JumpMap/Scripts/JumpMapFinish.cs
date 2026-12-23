using UnityEngine;

namespace Semicolon.Games.JumpMap
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class JumpMapFinish : MonoBehaviour
    {
        [SerializeField] private JumpMapBridge map;
        private Collider landing;
        public Vector3 MarkerPosition { get; private set; }

        public void ConfigureLanding(Collider topLanding)
        {
            landing = topLanding;
            var trigger = GetComponent<BoxCollider>();
            if (landing == null)
            {
                MarkerPosition = transform.position;
                MarkerPosition = new Vector3(MarkerPosition.x, trigger.bounds.min.y + .05f, MarkerPosition.z);
                return;
            }
            // Follow the actual top platform, including any future changes to its height or width.
            Bounds surface = landing.bounds;
            MarkerPosition = new Vector3(surface.center.x, surface.max.y + .05f, surface.center.z);
            transform.SetPositionAndRotation(MarkerPosition + Vector3.up * .9f, Quaternion.identity);
            transform.localScale = Vector3.one;
            trigger.center = Vector3.zero;
            trigger.size = new Vector3(Mathf.Max(.1f, surface.size.x - .15f), 1.8f, Mathf.Max(.1f, surface.size.z - .15f));
            trigger.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other) { if (map != null) map.TryFinish(other, landing); }
        private void OnTriggerStay(Collider other) { if (map != null) map.TryFinish(other, landing); }
    }
}
