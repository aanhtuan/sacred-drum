using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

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
        [SerializeField] private Transform checkpoint;
        [SerializeField] private SpriteRenderer checkpointLight;
        [SerializeField] private Sprite litCheckpointSprite;
        [SerializeField] private Transform pathToCourtyard;
        [SerializeField] private AudioClip checkpointSound;
        [SerializeField] private AudioClip fragmentSound;
        [SerializeField] private AudioSource audioSource;
        [SerializeField, Min(1)] private int startingLives = 3;

        private const float InteractRadius = 1.6f;
        private const int FragmentScore = 50;
        private Vector3 respawnPosition;
        private bool wasUnlocked;
        private bool restoringPlayer;
        private bool restarting;

        public int Lives { get; private set; }
        public bool CheckpointActivated { get; private set; }
        public bool IsGameOver => Lives == 0;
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
            !CheckpointActivated && IsNear(checkpoint) ? "E  ·  Thắp đèn và lưu điểm hồi sinh" :
            null;
        private float noticeUntil;

        private void Start()
        {
            Lives = startingLives;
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
            if (IsGameOver)
            {
                if (!restarting && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                {
                    restarting = true;
                    DrumFragments.Clear(DrumFragmentId.GiengLang);
                    SceneManager.LoadSceneAsync(gameObject.scene.path);
                }
                return;
            }
            if (!IsExploring) return;
            if (puzzle.IsUnlocked && !wasUnlocked)
            {
                wasUnlocked = true;
                fragment.SetActive(!HasFragment);
                ShowNotice(HasFragment ? "Lối về đình đã mở." : "Nước đã rút. Nhặt mảnh trống phát sáng phía đông nam giếng bằng E.");
            }
            if (quiz.IsOpen || !player.InteractPressed) return;
            if (fragment.activeSelf && IsNear(fragment.transform))
            {
                CollectFragment();
                return;
            }
            if (!CheckpointActivated && IsNear(checkpoint)) ActivateCheckpoint();
        }

        private bool IsNear(Transform target) => Vector2.Distance(player.transform.position, target.position) <= InteractRadius;

        private void CollectFragment()
        {
            DrumFragments.Record(DrumFragmentId.GiengLang);
            fragment.SetActive(false);
            playerStats.AddScore(FragmentScore);
            if (fragmentSound) audioSource.PlayOneShot(fragmentSound);
            ShowNotice("Đã thu hồi mảnh trống thứ hai. Tìm lối về đình ở phía đông.");
        }

        private void ActivateCheckpoint()
        {
            CheckpointActivated = true;
            respawnPosition = checkpoint.position;
            if (litCheckpointSprite) checkpointLight.sprite = litCheckpointSprite;
            checkpointLight.color = Color.white;
            playerStats.RestoreHealth(.5f);
            if (checkpointSound) audioSource.PlayOneShot(checkpointSound);
            ShowNotice("Đã lưu tại đèn bên giếng. Máu đã được hồi đầy.");
        }

        private void OnPlayerDied()
        {
            if (!IsExploring) return;
            Lives--;
            if (quiz.IsOpen) quiz.CloseQuiz();
            player.SetInputBlocked(true);
            restoringPlayer = true;
            if (IsGameOver)
            {
                ShowNotice("Đã hết lượt thử. Nhấn R để chơi lại Giếng Làng.", 30f);
                return;
            }
            StartCoroutine(Respawn());
        }

        private IEnumerator Respawn()
        {
            yield return new WaitForSeconds(.6f);
            var body = player.GetComponent<Rigidbody2D>();
            player.transform.position = respawnPosition;
            body.position = respawnPosition;
            player.SetSpeedMultiplier(1f);
            player.GetComponent<PlayerCombat>()?.ResetAttack();
            player.SetInputBlocked(false);
            playerStats.RestoreHealth(1.2f);
            Physics2D.SyncTransforms();
            restoringPlayer = false;
            ShowNotice($"Đã hồi sinh. Còn {Lives} lượt thử. Tiến độ bệ đá được giữ.");
        }

        private void ShowNotice(string message, float seconds = 5f)
        {
            Notice = message;
            noticeUntil = Time.unscaledTime + seconds;
        }
    }
}
