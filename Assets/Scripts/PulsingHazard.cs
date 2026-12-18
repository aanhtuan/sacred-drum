using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public class PulsingHazard : MonoBehaviour
    {
        private enum HazardPhase
        {
            Idle,
            Warning,
            Active
        }

        [Header("Thời gian từng giai đoạn (giây)")]
        [Min(0.1f)] public float warningDuration = 0.7f;
        [Min(0.1f)] public float activeDuration = 0.5f;
        [Min(0.1f)] public float restDuration = 1.5f;
        [Min(0f)] public float startDelay = 0f;

        [Header("Sát thương & đẩy lùi")]
        [Min(1)] public int damage = 20;
        [Min(0f)] public float knockbackForce = 4.5f;

        [Header("Hiển thị cảnh báo (tùy chọn)")]
        public SpriteRenderer hazardSprite;
        public Light2D hazardLight;
        public Color restColor = new Color(0.4f, 0.2f, 0.6f, 0.25f);
        public Color warningColor = new Color(1f, 0.75f, 0.1f, 0.75f);
        public Color activeColor = new Color(0.95f, 0.15f, 0.2f, 1f);
        public float warningLightIntensity = 0.8f;
        public float activeLightIntensity = 1.6f;
        [SerializeField] private TrapStrikeVisual strikeVisual;

        [Header("Âm thanh (tùy chọn)")]
        public AudioSource sfxSource;
        public AudioClip warningClip;
        public AudioClip activeClip;

        private Collider2D hazardCollider;
        private HazardPhase currentPhase;
        private float phaseTimer;
        private bool struckPlayer;

        private void Awake()
        {
            hazardCollider = GetComponent<Collider2D>();
            hazardCollider.isTrigger = true;
            if (hazardSprite == null) hazardSprite = GetComponent<SpriteRenderer>();
            if (hazardLight == null) hazardLight = GetComponent<Light2D>();
        }

        private void Start()
        {
            EnterIdlePhase();
            phaseTimer += startDelay;
        }

        private void Update()
        {
            phaseTimer -= Time.deltaTime;

            if (phaseTimer > 0f) return;

            switch (currentPhase)
            {
                case HazardPhase.Idle:
                    EnterWarningPhase();
                    break;
                case HazardPhase.Warning:
                    EnterActivePhase();
                    break;
                case HazardPhase.Active:
                    EnterIdlePhase();
                    break;
            }
        }

        private void EnterIdlePhase()
        {
            currentPhase = HazardPhase.Idle;
            phaseTimer = restDuration;
            hazardCollider.enabled = false;
            if (strikeVisual) strikeVisual.Hide();

            if (hazardSprite != null) hazardSprite.color = restColor;
            if (hazardLight != null) hazardLight.intensity = 0f;
        }

        private void EnterWarningPhase()
        {
            currentPhase = HazardPhase.Warning;
            phaseTimer = warningDuration;
            hazardCollider.enabled = false;
            if (strikeVisual) strikeVisual.SetWarning(warningDuration);

            if (hazardSprite != null) hazardSprite.color = warningColor;
            if (hazardLight != null) hazardLight.intensity = warningLightIntensity;

            if (sfxSource != null && warningClip != null)
            {
                sfxSource.PlayOneShot(warningClip);
            }
        }

        private void EnterActivePhase()
        {
            currentPhase = HazardPhase.Active;
            phaseTimer = activeDuration;
            hazardCollider.enabled = true;
            struckPlayer = false;
            if (strikeVisual) strikeVisual.Strike();

            if (hazardSprite != null) hazardSprite.color = activeColor;
            if (hazardLight != null) hazardLight.intensity = activeLightIntensity;

            if (sfxSource != null && activeClip != null)
            {
                sfxSource.PlayOneShot(activeClip);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (currentPhase != HazardPhase.Active) return;
            if (strikeVisual && struckPlayer) return;

            var playerStats = other.GetComponentInParent<PlayerHealthAndScore>();
            if (playerStats != null)
            {
                struckPlayer = true;
                Vector2 pushDir = other.transform.position - transform.position;
                playerStats.TakeDamage(damage, pushDir, knockbackForce, water: true);
            }
        }
    }
}
