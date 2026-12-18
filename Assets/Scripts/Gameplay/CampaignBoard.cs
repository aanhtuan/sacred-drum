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

        internal bool Record(CampaignRun run)
        {
            if (run.bosses == 0) return true;
            int old = rows.FindIndex(r => string.Equals(r.Name, run.Name, StringComparison.OrdinalIgnoreCase));
            if (old >= 0 && Compare(rows[old], run) <= 0) return true;
            if (old >= 0) rows.RemoveAt(old);
            rows.Add(run);
            rows.Sort(Compare);
            if (rows.Count > 5) rows.RemoveAt(5);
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
