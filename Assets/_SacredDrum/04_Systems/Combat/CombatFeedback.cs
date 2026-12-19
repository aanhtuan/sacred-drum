using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed class CombatFeedback : MonoBehaviour
    {
        [SerializeField] private AudioClip swing, impact, defeat, warning;
        private static CombatFeedback instance;
        private AudioSource source;
        private void Awake() { instance = this; source = gameObject.AddComponent<AudioSource>(); source.playOnAwake = false; }
        private void OnDestroy() { if (instance == this) instance = null; }
        public static void Swing() => Play(instance ? instance.swing : null, .3f);
        public static void Impact(bool lethal)
        {
            Play(instance ? (lethal ? instance.defeat : instance.impact) : null, lethal ? .55f : .4f);
            if (lethal) GameplayFlow.HitStop();
        }
        public static void Warning() => Play(instance ? instance.warning : null, .25f);
        private static void Play(AudioClip clip, float volume) { if (instance && clip) instance.source.PlayOneShot(clip, volume); }
    }
}
