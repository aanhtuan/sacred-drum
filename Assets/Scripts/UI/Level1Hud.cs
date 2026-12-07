using UnityEngine;
using UnityEngine.UIElements;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class Level1Hud : MonoBehaviour
    {
        private PlayerHealth health;
        private ThrowingStone stones;
        private MapCycle cycle;
        private Level1Manager manager;
        private Label inventoryLabel, checkpointLabel, objectiveLabel, timeLabel, timeTitle, timeHint, notice;
        private VisualElement[] healthHearts;
        private Label retryLabel;
        private VisualElement mapClock;
        private Label resultTitle, resultDetail;
        private VisualElement result;
        private Button restart;

        private void Start()
        {
            health = FindAnyObjectByType<PlayerHealth>();
            stones = health.GetComponent<ThrowingStone>();
            cycle = FindAnyObjectByType<MapCycle>();
            manager = Level1Manager.Instance;
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.style.unityFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            healthHearts = CreateHearts(root.Q("health"), health.MaxHealth, "health-heart");
            retryLabel = root.Q<Label>("retries");
            inventoryLabel = root.Q<Label>("inventory");
            checkpointLabel = root.Q<Label>("checkpoint");
            objectiveLabel = root.Q<Label>("objective");
            timeLabel = root.Q<Label>("map-time");
            timeTitle = root.Q<Label>("map-title");
            timeHint = root.Q<Label>("map-hint");
            mapClock = root.Q("map-clock");
            notice = root.Q<Label>("notice");
            result = root.Q("result");
            resultTitle = root.Q<Label>("result-title");
            resultDetail = root.Q<Label>("result-detail");
            restart = root.Q<Button>("restart");
            restart.clicked += Restart;
        }

        private void OnDestroy() { if (restart != null) restart.clicked -= Restart; }
        private void Restart()
        {
            if (manager.State == LevelState.Won) manager.ContinueJourney();
            else manager.RestartLevel();
        }

        private static VisualElement[] CreateHearts(VisualElement row, int count, string style)
        {
            var hearts = new VisualElement[count];
            for (int i = 0; i < count; i++)
            {
                var heart = new VisualElement { pickingMode = PickingMode.Ignore };
                heart.AddToClassList("heart");
                heart.AddToClassList(style);
                row.Add(heart);
                hearts[i] = heart;
            }
            return hearts;
        }

        private static void UpdateHearts(VisualElement[] hearts, int remaining)
        {
            for (int i = 0; i < hearts.Length; i++) hearts[i].EnableInClassList("empty", i >= remaining);
        }

        private void Update()
        {
            if (manager == null || healthHearts == null) return;
            UpdateHearts(healthHearts, health.CurrentHealth);
            retryLabel.text = $"Thử lại không giới hạn · Đã thử lại {manager.RetryCount} lần";
            inventoryLabel.text = "Đá ×" + stones.StonesLeft + "   ·   Khóa: " + (manager.HasKey ? "Đã lấy" : "Chưa có");
            checkpointLabel.text = "Điểm lưu: " + manager.CheckpointName;
            objectiveLabel.text = manager.FragmentCollected ? "Đã thu hồi mảnh trống" :
                !manager.HasKey ? "Tìm chìa khóa" :
                !manager.GateOpen ? "Mở cổng phòng tím" : "Thu hồi mảnh trống";
            UpdateMapTime();
            string message = manager.State == LevelState.Respawning ? "Bạn đã gục ngã..." : manager.VisibleMessage;
            if (string.IsNullOrEmpty(message) && DeathHints.IsNearHint(health.transform.position))
                message = "Đom đóm chỉ về chỗ nghỉ. Quan sát nhịp bẫy trước khi đi tiếp.";
            notice.text = message;
            notice.style.display = string.IsNullOrEmpty(message) ? DisplayStyle.None : DisplayStyle.Flex;
            bool finished = manager.State == LevelState.Won || manager.State == LevelState.GameOver;
            result.style.display = finished ? DisplayStyle.Flex : DisplayStyle.None;
            if (!finished) return;
            restart.text = manager.State == LevelState.Won ? "Đến Giếng Làng" : "Chơi lại";
            resultTitle.text = manager.State == LevelState.Won ? "Hoàn thành Level 1" : "Thất bại";
            resultDetail.text = manager.State == LevelState.Won ? "Ký ức An Mộc: Mỗi mùa gặt, tiếng trống gọi mọi người về sân đình. Trong ký ức này, có người cố gắng nói tên mình… nhưng không ai nhớ.\nBạn đã thu hồi mảnh trống thứ nhất." :
                "Hãy thử lại từ điểm lưu." + (DeathHints.UnlockedCount > 0 ? "\nGợi ý đom đóm được giữ cho lượt chơi lại." : "\nLưu điểm hồi sinh tại đèn để bớt đi lại.");
        }

        private void UpdateMapTime()
        {
            if (cycle == null) { mapClock.style.display = DisplayStyle.None; return; }
            int seconds = Mathf.CeilToInt(cycle.Remaining);
            timeLabel.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            timeTitle.text = cycle.IsChanging ? "ĐANG DỊCH CHUYỂN" : "ĐỊA HÌNH ĐỔI SAU";
            timeHint.text = cycle.IsChanging ? "" : cycle.WaitingForPlayer ? "Rời các ô đỏ" :
                cycle.IsWarning ? "Tránh các ô đỏ" : "";
            mapClock.EnableInClassList("warning", cycle.IsWarning || cycle.IsChanging || cycle.WaitingForPlayer);
        }
    }
}
