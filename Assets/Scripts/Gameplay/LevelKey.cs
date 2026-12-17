using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class LevelKey : MonoBehaviour
    {
        [SerializeField] private EncounterGroup guards;
        private bool hidden;
        public bool CanCollect => !hidden && (!guards || guards.State == EncounterState.Completed);
        private void Awake() => GetComponent<Collider2D>().isTrigger = true;
        public void HideUntilDefeat(Vector3 position)
        {
            transform.position = position;
            SetHidden(true);
        }

        public void Drop() => SetHidden(false);

        private void SetHidden(bool value)
        {
            hidden = value;
            GetComponent<Collider2D>().enabled = !hidden;
            GetComponent<SpriteRenderer>().enabled = !hidden;
            if (TryGetComponent<Light2D>(out var glow)) glow.enabled = !hidden;
        }

        private void OnTriggerEnter2D(Collider2D other) => TryCollect(other);
        private void OnTriggerStay2D(Collider2D other) => TryCollect(other);
        private void TryCollect(Collider2D other)
        {
            if (other.GetComponent<PlayerController>() == null || !CanCollect) return;
            if (Level1Manager.Instance == null || !Level1Manager.Instance.CollectKey()) return;
            HitEffect.Create(transform.position, new Color(1f, .85f, .35f), false);
            gameObject.SetActive(false);
        }
    }
}
