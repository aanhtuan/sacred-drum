using System.Collections.Generic;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    // A single owner of temporary time freezes prevents quiz / hit-stop restore races.
    public sealed class GameplayFlow : MonoBehaviour
    {
        private static GameplayFlow instance;
        private readonly HashSet<Object> readers = new();
        private float hitStopUntil;
        private float previousScale = 1f;
        private bool frozen;
        public static bool IsReading => instance && instance.readers.Count > 0;
        public static bool IsFrozen => instance && instance.frozen;
        private static GameplayFlow Get()
        {
            if (!instance) instance = new GameObject("GameplayFlow").AddComponent<GameplayFlow>();
            return instance;
        }
        public static void Read(Object owner, bool reading)
        {
            if (!reading && !instance) return;
            var flow = Get();
            if (reading) flow.readers.Add(owner); else flow.readers.Remove(owner);
            flow.Apply();
        }
        public static void HitStop(float duration = .045f)
        {
            var flow = Get();
            flow.hitStopUntil = Mathf.Max(flow.hitStopUntil, Time.unscaledTime + duration);
            flow.Apply();
        }
        private void Update()
        {
            readers.RemoveWhere(x => !x);
            Apply();
        }
        private void Apply()
        {
            bool freeze = readers.Count > 0 || Time.unscaledTime < hitStopUntil;
            if (freeze == frozen) return;
            if (freeze) { previousScale = Time.timeScale; Time.timeScale = 0f; }
            else Time.timeScale = previousScale;
            frozen = freeze;
        }
        private void OnDestroy()
        {
            if (frozen) Time.timeScale = previousScale;
            if (instance == this) instance = null;
        }
    }
}
