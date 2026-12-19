using UnityEngine;
namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class BossWeakPoint : MonoBehaviour
    {
        [SerializeField] private DinhLangEncounter encounter;
        public bool Exposed => encounter && encounter.IsWeakPointExposed;
        internal void React(float stagger, float poison) => encounter.ReactToWeapon(stagger, poison);

        public float Strike(float damage)
        {
            if (!encounter) return 0;
            return encounter.ReceiveStaffHit(damage);
        }
    }
}
