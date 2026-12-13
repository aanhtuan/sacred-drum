using System.Collections;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class GiengLangAdventure : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerHealthAndScore playerStats;
        [SerializeField] private PedestalQuizUI quiz;
        [SerializeField] private ThreeStonePedestalManager pedestals;
        [SerializeField] private GiengLangPuzzleUnlock puzzle;
        [SerializeField] private DinhLangEncounter encounter;
        [SerializeField] private GameObject fragment;
        [SerializeField] private WellCheckpoint[] checkpoints = System.Array.Empty<WellCheckpoint>();
        [SerializeField] private Transform pathToCourtyard;
        [SerializeField] private AudioClip checkpointSound;
        [SerializeField] private AudioClip fragmentSound;
        [SerializeField] private AudioSource audioSource;

        private const float InteractRadius = 1.6f;
        private const int FragmentScore = 50;
        private Vector3 respawnPosition;
        private bool wasUnlocked;
        private bool restoringPlayer;
        private int lastSolvedCount;

        public int RetryCount { get; private set; }
        public int Lives => int.MaxValue;
        private WellCheckpoint activeCheckpoint;
        private WellCheckpoint nearbyCheckpoint;
        public bool CheckpointActivated => activeCheckpoint;
        public bool IsGameOver => false;
        internal bool IsExploring => !restoringPlayer && !IsGameOver && !encounter.IsInCourtyard;
        internal int SolvedPedestals
        {
            get
            {
                int solved = 0;
                foreach (var pedestal in pedestals.pedestals)
                    if (pedestal && pedestal.IsSolved) solved++;
                return solved;
            }
        }
        internal bool PuzzleSolved => puzzle.IsUnlocked;
        internal bool IsDraining => puzzle.IsDraining;
        internal bool HasFragment => (DrumFragments.Collected & DrumFragmentId.GiengLang) != 0;
        internal bool QuizOpen => quiz.IsOpen;
        internal Transform Fragment => fragment.transform;
        internal Transform PathToCourtyard => pathToCourtyard;
        internal string Notice { get; private set; }
        internal string InteractionHint => !IsExploring ? null :
            fragment.activeSelf && IsNear(fragment.transform) ? "E  ·  Nhặt mảnh trống" :
            nearbyCheckpoint && nearbyCheckpoint != activeCheckpoint ? $"E  ·  Lưu tại {nearbyCheckpoint.CheckpointName}" :
            null;
        private float noticeUntil;

        private void Start()
        {
            respawnPosition = player.transform.position;
            playerStats.reloadSceneOnDeath = false;
            playerStats.Died += OnPlayerDied;
            fragment.SetActive(false);
        }

        private void OnDestroy()
        {
            if (playerStats) playerStats.Died -= OnPlayerDied;
        }

        private void Update()
        {
            if (!string.IsNullOrEmpty(Notice) && Time.unscaledTime >= noticeUntil) Notice = null;
            if (!IsExploring) return;
            nearbyCheckpoint = FindNearbyCheckpoint();
            if (SolvedPedestals > lastSolvedCount)
            {
                lastSolvedCount = SolvedPedestals;
                ShowNotice(lastSolvedCount < 3
                    ? $"Đã giải {lastSolvedCount}/3 bệ. Nước rút thêm một đoạn từ phía bắc. Bọt trắng báo dòng xiết."
                    : "Bệ cuối đã mở. Chờ dòng nước rút khỏi lòng sông.");
            }
            if (puzzle.IsUnlocked && !wasUnlocked)
            {
                wasUnlocked = true;
                fragment.SetActive(!HasFragment);
                ShowNotice(HasFragment ? "Lối về đình đã mở." : "Nước đã rút. Nhặt mảnh trống ở lối phía đông giếng bằng E.");
            }
            if (quiz.IsOpen || !player.InteractPressed) return;
            if (fragment.activeSelf && IsNear(fragment.transform))
            {
                CollectFragment();
                return;
            }
            if (nearbyCheckpoint && nearbyCheckpoint != activeCheckpoint) ActivateCheckpoint(nearbyCheckpoint);
        }

        private bool IsNear(Transform target) => Vector2.Distance(player.transform.position, target.position) <= InteractRadius;

        private WellCheckpoint FindNearbyCheckpoint()
        {
            WellCheckpoint closest = null;
            float best = InteractRadius * InteractRadius;
            foreach (var point in checkpoints)
            {
                if (!point || !point.isActiveAndEnabled) continue;
                float distance = ((Vector2)(player.transform.position - point.transform.position)).sqrMagnitude;
                if (distance > best) continue;
                best = distance;
                closest = point;
            }
            return closest;
        }

        private void CollectFragment()
        {
            if (!puzzle.IsUnlocked || !fragment.activeSelf || HasFragment) return;
            DrumFragments.Record(DrumFragmentId.GiengLang);
            fragment.SetActive(false);
            playerStats.AddScore(FragmentScore);
            if (fragmentSound) audioSource.PlayOneShot(fragmentSound);
            ShowNotice("Đã thu hồi mảnh trống thứ hai. Tìm lối về đình ở phía đông.");
            quiz.OpenMemory("Mặt giếng hiện lên một đêm hội: đèn sen sáng quanh bờ, tiếng trống vang từ đình.\n\nMột người thì thầm: Đừng để họ quên tên nhau. Rồi bóng nước phủ kín mọi gương mặt.");
        }

        private void ActivateCheckpoint(WellCheckpoint checkpoint)
        {
            activeCheckpoint = checkpoint;
            respawnPosition = checkpoint.transform.position;
            checkpoint.Save();
            playerStats.RestoreHealth(.5f);
            if (checkpointSound) audioSource.PlayOneShot(checkpointSound);
            ShowNotice($"Đã lưu tại {checkpoint.CheckpointName}. Máu đã được hồi đầy.");
        }

        private void OnPlayerDied()
        {
            if (!IsExploring) return;
            RetryCount++;
            if (quiz.IsOpen) quiz.CloseQuiz();
            player.SetInputBlocked(true);
            restoringPlayer = true;
            StartCoroutine(Respawn());
        }

        private IEnumerator Respawn()
        {
            yield return new WaitForSeconds(MinhSpriteAnimation.DefeatDuration);
            EncounterGroup.RetryFailed();
            var body = player.GetComponent<Rigidbody2D>();
            player.transform.position = respawnPosition;
            body.position = respawnPosition;
            player.ClearMotion();
            player.CurrentVelocity = Vector2.zero;
            player.SetSpeedMultiplier(1f);
            player.GetComponent<PlayerCombat>()?.ResetAttack();
            player.SetInputBlocked(false);
            playerStats.RestoreHealth(1.2f);
            Physics2D.SyncTransforms();
            restoringPlayer = false;
            string label = activeCheckpoint ? activeCheckpoint.CheckpointName : "điểm xuất phát";
            ShowNotice($"Đã hồi sinh tại {label}. Tiến độ được giữ.");
        }

        public void NotifyClueReview(string text) => ShowNotice(text, 8f);
        public void NotifyEncounterCleared() => ShowNotice("Khu này đã yên. Tiến độ đã được giữ.");
        private void ShowNotice(string message, float seconds = 5f)
        {
            Notice = message;
            noticeUntil = Time.unscaledTime + seconds;
        }
    }
}
