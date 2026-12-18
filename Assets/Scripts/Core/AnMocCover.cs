using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class AnMocCover : MonoBehaviour
    {
        [SerializeField] private Collider2D playerFeet;
        [SerializeField] private bool gate;
        // Minh and equipped gear use depth orders up to 460; mist starts at 1000.
        private const int Foreground = 600;
        private SpriteRenderer art;
        private Bounds footprint;
        private float sway;

        private void Awake()
        {
            art = GetComponent<SpriteRenderer>();
            footprint = art.bounds;
        }

        private void LateUpdate()
        {
            Vector2 feet = playerFeet.bounds.center;
            // The lintel is overhead; only the column bases block movement.
            float front = footprint.min.y + (gate ? 0 : .16f);
            art.sortingOrder = feet.y >= front ? Foreground : -8;
            if (gate) return;

            bool brushing = footprint.Intersects(playerFeet.bounds) && feet.y >= front;
            float bend = brushing ? Mathf.Sin(Time.time * 11f) * 4f : 0;
            sway = Mathf.MoveTowards(sway, bend, Time.deltaTime * 55f);
            transform.localRotation = Quaternion.Euler(0, 0, sway);
        }
    }
}
