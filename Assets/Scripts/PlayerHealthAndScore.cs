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
        public event Action Died;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            currentHP = Mathf.Clamp(currentHP, 1, maxHP);
            RefreshHUD();
        }

        private void Update()
        {
            if (invincibleTimer > 0f)
            {
                invincibleTimer -= Time.deltaTime;
            }
        }

        public void TakeDamage(int damage, Vector2 knockbackDir = default, float knockbackForce = 0f)
        {
            if (GameplayFlow.IsFrozen || damage <= 0 || invincibleTimer > 0f || currentHP <= 0) return;
            ApplyDamage(damage, knockbackDir, knockbackForce);
        }

        internal bool TriggerFatalTrap()
        {
            if (GameplayFlow.IsFrozen || currentHP <= 0) return false;
            ApplyDamage(currentHP, Vector2.zero, 0f);
            return true;
        }

        private void ApplyDamage(int damage, Vector2 knockbackDir, float knockbackForce)
        {
            currentHP = Mathf.Max(0, currentHP - damage);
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
            currentHP = maxHP;
            invincibleTimer = protection;
            RefreshHUD();
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || currentHP <= 0) return;
            currentHP = Mathf.Min(maxHP, currentHP + amount);
            RefreshHUD();
        }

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
                hpText.text = $"HP: {currentHP}/{maxHP}";
            }

            if (scoreText != null)
            {
                scoreText.text = $"Điểm: {currentScore}";
            }
        }
    }
}
