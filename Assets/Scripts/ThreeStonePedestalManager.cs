using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SacredDrum.Gameplay
{
    public class ThreeStonePedestalManager : MonoBehaviour
    {
        [Header("Kéo 3 bệ đá vào đây")]
        public List<StonePedestal> pedestals = new List<StonePedestal>();

        [Header("Phần thưởng & mở khóa khi giải xong 3/3 bệ")]
        [Min(0)] public int allSolvedBonusScore = 50;
        public GameObject objectToEnableOnComplete;
        public GameObject objectToDisableOnComplete;
        public AudioSource sfxSource;
        public AudioClip completeClip;
        public UnityEvent onAllPedestalsSolved;
        [SerializeField] private GiengLangPuzzleUnlock riverUnlock;

        private bool completed;

        private void OnEnable()
        {
            foreach (var p in pedestals)
            {
                if (p != null) p.OnPedestalSolved += HandleSolved;
            }
        }

        private void OnDisable()
        {
            foreach (var p in pedestals)
            {
                if (p != null) p.OnPedestalSolved -= HandleSolved;
            }
        }

        private void HandleSolved(StonePedestal _) => UpdateProgress(false);

        internal void UpdateProgress(bool restoring)
        {
            if (completed || pedestals.Count == 0) return;

            int solved = 0;
            foreach (var p in pedestals)
                if (p != null && p.IsSolved) solved++;
            if (riverUnlock) riverUnlock.SetSolvedCount(solved);
            if (solved < pedestals.Count) return;

            completed = true;

            if (objectToEnableOnComplete != null) objectToEnableOnComplete.SetActive(true);
            if (objectToDisableOnComplete != null) objectToDisableOnComplete.SetActive(false);

            if (restoring) return;
            if (sfxSource != null && completeClip != null)
            {
                sfxSource.PlayOneShot(completeClip);
            }

            if (allSolvedBonusScore > 0)
            {
                var stats = FindFirstObjectByType<PlayerHealthAndScore>();
                if (stats != null) stats.AddScore(allSolvedBonusScore);
            }

            Debug.Log("[ThreeStonePedestalManager] Đã giải xong toàn bộ 3 bệ đá!");
            onAllPedestalsSolved?.Invoke();
        }
    }
}
