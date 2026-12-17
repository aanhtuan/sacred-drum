using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SacredDrum.Gameplay
{
    public sealed class Level2ExitPortal : MonoBehaviour
    {
        private const string Level3Scene = "Assets/Scenes/Level3_DinhLang.unity";
        private const float InteractionRange = 1.8f;

        [SerializeField] private PlayerController player;
        [SerializeField] private GiengLangPuzzleUnlock levelPuzzle;
        [SerializeField] private PedestalQuizUI levelQuiz;

        private PlayerHealthAndScore playerStats;
        private Collider2D playerCollider;
        private string message;
        private float messageUntil;
        private bool loading;

        private bool CanEnterDinhLang => DrumFragments.HasBoth && player && player.GetComponent<FieldInventory>()?.Count(FieldItem.WaterJade) > 0 && (!levelPuzzle || levelPuzzle.IsUnlocked);

        private void Start()
        {
            if (!player) player = FindAnyObjectByType<PlayerController>();
            if (!levelPuzzle) levelPuzzle = FindAnyObjectByType<GiengLangPuzzleUnlock>();
            if (!levelQuiz) levelQuiz = FindAnyObjectByType<PedestalQuizUI>();
            if (player)
            {
                playerStats = player.GetComponent<PlayerHealthAndScore>();
                playerCollider = player.GetComponent<Collider2D>();
            }
        }

        private void Update()
        {
            if (loading || !player || GameplayFlow.IsFrozen) return;
            if ((levelQuiz && levelQuiz.IsOpen) || (playerStats && playerStats.currentHP <= 0)) return;
            if (!IsPlayerNear()) return;
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                TryTransition();
        }

        private bool IsPlayerNear()
        {
            Vector2 feet = playerCollider ? (Vector2)playerCollider.bounds.center : (Vector2)player.transform.position;
            return Vector2.Distance(feet, transform.position) <= InteractionRange;
        }

        private void TryTransition()
        {
            if (!CanEnterDinhLang)
            {
                message = player.GetComponent<FieldInventory>()?.Count(FieldItem.WaterJade) == 0 ? "Hạ Cua Đá để lấy Ngọc Linh Thủy." : DrumFragments.HasBoth ? "Cần giải đủ ba bệ đá ở giếng." : "Cần mang đủ hai mảnh trống về đình.";
                messageUntil = Time.time + 3f;
                return;
            }
            if (!Application.CanStreamedLevelBeLoaded(Level3Scene))
            {
                message = "Chưa tìm thấy scene Level3_DinhLang trong Build Settings.";
                messageUntil = Time.time + 3f;
                return;
            }
            loading = true;
            if (player && player.TryGetComponent<FieldInventory>(out var inventory))
                FieldInventory.SaveCarryOver(inventory);
            GameplayFlow.Read(this, false);
            Time.timeScale = 1f;
            SceneManager.LoadSceneAsync(Level3Scene, LoadSceneMode.Single);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || FieldInventoryView.IsOpen || loading) return;
            string text = Time.time < messageUntil
                ? message
                : IsPlayerNear() ? "Nhấn E để sang Đình Làng (Màn 3)" : null;
            if (string.IsNullOrEmpty(text)) return;

            var style = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16,
                wordWrap = true
            };
            style.normal.textColor = new Color(.97f, .92f, .78f);
            float w = 420f;
            float h = 38f;
            GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 92f, w, h), text, style);
        }
    }
}
