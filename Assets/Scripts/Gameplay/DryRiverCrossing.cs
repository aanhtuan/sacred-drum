using UnityEngine;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider2D))]
    public sealed class DryRiverCrossing : MonoBehaviour
    {
        [SerializeField] private RiverDrain river;
        [SerializeField, Range(1, 3)] private int requiredSections = 1;
        [SerializeField] private SpriteRenderer wetMarker;
        private BoxCollider2D barrier;

        private void Awake() => barrier = GetComponent<BoxCollider2D>();

        private void Update()
        {
            bool closed = river.RecededSections < requiredSections;
            barrier.enabled = closed;
            if (wetMarker) wetMarker.enabled = closed;
        }
    }
}
