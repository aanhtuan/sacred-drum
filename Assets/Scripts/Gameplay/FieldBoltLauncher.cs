using UnityEngine;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class FieldBoltLauncher : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer nozzle;
        [SerializeField] private SpriteRenderer bolt;
        [SerializeField] private Vector2 direction = Vector2.right;
        [SerializeField, Min(.5f)] private float range = 3.4f;
        [SerializeField, Min(0f)] private float startOffset;
        [SerializeField] private AudioSource sound;
        [SerializeField] private AudioClip fireClip;

        private const float ChargeTime = .67f;
        private const float Speed = 10.5f;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[16];
        private ContactFilter2D filter;
        private float nextShot;
        private float remaining;
        private bool secondShot;

        private void Awake() => filter = new ContactFilter2D { useTriggers = false };

        private void OnEnable()
        {
            nextShot = Time.time + 1.2f + startOffset;
            secondShot = false;
            if (bolt) bolt.enabled = false;
        }

        private void FixedUpdate()
        {
            if (bolt.enabled)
            {
                AdvanceBolt();
                return;
            }
            float wait = nextShot - Time.time;
            nozzle.color = Color.Lerp(Color.white, new Color(1f, .54f, .28f), 1f - Mathf.Clamp01(wait / ChargeTime));
            if (wait > 0f) return;

            bolt.transform.position = (Vector2)transform.position + direction * .35f;
            bolt.enabled = true;
            remaining = range;
            if (sound && fireClip) sound.PlayOneShot(fireClip, .45f);
            nextShot = Time.time + (secondShot ? 2.5f : .52f);
            secondShot = !secondShot;
        }

        private void AdvanceBolt()
        {
            float distance = Mathf.Min(remaining, Speed * Time.fixedDeltaTime);
            Vector2 origin = bolt.transform.position;
            int count = Physics2D.CircleCast(origin, .12f, direction, filter, hits, distance);
            RaycastHit2D contact = default;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider.GetComponentInParent<EnemyHealth>()) continue;
                if (!contact.collider || hit.distance < contact.distance) contact = hit;
            }
            if (contact.collider)
            {
                PlayerTrapFall.HitFieldHazard(contact.collider.GetComponentInParent<PlayerController>(), 15, direction);
                bolt.enabled = false;
                return;
            }
            bolt.transform.position = origin + direction * distance;
            remaining -= distance;
            if (remaining <= 0f) bolt.enabled = false;
        }

        private void OnDisable()
        {
            if (bolt) bolt.enabled = false;
            if (nozzle) nozzle.color = Color.white;
        }
    }
}
