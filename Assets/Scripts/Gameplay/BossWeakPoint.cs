using UnityEngine;
namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class BossWeakPoint : MonoBehaviour
    {
        [SerializeField] private DinhLangEncounter encounter;
        public bool Strike() => encounter && encounter.ReceiveStaffHit();
    }
}
