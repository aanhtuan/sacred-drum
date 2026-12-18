using System;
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
        public string journeyId;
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
            CloudScores.Enqueue(total.StageDelta(previousExit));
            if (stage == 3)
            {
                CloudScores.Enqueue(new CloudResult(this, 0));
            }
            else previousExit = total;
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
