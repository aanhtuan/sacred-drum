using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SacredDrum.Gameplay
{
    public class ZoneHazardTrap : MonoBehaviour
    {
        public enum TrapMode
        {
            PeriodicCycle,   // Bật/tắt theo chu kỳ thời gian
            AlwaysActive     // Luôn hoạt động trong vùng bẫy
        }

        [Header("Chế độ bẫy")]
        public TrapMode trapMode = TrapMode.PeriodicCycle;
        [Min(0.1f)] public float activeDuration = 1.5f;
        [Min(0.1f)] public float safeOrCooldownDuration = 2.0f;
        public float startDelay = 0f;

        [Header("Vùng gây nguy hiểm")]
        [Min(0.2f)] public float hitRadius = 1.1f;
        [Min(0.1f)] public float damageInterval = 1.0f;
        [Min(0)] public int hpDamage = 10;
        [Min(0)] public int scorePenalty = 0;

        [Header("Bỏ qua nếu đang đứng trong vùng sáng an toàn của đèn")]
        public bool respectLanternSafeZone = true;

        [Header("Hiển thị & âm thanh (tùy chọn)")]
        public SpriteRenderer trapSprite;
        public Light2D trapLight;
        public Color safeColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        public Color dangerColor = new Color(1f, 0.35f, 0.35f, 1f);
        public AudioSource sfxSource;
        public AudioClip triggerClip;
        [SerializeField] private TrapStrikeVisual strikeVisual;
        [SerializeField, Min(0.1f)] private float warningDuration = .62f;

        private Transform playerTransform;
        private float timer;
        private bool isTrapActive;
        private float hitCooldownTimer;
        private DyingLanternHazard[] lanterns;
        private bool isWarning;
        private bool struckPlayer;
        private const float RemoteWarning = .65f;
        private const float RemoteRecovery = 4.2f;
        public bool CanTriggerRemotely => isActiveAndEnabled && trapMode == TrapMode.PeriodicCycle &&
            !isTrapActive && !isWarning && !remoteCycle && Time.time >= remoteReadyAt;
        private bool remoteCycle;
        private float remoteReadyAt;

        public bool TriggerRemotely()
        {
            if (!CanTriggerRemotely) return false;
            remoteCycle = true;
            timer = RemoteWarning;
            isWarning = true;
            if (strikeVisual) strikeVisual.SetWarning(RemoteWarning);
            return true;
        }

        private void Awake()
        {
            if (trapSprite == null) trapSprite = GetComponent<SpriteRenderer>();
            if (trapLight == null) trapLight = GetComponentInChildren<Light2D>();

            isTrapActive = trapMode == TrapMode.AlwaysActive;
            timer = startDelay > 0f ? startDelay : (isTrapActive ? activeDuration : safeOrCooldownDuration);
            ApplyTrapVisual(isTrapActive);
        }

        private void Start()
        {
            var player = FindFirstObjectByType<PlayerController>();
            if (player != null) playerTransform = player.transform;
            lanterns = FindObjectsByType<DyingLanternHazard>(FindObjectsSortMode.None);
        }

        private void Update()
        {
            if (trapMode == TrapMode.PeriodicCycle)
            {
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    isTrapActive = !isTrapActive;
                    timer = isTrapActive ? activeDuration : remoteCycle ? RemoteRecovery : safeOrCooldownDuration;
                    if (!isTrapActive && remoteCycle)
                    {
                        remoteReadyAt = Time.time + RemoteRecovery;
                        remoteCycle = false;
                    }
                    ApplyTrapVisual(isTrapActive);
                    isWarning = false;
                    struckPlayer = false;
                    if (strikeVisual)
                    {
                        if (isTrapActive) strikeVisual.Strike();
                        else strikeVisual.Hide();
                    }
                }
                else if (strikeVisual && !isTrapActive && !isWarning && timer <= warningDuration)
                {
                    isWarning = true;
                    strikeVisual.SetWarning(timer);
                }
            }

            if (hitCooldownTimer > 0f)
            {
                hitCooldownTimer -= Time.deltaTime;
            }

            if (isTrapActive && (!strikeVisual || trapMode != TrapMode.PeriodicCycle || activeDuration - timer < TrapStrikeVisual.ImpactTime))
            if (!isTrapActive || playerTransform == null || hitCooldownTimer > 0f) return;
            if (strikeVisual && trapMode == TrapMode.PeriodicCycle &&
                (struckPlayer || activeDuration - timer >= TrapStrikeVisual.ImpactTime)) return;

            float dist = Vector2.Distance(playerTransform.position, transform.position);
            if (dist > hitRadius) return;

            if (respectLanternSafeZone && IsProtectedByLantern(playerTransform.position))
            {
                return;
            }

            ApplyHitToPlayer();
            struckPlayer = true;
            hitCooldownTimer = damageInterval;
        }

        private bool IsProtectedByLantern(Vector2 playerPos)
        {
            if (lanterns == null || lanterns.Length == 0)
            {
                lanterns = FindObjectsByType<DyingLanternHazard>(FindObjectsSortMode.None);
            }

            foreach (var lantern in lanterns)
            {
                if (lantern != null && lantern.IsPlayerInsideSafeZone(playerPos))
                {
                    return true;
                }
            }

            return false;
        }

        private void ApplyHitToPlayer()
        {
            var stats = playerTransform.GetComponentInParent<PlayerHealthAndScore>();
            if (stats != null)
            {
                if (hpDamage > 0) stats.TakeDamage(hpDamage, water: true);
                if (scorePenalty > 0) stats.AddScore(-scorePenalty);
            }

            if (strikeVisual && trapMode == TrapMode.AlwaysActive) strikeVisual.Strike();

            if (sfxSource != null && triggerClip != null)
            {
                sfxSource.PlayOneShot(triggerClip);
            }
        }

        private void ApplyTrapVisual(bool active)
        {
            if (trapSprite != null)
            {
                trapSprite.color = active ? dangerColor : safeColor;
            }

            if (trapLight != null)
            {
                trapLight.enabled = active;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = isTrapActive ? Color.red : new Color(1f, 0.55f, 0f);
            Gizmos.DrawWireSphere(transform.position, hitRadius);
        }
    }
}
