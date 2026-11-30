using UnityEngine;

namespace SacredDrum.Gameplay
{
    public static class CombatSight
    {
        private static readonly RaycastHit2D[] hits = new RaycastHit2D[32];
        private static readonly ContactFilter2D filter = new ContactFilter2D().NoFilter();
        public static bool IsClear(Vector2 start, Vector2 end, GameObject self, GameObject target)
        {
            int count = Physics2D.Linecast(start, end, filter, hits);
            if (count == hits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider.isTrigger || hit.collider.gameObject == self || hit.collider.gameObject == target) continue;
                if (hit.collider.GetComponentInParent<PlayerHealth>() != null || hit.collider.GetComponentInParent<EnemyHealth>() != null) continue;
                return false;
            }
            return true;
        }
    }
}
