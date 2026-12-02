using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(Light2D))]
    public class DyingLanternHazard : MonoBehaviour
    {
        [Header("Mốc đo khoảng cách tắt/mở (để trống = đo từ chính đèn)")]
        public Transform referenceAnchor;

        [Header("Độ sáng & bán kính quầng sáng")]
        [Min(0.05f)] public float maxIntensity = 1.2f;
        [Min(0f)] public float minIntensity = 0f;
        public bool turnOffCompletely = true;
        [Min(0f)] public float drainPerSecond = 0.05f;

        [Header("Thu hẹp bán kính ngoài (Point Light Outer Radius)")]
        public bool scaleOuterRadiusWithLight = true;
        [Min(0.1f)] public float maxOuterRadius = 3.5f;
        [Min(0f)] public float minOuterRadius = 0.6f;

        [Header("Tà khí dâng lên")]
        [Range(0f, 1f)] public float corruptionLevel = 0f;
        [Min(0f)] public float corruptionDrainMultiplier = 2.5f;
        public bool forceDimByCorruption = false;

        [Header("Tắt khi tới gần & tự mở khi đi ra xa")]
        public bool suddenDimOnApproach = true;
        [Min(0.2f)] public float triggerRadius = 2.2f;
        public bool autoReopenWhenFar = true;
        [Min(0.5f)] public float reopenDistance = 4.5f;
        [Min(0.05f)] public float reopenIntensity = 1.2f;
        public bool playSoundOnAutoReopen = false;

        [Header("Thắp sáng lại thủ công bằng phím E")]
        [Min(0.2f)] public float interactRadius = 2.5f;
        [Min(0.05f)] public float restoreAmount = 1.2f;
        public bool keepLitAfterRelight = true;
        public Key relightKey = Key.E;
        public bool debugLogInteract = true;

        [Header("Thưởng điểm khi thắp đèn")]
        [Min(0)] public int relightScoreBonus = 10;

        [Header("Vùng sáng an toàn (tùy chọn)")]
        public bool provideSafeZone = true;
        public float safeZoneRadius = 2.2f;
        [Range(0.1f, 0.9f)] public float safeThresholdRatio = 0.35f;

        [Header("Âm thanh (tùy chọn)")]
        public AudioSource sfxSource;
        public AudioClip relightClip;
        public AudioClip dimWarningClip;
        [Range(0.1f, 0.9f)] public float lowLightThresholdRatio = 0.35f;

        private Light2D lanternLight;
        private Transform playerTransform;
        private bool hasPlayedDimWarning;
        private bool isDimmedByApproach;
        private bool stayLitAfterRelight;

        private Vector2 AnchorPosition => referenceAnchor != null
            ? (Vector2)referenceAnchor.position
            : (Vector2)transform.position;

        private void Awake()
        {
            lanternLight = GetComponent<Light2D>();
            float current = lanternLight.intensity > 0f ? lanternLight.intensity : maxIntensity;
            maxIntensity = Mathf.Max(minIntensity + 0.05f, current);
            reopenIntensity = Mathf.Clamp(reopenIntensity > 0f ? reopenIntensity : maxIntensity, 0.05f, maxIntensity);

            if (lanternLight.pointLightOuterRadius > 0f && Mathf.Approximately(maxOuterRadius, 3.5f))
            {
                maxOuterRadius = lanternLight.pointLightOuterRadius;
            }

            lanternLight.enabled = true;
            lanternLight.intensity = maxIntensity;
            ApplyOuterRadiusVisual();
        }

        private void Start()
        {
            FindPlayerIfNeeded();
        }

        private void FindPlayerIfNeeded()
        {
            if (playerTransform != null) return;
            var player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                playerTransform = player.transform;
            }
        }

        public void SetCorruptionLevel(float normalizedLevel)
        {
            corruptionLevel = Mathf.Clamp01(normalizedLevel);
        }

        private void Update()
        {
            if (lanternLight == null) return;
            FindPlayerIfNeeded();

            // 1. Giảm theo thời gian (nếu đã bấm E và bật giữ sáng thì không bị tắt/mờ lại)
            float activeDrain = drainPerSecond * (1f + corruptionLevel * corruptionDrainMultiplier);
            if (!stayLitAfterRelight && activeDrain > 0f && lanternLight.enabled && lanternLight.intensity > minIntensity)
            {
                lanternLight.intensity = Mathf.Max(
                    minIntensity,
                    lanternLight.intensity - activeDrain * Time.deltaTime
                );
                if (turnOffCompletely && lanternLight.intensity <= 0.001f)
                {
                    lanternLight.intensity = 0f;
                    lanternLight.enabled = false;
                }
            }

            // 2. Nếu bật chế độ ép giảm trực tiếp theo mức tà khí (0..1)
            if (!stayLitAfterRelight && forceDimByCorruption && corruptionLevel > 0f)
            {
                float targetByCorruption = Mathf.Lerp(maxIntensity, minIntensity, corruptionLevel);
                if (!isDimmedByApproach)
                {
                    lanternLight.enabled = targetByCorruption > 0.001f || !turnOffCompletely;
                    lanternLight.intensity = lanternLight.enabled ? targetByCorruption : 0f;
                }
            }

            bool hasPlayer = playerTransform != null;
            float anchorDist = hasPlayer
                ? Vector2.Distance(playerTransform.position, AnchorPosition)
                : float.MaxValue;

            // 3. Tới gần -> đèn tắt (chỉ khi chưa từng bấm E thắp sáng giữ đèn)
            if (!stayLitAfterRelight && suddenDimOnApproach && hasPlayer && !isDimmedByApproach && anchorDist <= triggerRadius)
            {
                TriggerSuddenDim();
            }

            // 4. Đi ra xa -> đèn tự mở lại (nếu từng bị tắt do lại gần)
            if (!stayLitAfterRelight && autoReopenWhenFar && hasPlayer && isDimmedByApproach && anchorDist >= reopenDistance)
            {
                ReopenWhenFar();
            }

            // 5. Cảnh báo sắp mờ
            float ratio = GetLightRatio();
            if (!stayLitAfterRelight && !hasPlayedDimWarning && lanternLight.enabled && ratio <= lowLightThresholdRatio)
            {
                hasPlayedDimWarning = true;
                if (sfxSource != null && dimWarningClip != null)
                {
                    sfxSource.PlayOneShot(dimWarningClip);
                }
            }

            // 6. Nhấn E để thắp sáng lại khi đứng gần đèn
            bool pressedE = Keyboard.current != null && Keyboard.current[relightKey].wasPressedThisFrame;
            if (pressedE)
            {
                float lanternDist = hasPlayer
                    ? Vector2.Distance(playerTransform.position, transform.position)
                    : float.MaxValue;

                if (debugLogInteract)
                {
                    Debug.Log($"[DyingLantern] Nhấn E | Player={hasPlayer} | DistToLantern={lanternDist:F2} / {interactRadius}");
                }

                if (hasPlayer && lanternDist <= interactRadius)
                {
                    RelightLantern();
                }
            }

            ApplyOuterRadiusVisual();
        }

        private void ApplyOuterRadiusVisual()
        {
            if (!scaleOuterRadiusWithLight || lanternLight == null) return;
            float t = lanternLight.enabled ? GetLightRatio() : 0f;
            lanternLight.pointLightOuterRadius = Mathf.Lerp(minOuterRadius, maxOuterRadius, t);
        }

        public void TriggerSuddenDim()
        {
            if (stayLitAfterRelight) return;

            isDimmedByApproach = true;
            hasPlayedDimWarning = false;

            if (turnOffCompletely)
            {
                lanternLight.intensity = 0f;
                lanternLight.enabled = false;
            }
            else
            {
                lanternLight.enabled = true;
                lanternLight.intensity = minIntensity;
            }

            ApplyOuterRadiusVisual();

            if (sfxSource != null && dimWarningClip != null)
            {
                sfxSource.PlayOneShot(dimWarningClip);
            }
        }

        public void ReopenWhenFar()
        {
            isDimmedByApproach = false;
            hasPlayedDimWarning = false;

            lanternLight.enabled = true;
            lanternLight.intensity = Mathf.Clamp(reopenIntensity, 0.05f, maxIntensity);
            ApplyOuterRadiusVisual();

            if (playSoundOnAutoReopen && sfxSource != null && relightClip != null)
            {
                sfxSource.PlayOneShot(relightClip);
            }
        }

        public void RelightLantern()
        {
            isDimmedByApproach = false;
            corruptionLevel = 0f;
            if (keepLitAfterRelight)
            {
                stayLitAfterRelight = true;
            }

            lanternLight.enabled = true;

            float baseIntensity = Mathf.Max(minIntensity, lanternLight.intensity);
            if (restoreAmount >= maxIntensity)
            {
                lanternLight.intensity = maxIntensity;
            }
            else
            {
                lanternLight.intensity = Mathf.Min(maxIntensity, baseIntensity + restoreAmount);
            }

            if (scaleOuterRadiusWithLight && lanternLight != null)
            {
                float t = GetLightRatio();
                lanternLight.pointLightOuterRadius = Mathf.Lerp(minOuterRadius, maxOuterRadius, t);
            }

            if (GetLightRatio() > lowLightThresholdRatio)
            {
                hasPlayedDimWarning = false;
            }

            if (sfxSource != null && relightClip != null)
            {
                sfxSource.PlayOneShot(relightClip);
            }

            if (relightScoreBonus > 0 && playerTransform != null)
            {
                var playerStats = playerTransform.GetComponentInParent<PlayerHealthAndScore>();
                if (playerStats != null)
                {
                    playerStats.AddScore(relightScoreBonus);
                }
            }

            if (debugLogInteract)
            {
                Debug.Log($"[DyingLantern] Đã thắp sáng giữ đèn | enabled={lanternLight.enabled} | intensity={lanternLight.intensity:F2} | outerRadius={lanternLight.pointLightOuterRadius:F2}");
            }
        }

        public float GetLightRatio()
        {
            if (!lanternLight.enabled) return 0f;
            float denom = Mathf.Max(0.0001f, maxIntensity - minIntensity);
            return Mathf.Clamp01((lanternLight.intensity - minIntensity) / denom);
        }

        public bool IsPlayerInsideSafeZone(Vector2 worldPos)
        {
            if (!provideSafeZone || !lanternLight.enabled) return false;
            if (GetLightRatio() <= safeThresholdRatio) return false;
            return Vector2.Distance(worldPos, transform.position) <= safeZoneRadius;
        }

        private void OnValidate()
        {
            minIntensity = Mathf.Max(0f, minIntensity);
            maxIntensity = Mathf.Max(minIntensity + 0.05f, maxIntensity);
            minOuterRadius = Mathf.Max(0f, minOuterRadius);
            maxOuterRadius = Mathf.Max(minOuterRadius + 0.1f, maxOuterRadius);
            reopenDistance = Mathf.Max(triggerRadius + 0.2f, reopenDistance);
            safeZoneRadius = Mathf.Max(interactRadius, safeZoneRadius);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 center = AnchorPosition;

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(center, triggerRadius);

            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(center, reopenDistance);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, interactRadius);

            if (provideSafeZone)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(transform.position, safeZoneRadius);
            }
        }
    }
}