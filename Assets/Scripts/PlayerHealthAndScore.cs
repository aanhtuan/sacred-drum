using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using TMPro;

namespace SacredDrum.Gameplay
{
    public class PlayerHealthAndScore : MonoBehaviour
    {
        [Header("Chỉ số Máu (HP)")]
        [Min(1)] public int maxHP = 100;
        public int currentHP = 100;
        internal float PreciseHP { get; private set; }
        private void SetHP(float hp)
        {
            PreciseHP = Mathf.Clamp(hp, 0, EffectiveMaxHP);
            currentHP = PreciseHP <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(PreciseHP));
        }
        [Min(0f)] public float invincibleDuration = 1.0f;

        [Header("Điểm số (Score)")]
        public int currentScore = 0;

        [Header("Giao diện HUD (kéo TextMeshProUGUI vào)")]
        public TextMeshProUGUI hpText;
        public TextMeshProUGUI scoreText;

        [Header("Âm thanh (tùy chọn)")]
        public AudioSource sfxSource;
        public AudioClip hurtClip;
        public AudioClip scoreClip;

        [Header("Sự kiện khi hết máu")]
        public bool reloadSceneOnDeath = true;
        public UnityEvent onPlayerDied;

        private float invincibleTimer;
        private Rigidbody2D rb;
        private FieldInventory inventory;
        public int EffectiveMaxHP => maxHP + (inventory ? inventory.BonusHealth : 0);
        public event Action Died;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            inventory = GetComponent<FieldInventory>();
            if (!inventory) inventory = gameObject.AddComponent<FieldInventory>();
            SetHP(Mathf.Max(1, currentHP));
            RefreshHUD();
        }

        private void Start()
        {
            if (!FindAnyObjectByType<FieldInventoryView>())
            {
                var host = new GameObject("SharedFieldInventoryUI");
                host.AddComponent<FieldInventoryView>();
            }
        }

        internal void RestoreCampaignHealth(float hp)
        {
            SetHP(hp);
            RefreshHUD();
        }

        private void Update()
        {
            if (invincibleTimer > 0f)
            {
                invincibleTimer -= Time.deltaTime;
            }
        }

        public void TakeDamage(int damage, Vector2 knockbackDir = default, float knockbackForce = 0f, bool water = false)
        {
            if (GameplayFlow.IsFrozen || damage <= 0 || invincibleTimer > 0f || currentHP <= 0) return;
            float finalDamage = inventory ? inventory.ResolveDamage(damage, water) : damage;
            ApplyDamage(finalDamage, knockbackDir, knockbackForce);
        }

        internal bool TriggerFatalTrap()
        {
            if (GameplayFlow.IsFrozen || currentHP <= 0) return false;
            ApplyDamage(PreciseHP, Vector2.zero, 0f);
            return true;
        }

        private void ApplyDamage(float damage, Vector2 knockbackDir, float knockbackForce)
        {
            SetHP(inventory ? inventory.AfterDamage(PreciseHP - damage) : PreciseHP - damage);
            invincibleTimer = invincibleDuration;

            if (rb != null && knockbackForce > 0f && knockbackDir.sqrMagnitude > 0.001f)
            {
                rb.AddForce(knockbackDir.normalized * knockbackForce, ForceMode2D.Impulse);
            }

            if (sfxSource != null && hurtClip != null)
            {
                sfxSource.PlayOneShot(hurtClip);
            }

            RefreshHUD();

            if (currentHP <= 0)
            {
                GetComponent<MinhSpriteAnimation>()?.PlayDefeat();
                onPlayerDied?.Invoke();
                Died?.Invoke();
                if (reloadSceneOnDeath)
                {
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                }
            }
        }

        public void RestoreHealth(float protection = 0f)
        {
            GetComponent<MinhSpriteAnimation>()?.ResetDefeat();
            SetHP(EffectiveMaxHP);
            invincibleTimer = protection;
            RefreshHUD();
        }

        public bool TryHeal(float amount)
        {
            int cap = EffectiveMaxHP;
            if (amount <= 0f || currentHP <= 0 || PreciseHP >= cap) return false;
            SetHP(PreciseHP + amount);
            RefreshHUD();
            return true;
        }

        internal void RefreshMaxHealth(int oldMax)
        {
            int cap = EffectiveMaxHP;
            if (currentHP > 0 && oldMax > 0)
            {
                SetHP((float)((double)PreciseHP * cap / oldMax));
            }
            RefreshHUD();
        }

        public void Heal(int amount) => TryHeal(amount);

        public void AddScore(int points)
        {
            if (points == 0) return;
            currentScore = Mathf.Max(0, currentScore + points);

            if (points > 0 && sfxSource != null && scoreClip != null)
            {
                sfxSource.PlayOneShot(scoreClip);
            }

            RefreshHUD();
        }

        public void RefreshHUD()
        {
            if (hpText != null)
            {
                hpText.text = $"HP: {currentHP}/{EffectiveMaxHP}";
            }

            if (scoreText != null)
            {
                scoreText.text = $"Điểm: {currentScore}";
            }
        }
    }
}
