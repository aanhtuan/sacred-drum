using System;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    [Serializable]
    internal sealed class CloudResult
    {
        public string id, playerName;
        public int map, score, gold, goldCollected, kills, bosses, deaths;
        public float seconds;

        internal CloudResult(CampaignRun run, int stage)
        {
            id = run.journeyId;
            playerName = run.Name;
            map = stage;
            score = run.score;
            seconds = run.seconds;
            gold = run.gold;
            goldCollected = run.goldCollected;
            kills = run.kills;
            bosses = run.bosses;
            deaths = run.deaths;
        }

        internal CloudResult StageDelta(CloudResult start)
        {
            var result = (CloudResult)MemberwiseClone();
            if (start == null) return result;
            result.score = Mathf.Max(0, score - start.score);
            result.seconds -= start.seconds;
            result.goldCollected -= start.goldCollected;
            result.kills -= start.kills;
            result.bosses -= start.bosses;
            result.deaths -= start.deaths;
            return result;
        }
    }
}
