using UnityEngine;

namespace SacredDrum.Gameplay
{
    // Damage and timing only. DragonFireView draws the breath separately.
    public sealed class DragonFire : MonoBehaviour
    {
        private const int FireDamage = 20;
        public float length = 3;
        public float warningTime = 1;
        public float activeTime = 2.5f;
        public float restTime = 3;
        public Vector2 direction = Vector2.right;
        [SerializeField, Min(0f)] private float sequenceOffset;
        [SerializeField] private bool fatalInField;
        private BoxCollider2D hitbox;
        private BoxCollider2D barrier;
        private float started;
        public bool IsFiring { get; private set; }
        public bool IsWarning { get; private set; }
        public Vector2 Mouth => (Vector2)transform.position + direction * .5f;

        private void Awake()
        {
            hitbox = gameObject.AddComponent<BoxCollider2D>();
            barrier = gameObject.AddComponent<BoxCollider2D>();
            hitbox.isTrigger = true;
            Vector2 size = Mathf.Abs(direction.x) > .5f ? new Vector2(length, .95f) : new Vector2(.95f, length);
            hitbox.size = size;
            barrier.size = size - Vector2.one * .12f;
            hitbox.offset = barrier.offset = direction * (.5f + length * .5f);
            Apply(false, false);
        }
        private void OnEnable() => started = Time.time;
        private void Update()
        {
            float elapsed = Time.time - started - sequenceOffset;
            float time = elapsed < 0f ? 0f : Mathf.Repeat(elapsed, restTime + warningTime + activeTime);
            Apply(time >= restTime + warningTime, time >= restTime && time < restTime + warningTime);
        }
        private void Apply(bool firing, bool warning)
        {
            if (IsFiring != firing && MapNavigation.Instance != null) MapNavigation.Instance.RefreshHazards();
            IsFiring = firing;
            IsWarning = warning;
            if (hitbox != null) hitbox.enabled = firing;
            if (barrier != null) barrier.enabled = firing;
        }
        private void OnDisable() => Apply(false, false);
        public bool Covers(Vector2 point)
        {
            if (!IsFiring) return false;
            Vector2 delta = point - Mouth;
            float along = Vector2.Dot(delta, direction);
            float side = Mathf.Abs(Vector2.Dot(delta, new Vector2(-direction.y, direction.x)));
            return along >= -.3f && along <= length + .3f && side <= .65f;
        }
        private void OnTriggerStay2D(Collider2D other)
        {
            if (!IsFiring) return;
            var player = other.GetComponentInParent<PlayerHealth>();
            if (player == null) return;
            if (fatalInField)
            {
                player.TriggerFatalTrap();
                return;
            }
            Vector2 side = new Vector2(-direction.y, direction.x);
            float sign = Vector2.Dot((Vector2)player.transform.position - Mouth, side) < 0 ? -1 : 1;
            player.TakeDamage(FireDamage, side * sign);
        }
    }
}
