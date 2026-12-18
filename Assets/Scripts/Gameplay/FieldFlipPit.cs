using UnityEngine;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class FieldFlipPit : MonoBehaviour
    {
        [SerializeField] private bool eastWestTravel;
        [SerializeField] private bool startOnUpperSide;
        [SerializeField] private Vector2 size;
        [SerializeField] private SpriteRenderer firstOpening;
        [SerializeField] private SpriteRenderer secondOpening;

        private PlayerController player;
        private Collider2D feet;
        private int sprungCount;
        private SpriteRenderer revealed;

        private void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            if (player) feet = player.GetComponent<Collider2D>();
        }

        private void FixedUpdate()
        {
            if (!player || !player.CanControl) return;
            HideRevealed();
            if (sprungCount == 2) return;
            bool upper = sprungCount == 0 ? startOnUpperSide : !startOnUpperSide;
            if (player.IsAirborne || player.IsDashing) return;

            Vector2 offset = feet.bounds.center - transform.position;
            if (Mathf.Abs(offset.x) > size.x * .5f || Mathf.Abs(offset.y) > size.y * .5f) return;
            float across = eastWestTravel ? offset.y : offset.x;
            if ((across >= 0f) != upper || !PlayerTrapFall.TryHeavyHit(player)) return;

            revealed = sprungCount == 0 ? firstOpening : secondOpening;
            sprungCount++;
            if (revealed) revealed.enabled = true;
        }

        private void OnDisable() => HideRevealed();

        private void HideRevealed()
        {
            if (!revealed) return;
            revealed.enabled = false;
            revealed = null;
        }
    }
}
