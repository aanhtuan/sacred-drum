using UnityEngine;
namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class BossWeakPoint : MonoBehaviour
    {
        [SerializeField] private DinhLangEncounter encounter;
        public bool Exposed => encounter && encounter.IsWeakPointExposed;
        public float Strike(float damage)
        {
            if (!encounter) return 0;
            float dealt = Mathf.Min(damage, encounter.SegmentRemaining);
            return encounter.ReceiveStaffHit(dealt) ? dealt : 0;
        }
    }
}
