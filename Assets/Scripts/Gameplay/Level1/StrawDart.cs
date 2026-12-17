using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed class StrawDart : MonoBehaviour
    {
        private readonly RaycastHit2D[] hits = new RaycastHit2D[12];
        private Vector2 direction;
        private float remaining = 6.2f;
        private static Sprite bundle;

        internal static void Fire(Vector2 start, Vector2 aim, bool spread)
        {
            if (!bundle) bundle = Resources.Load<Sprite>("FieldArt/Straw");
            int count = spread ? 1 : 0;
            for (int i = -count; i <= count; i++)
            {
                var obj = new GameObject("Phi tiêu rơm");
                obj.transform.position = start;
                obj.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg + i * 14f);
                var art = obj.AddComponent<SpriteRenderer>();
                art.sprite = bundle;
                art.sortingOrder = 145;
                obj.AddComponent<StrawDart>().direction = obj.transform.right;
            }
        }

        private void FixedUpdate()
        {
            if (!Level1Manager.CanPlay) { Destroy(gameObject); return; }
            float distance = Mathf.Min(remaining, 6.4f * Time.fixedDeltaTime);
            Vector2 from = transform.position;
            var filter = new ContactFilter2D { useTriggers = false };
            int count = Physics2D.CircleCast(from, .11f, direction, filter, hits, distance);
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider.GetComponentInParent<EnemyHealth>()) continue;
                var player = hit.collider.GetComponentInParent<PlayerHealth>();
                if (player && !player.IsDead && !SafeZone.Contains(player.transform.position))
                    player.TakeDamage(10, direction);
                HitEffect.Create(hit.point, new Color(1f,.73f,.25f), true);
                Destroy(gameObject);
                return;
            }
            transform.position = from + direction * distance;
            remaining -= distance;
            if (remaining <= 0) Destroy(gameObject);
        }
    }
}
