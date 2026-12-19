using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class LockedGate : MonoBehaviour
    {
        private Collider2D gateCollider;
        private SpriteRenderer sprite;
        private PlayerController player;

        private void Awake()
        {
            gateCollider = GetComponent<Collider2D>();
            gateCollider.isTrigger = false;
            sprite = GetComponent<SpriteRenderer>();
            player = FindAnyObjectByType<PlayerController>();
        }

        private void Update()
        {
            if (player == null || !Level1Manager.CanPlay || !player.InteractPressed) return;
            if (Vector2.Distance(player.transform.position, gateCollider.ClosestPoint(player.transform.position)) > 1.2f) return;
            Level1Manager.Instance?.OpenGate();
        }

        public void Open()
        {
            gateCollider.enabled = false;
            if (sprite != null) sprite.color = new Color(1f, 1f, 1f, .25f);
        }
    }
}
