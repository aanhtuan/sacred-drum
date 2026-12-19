using System;
using System.IO;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    [Serializable]
    internal sealed class CampaignRun
    {
        internal static CampaignRun Current { get; private set; } = new();
        private static CampaignRun entry = new();
        public string playerName = "Minh";
        internal string Name => string.IsNullOrWhiteSpace(playerName) ? "Minh" : playerName;
        internal string Duration => $"{(int)seconds / 60:00}:{(int)seconds % 60:00}";
        public int score, kills, bosses, deaths;
        public float seconds;
        public int gold, goldCollected;
        public string journeyId, playerId;
        public CloudResult previousExit;
        public bool reachedVillageBridge, reachedAltar;
        [NonSerialized] private int rewardedKills;
        internal int RewardedKills => rewardedKills;
        internal string Rank => score >= 900 && deaths <= 2 ? "S" :
            score >= 750 && deaths <= 5 ? "A" : score >= 600 ? "B" : "C";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Reset()
        {
            Current = new CampaignRun();
            entry = new CampaignRun();
        }

        internal static void BeginMap(CampaignRun saved = null)
        {
            if (saved != null) Current = saved;
            Current.rewardedKills = FieldInventory.LoadedPoint?.rewards ?? 0;
            entry = (CampaignRun)Current.MemberwiseClone();
        }

        internal static void Retry()
        {
            // Roll back rewards, but keep time and losses across failed attempts.
            entry.seconds = Current.seconds;
            entry.deaths = Current.deaths;
            Current = (CampaignRun)entry.MemberwiseClone();
        }

        internal void Add(int points) => score = Mathf.Max(0, score + points);

        internal void FinishStage(int stage, FieldInventory bag)
        {
            if (!bag || string.IsNullOrEmpty(journeyId)) return;
            gold = bag.Gold;
            var total = new CloudResult(this, stage);
            if (stage == 1 || previousExit?.map == stage - 1)
                CloudScores.Enqueue(total.StageDelta(previousExit));
            previousExit = total;
        }

        // A receipt survives a crash between the finale, local ranking and outbox writes.
        private static string ReceiptPath(string id) =>
            Path.Combine(Application.persistentDataPath, $"finished-{id}.json");

        internal bool TryFinish(FieldInventory bag)
        {
            if (!bag) return false;
            if (string.IsNullOrEmpty(journeyId)) return true; // Direct scene preview, outside a campaign.
            if (!Guid.TryParse(journeyId, out _) || seconds <= 0) return false;
            gold = bag.Gold;
            playerId = CampaignBoard.Profile;
            string path = ReceiptPath(journeyId);
            try
            {
                File.WriteAllText(path + ".tmp", JsonUtility.ToJson(this));
                File.Move(path + ".tmp", path);
            }
            catch (Exception)
            {
                Debug.LogWarning("Chưa ghi được kết quả cuối.");
                return false;
            }
            FieldInventory.CompleteJourney(journeyId);
            SaveResult(path);
            return true;
        }

        private void SaveResult(string path)
        {
            if (!CampaignBoard.Read().Record(this) || !CloudScores.QueueFinish(this))
            {
                CloudScores.ScheduleRecovery();
                return;
            }
            try { File.Delete(path); }
            catch (IOException) { Debug.LogWarning("Chưa dọn được bản sao kết quả."); }
            catch (UnauthorizedAccessException) { Debug.LogWarning("Không thể dọn bản sao kết quả."); }
        }

        internal static bool HasReceipt(string id) => Guid.TryParse(id, out _) && File.Exists(ReceiptPath(id));

        internal static void RecoverResults()
        {
            try
            {
                foreach (string path in Directory.GetFiles(Application.persistentDataPath, "finished-*.json"))
                {
                    try
                    {
                        var run = JsonUtility.FromJson<CampaignRun>(File.ReadAllText(path));
                        if (run == null || !Guid.TryParse(run.journeyId, out _) || ReceiptPath(run.journeyId) != path) continue;
                        if (FieldInventory.IsSavedJourney(run.journeyId))
                            FieldInventory.CompleteJourney(run.journeyId);
                        run.SaveResult(path);
                    }
                    catch (Exception) { Debug.LogWarning("Đã giữ lại kết quả chưa khôi phục được."); }
                }
            }
            catch (IOException) { Debug.LogWarning("Không đọc được thư mục kết quả."); }
            catch (UnauthorizedAccessException) { Debug.LogWarning("Không có quyền đọc thư mục kết quả."); }
        }

        internal void Defeat(EnemyHealth enemy)
        {
            if (enemy.TryGetComponent<FieldForager>(out var rat) && !rat.CanRespawn) return;
            if (enemy.GetComponent<AshRatKeykeeper>() || enemy.GetComponent<DrumGuardianBoss>())
            {
                BossDefeated();
                return;
            }
            kills++;
            if (rewardedKills++ < 10) Add(10);
        }

        internal void BossDefeated()
        {
            bosses++;
            Add(200);
        }
    }
}
