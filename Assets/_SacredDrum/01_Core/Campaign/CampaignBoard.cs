using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    [Serializable]
    internal sealed class CampaignBoard
    {
        public List<CampaignRun> rows = new();
        private static string FileName => Path.Combine(Application.persistentDataPath, "hon-trong-top5.json");

        internal static CampaignBoard Read()
        {
            try
            {
                if (File.Exists(FileName))
                {
                    var board = JsonUtility.FromJson<CampaignBoard>(File.ReadAllText(FileName));
                    if (board?.rows != null && board.rows.Count <= 5 && !board.rows.Contains(null)) return board;
                }
            }
            catch (Exception e) { Debug.LogWarning("Không đọc được bảng hạng: " + e.Message); }
            return new CampaignBoard();
        }

        private const string ProfileKey = "HonTrong.PlayerId";
        internal static string Profile
        {
            get
            {
                if (!PlayerPrefs.HasKey(ProfileKey))
                {
                    PlayerPrefs.SetString(ProfileKey, "local:" + Guid.NewGuid());
                    PlayerPrefs.Save();
                }
                return PlayerPrefs.GetString(ProfileKey);
            }
        }

        internal static bool HasCloudProfile => PlayerPrefs.HasKey(ProfileKey) &&
            Guid.TryParse(PlayerPrefs.GetString(ProfileKey), out _);

        internal static void BindProfile(string userId, bool newAccount)
        {
            string old = Profile;
            if (old == userId) return;
            if (!newAccount && old.StartsWith("local:", StringComparison.Ordinal))
            {
                var board = Read();
                var best = board.rows.Find(r => r.playerId == old);
                if (best != null)
                {
                    board.rows.Remove(best);
                    best.playerId = userId;
                    board.AddBest(best);
                    board.Save();
                }
            }
            PlayerPrefs.SetString(ProfileKey, userId);
            PlayerPrefs.Save();
        }

        internal bool Record(CampaignRun run)
        {
            if (run.bosses == 0) return true;
            if (string.IsNullOrEmpty(run.playerId)) run.playerId = Profile;
            return !AddBest(run) || Save();
        }

        private bool AddBest(CampaignRun run)
        {
            int old = rows.FindIndex(r => r.playerId == run.playerId);
            if (old >= 0 && Compare(rows[old], run) <= 0) return false;
            if (old >= 0) rows.RemoveAt(old);
            rows.Add(run);
            rows.Sort(Compare);
            if (rows.Count > 5) rows.RemoveAt(5);
            return true;
        }

        private bool Save()
        {
            try
            {
                string temp = FileName + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(this));
                if (File.Exists(FileName)) File.Replace(temp, FileName, null);
                else File.Move(temp, FileName);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Không lưu được bảng hạng: " + e.Message); return false; }
        }

        private static int Compare(CampaignRun a, CampaignRun b)
        {
            int score = b.score.CompareTo(a.score);
            if (score != 0) return score;
            int losses = a.deaths.CompareTo(b.deaths);
            return losses != 0 ? losses : a.seconds.CompareTo(b.seconds);
        }
    }
}
