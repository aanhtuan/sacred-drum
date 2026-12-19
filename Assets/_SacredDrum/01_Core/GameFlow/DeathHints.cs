using System.Collections.Generic;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    // Session-only memory survives scene reload, but is cleared when the game starts.
    public static class DeathHints
    {
        private static readonly Dictionary<Vector2Int, int> deaths = new Dictionary<Vector2Int, int>();
        public static int UnlockedCount { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            deaths.Clear();
            UnlockedCount = 0;
        }
        private static Vector2Int Region(Vector2 position) => new Vector2Int(Mathf.FloorToInt(position.x / 3f), Mathf.FloorToInt(position.y / 3f));
        public static int CountAt(Vector2 position) => deaths.TryGetValue(Region(position), out int count) ? count : 0;
        public static void Record(Vector2 position)
        {
            Vector2Int region = Region(position);
            int count = CountAt(position) + 1;
            deaths[region] = count;
            if (count == 3) UnlockedCount++;
        }
        public static bool IsNearHint(Vector2 position)
        {
            foreach (var pair in deaths)
            {
                if (pair.Value < 3) continue;
                Vector2 center = (Vector2)pair.Key * 3f + Vector2.one * 1.5f;
                if (Vector2.Distance(position, center) < 6f) return true;
            }
            return false;
        }
    }
}
