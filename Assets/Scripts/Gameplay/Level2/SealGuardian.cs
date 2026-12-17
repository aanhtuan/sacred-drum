using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(EnemyHealth))]
    public sealed class SealGuardian : MonoBehaviour
    {
        [SerializeField] private WellSealId sealId = WellSealId.XoayThuy;
        [SerializeField] private string unlockNotice = "Đã thu được Ấn Xoáy Thủy! Đem về Bệ Xoáy Nước ở Vườn Đèn Lồng Tây Nam.";
        [SerializeField] private Color auraTint = new(0.55f, 0.92f, 1f, 1f);


        internal void Configure(WellSealId id)
        {
            sealId = id;
            unlockNotice = $"Đã thu {VillageSealRegistry.SealDisplayName(id)}! Nhấn E tại " + (id switch
            {
                WellSealId.XoayThuy => "Bệ Xoáy Thủy tại đền Rừng Tre phía tây.",
                WellSealId.LienHoa => "Bệ Liên Hoa tại đền Vườn Sen phía nam.",
                _ => "Bệ Nhật Cổ trước đình phía bắc."
            });
        }

        internal void DropSeal()
        {
            var registry = VillageSealRegistry.Instance;
            if (!registry || !registry.GrantSeal(sealId)) return;
            sealId = WellSealId.None;
            HitEffect.Create(transform.position + Vector3.up * .4f, auraTint, false);
            FindAnyObjectByType<GiengLangAdventure>()?.ShowExternalNotice(unlockNotice, 5f);
        }
    }
}
