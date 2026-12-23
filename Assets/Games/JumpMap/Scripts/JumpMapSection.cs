using UnityEngine;
using Semicolon.Core;

namespace Semicolon.Games.JumpMap
{
    // Add this to the entry trigger of a future map piece. No pieces are placed yet.
    [RequireComponent(typeof(BoxCollider))]
    public sealed class JumpMapSection : MonoBehaviour
    {
        [SerializeField] private JumpMapBridge map;
        [SerializeField] private int sectionIndex;
        [SerializeField] private Transform vrStation;
        [SerializeField] private Transform handTarget;
        [SerializeField] private Vector2 handAreaHalfSize = new(1.2f, 2.2f);
        [SerializeField] private float handMotionScale = 2f;

        public int SectionIndex => sectionIndex;
        public Transform VrStation => vrStation;
        public Transform HandTarget => handTarget;
        public Vector2 HandAreaHalfSize => handAreaHalfSize;
        public float HandMotionScale => handMotionScale;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
            map = FindFirstObjectByType<JumpMapBridge>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (map == null || vrStation == null) return;
            var player = other.GetComponentInParent<CoopPlayer>();
            if (player != null) map.EnterSection(this, player);
        }
    }
}
