using UnityEngine;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class TrapStrikeVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer warningRing;
        [SerializeField] private SpriteRenderer waterBurst;

        internal const float ImpactTime = .38f;
        private static readonly Color Warning = new(1f, .81f, .37f, .94f);
        private static readonly Color Impact = new(1f, .39f, .28f, .95f);

        private float countdown;
        private float elapsed;
        private Vector3 ringSize;
        private Vector3 burstSize;
        private bool striking;

        private void Awake()
        {
            ringSize = warningRing.transform.localScale;
            burstSize = waterBurst.transform.localScale;
            Hide();
        }

        internal void SetWarning(float seconds)
        {
            countdown = Mathf.Max(0f, seconds);
            striking = false;
            warningRing.transform.localScale = ringSize;
            waterBurst.enabled = false;
            warningRing.enabled = true;
            warningRing.color = Warning;
            elapsed = 0f;
        }

        internal void Strike()
        {
            striking = true;
            elapsed = 0f;
            warningRing.enabled = true;
            warningRing.color = Impact;
            waterBurst.transform.localScale = burstSize * .72f;
            waterBurst.color = Color.white;
            waterBurst.enabled = true;
        }

        internal void Hide()
        {
            warningRing.enabled = false;
            waterBurst.enabled = false;
        }

        private void OnDisable() => Hide();

        private void Update()
        {
            if (!warningRing.enabled) return;
            elapsed += Time.deltaTime;
            if (!striking)
            {
                float charge = countdown > 0f ? Mathf.Clamp01(elapsed / countdown) : 1f;
                warningRing.color = Color.Lerp(new Color(1f, .68f, .2f, .4f), Warning, charge);
                return;
            }

            float progress = Mathf.Clamp01(elapsed / ImpactTime);
            warningRing.transform.localScale = ringSize * Mathf.Lerp(.72f, 1f, Mathf.Sqrt(progress));
            warningRing.color = new Color(Impact.r, Impact.g, Impact.b, Impact.a * (1f - progress));
            waterBurst.transform.localScale = burstSize * Mathf.Lerp(.72f, 1.16f, Mathf.Sqrt(progress));
            waterBurst.color = new Color(.78f, .94f, 1f, 1f - progress * progress);
            if (progress >= 1f) Hide();
        }
    }
}
