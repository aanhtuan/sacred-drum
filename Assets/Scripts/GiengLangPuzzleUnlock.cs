using UnityEngine;

namespace SacredDrum.Gameplay
{
    public class GiengLangPuzzleUnlock : MonoBehaviour
    {
        [Header("Khi nước rút / mở lối")]
        public GameObject[] objectsToDisableWhenUnlocked; // Ví dụ: lớp nước tràn cản đường, rào chắn
        public GameObject[] objectsToEnableWhenUnlocked;  // Ví dụ: mảnh trống thứ 2, lối mở / cổng

        [Header("Tùy chọn tắt bẫy ở vùng giếng sau khi rút nước")]
        public bool disableTrapsOnUnlock = false;
        public ZoneHazardTrap[] trapsToDisable;

        [SerializeField] private RiverDrain riverDrain;
        private bool hasUnlocked;
        private bool started;
        public bool IsUnlocked => hasUnlocked;
        public bool IsDraining => started && !hasUnlocked;

        public void OnAllThreePedestalsSolved()
        {
            if (started) return;
            started = true;
            if (riverDrain) riverDrain.Begin(CompleteUnlock);
            else CompleteUnlock();
        }

        private void CompleteUnlock()
        {
            hasUnlocked = true;

            if (objectsToDisableWhenUnlocked != null)
            {
                foreach (var obj in objectsToDisableWhenUnlocked)
                {
                    if (obj != null) obj.SetActive(false);
                }
            }

            if (objectsToEnableWhenUnlocked != null)
            {
                foreach (var obj in objectsToEnableWhenUnlocked)
                {
                    if (obj != null) obj.SetActive(true);
                }
            }

            if (disableTrapsOnUnlock && trapsToDisable != null)
            {
                foreach (var trap in trapsToDisable)
                {
                    if (trap != null) trap.gameObject.SetActive(false);
                }
            }
        }
    }
}
