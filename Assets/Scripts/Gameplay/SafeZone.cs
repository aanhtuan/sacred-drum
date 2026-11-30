using System.Collections.Generic;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    // Permanent resting areas, independent of the current map layout.
    public sealed class SafeZone : MonoBehaviour
    {
        public Vector2 size = new Vector2(1.8f, 1.8f);
        private static readonly HashSet<SafeZone> zones = new HashSet<SafeZone>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetZones() => zones.Clear();
        private void OnEnable() => zones.Add(this);
        private void OnDisable() => zones.Remove(this);

        public static bool Contains(Vector2 point)
        {
            foreach (var zone in zones)
            {
                Vector2 delta = point - (Vector2)zone.transform.position;
                if (Mathf.Abs(delta.x) <= zone.size.x * .5f && Mathf.Abs(delta.y) <= zone.size.y * .5f) return true;
            }
            return false;
        }
    }
}
