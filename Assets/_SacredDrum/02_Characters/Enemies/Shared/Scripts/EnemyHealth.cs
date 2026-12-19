using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(DamageFlash), typeof(Rigidbody2D))]
    public sealed class EnemyHealth : MonoBehaviour
    {
        [SerializeField] private int maxHealth = 3;
        [SerializeField, Min(0)] private int armor;
        [SerializeField, Min(.2f)] private float deathDuration = 1.1f;
        [SerializeField] private bool strawEffects = true;
        private readonly List<Collider2D> disabledOnDeath = new();
        private Rigidbody2D body;
        private float hurtUntil, staggerUntil;
        private Coroutine removal, poison;
        private Vector2 recoil;
        private float recoilUntil;

        internal bool ApplyRecoil()
        {
            if (Time.time >= recoilUntil) return false;
            body.linearVelocity = recoil * Mathf.Clamp01((recoilUntil - Time.time) / .14f);
            return true;
        }

        public bool IsBoss => GetComponent<AshRatKeykeeper>() || GetComponent<DrumGuardianBoss>();
        public bool TryStun(float seconds)
        {
            if (IsDead || (TryGetComponent<DrumGuardianBoss>(out var crab) && crab.TryBlockHit())) return false;
            staggerUntil = Mathf.Max(staggerUntil, Time.time + seconds);
            return true;
        }
        public void ApplyPoison(float amount)
        {
            if (poison != null) StopCoroutine(poison);
            poison = StartCoroutine(PoisonTicks(amount));
        }
        private IEnumerator PoisonTicks(float amount)
        {
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForSeconds(1);
                if (IsDead) yield break;
                TakeStaffDamage(amount, Vector2.zero, penetration: 1f);
            }
        }
        public int MaxHealth => maxHealth;
        public int CurrentHealth => Mathf.CeilToInt(HealthRemaining);
        public float HealthRemaining { get; private set; }
        public bool IsDead => HealthRemaining <= 0f;
        public bool IsHurt => Time.time < hurtUntil;
        public bool IsStaggered => Time.time < staggerUntil;
        public EncounterGroup Group { get; set; }
        public event Action Died;
        public event Action Damaged;
        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            HealthRemaining = maxHealth;
        }
        internal void SetSpiritHealth(int value) => ConfigureHealth(value, armor);

        internal void ConfigureHealth(int value, int defense)
        {
            armor = defense;
            maxHealth = value;
            HealthRemaining = maxHealth;
        }

        public void ResetForRetry(Vector3 position)
        {
            if (poison != null) StopCoroutine(poison);
            if (removal != null) StopCoroutine(removal);
            removal = null;
            HealthRemaining = maxHealth;
            recoilUntil = hurtUntil = staggerUntil = 0;
            transform.position = position;
            body.position = position;
            body.linearVelocity = Vector2.zero;
            foreach (var shape in disabledOnDeath) if (shape) shape.enabled = true;
            disabledOnDeath.Clear();
            GetComponent<DamageFlash>().ResetVisual();
            GetComponent<ScarecrowPatrol>()?.ResetForRetry();
            GetComponent<WaterSpiritGuard>()?.ResetForRetry();
            gameObject.SetActive(true);
            GetComponent<ScarecrowIdleVariation>()?.PreviewIdle();
        }
        public void TakeDamage(int amount, Vector2 direction) => TakeStaffDamage(amount, direction);

        public float TakeStaffDamage(float amount, Vector2 direction, float stagger = 0f, float penetration = 0, bool fromCharm = false, float push = 3f)
        {
            if (IsDead || amount <= 0 || (GameplayFlow.IsReading && !fromCharm)) return 0f;
            if (TryGetComponent<DrumGuardianBoss>(out var drumGuardian) && drumGuardian.TryBlockHit()) return 0f;
            Group?.Begin();
            float damage = Mathf.Min(HealthRemaining, Mathf.Max(0, amount - armor * (1 - penetration)));
            if (damage == 0)
            {
                CombatFeedback.Impact(false);
                HitEffect.Create(transform.position + Vector3.up * .45f, new Color(.62f, .66f, .72f), false);
                return 0f;
            }
            HealthRemaining -= damage;
            staggerUntil = Mathf.Max(staggerUntil, Time.time + stagger);
            hurtUntil = Mathf.Max(Time.time + .25f, staggerUntil);
            GetComponent<DamageFlash>().Flash();
            var patrol = GetComponent<ScarecrowPatrol>();
            bool committed = armor > 0 || (patrol && patrol.IsCommitted);
            if (!IsDead && direction.sqrMagnitude > .001f && (IsBoss || !committed))
            {
                recoil = direction.normalized * Mathf.Clamp(push * .8f, 1.6f, 3.5f);
                recoilUntil = Time.time + .14f;
                if (IsBoss) GameplayFlow.HitStop(.032f);
            }
            body.linearVelocity = committed ? Vector2.zero : direction.normalized * push;
            CombatFeedback.Impact(IsDead);
            HitEffect.Create(transform.position + Vector3.up * .4f, new Color(.9f, .72f, .32f), strawEffects);
            var visual = GetComponent<ScarecrowIdleVariation>();
            if (visual != null && (!committed || IsDead)) visual.PreviewReaction(IsDead ? "Die" : "Hurt");
            if (!IsDead)
            {
                Damaged?.Invoke();
                return damage;
            }
            body.linearVelocity = Vector2.zero;
            foreach (var collider in GetComponentsInChildren<Collider2D>())
                if (collider.enabled && collider.attachedRigidbody == body)
                {
                    collider.enabled = false;
                    disabledOnDeath.Add(collider);
                }
            patrol?.CancelAttack();
            CampaignRun.Current.Defeat(this);
            if (Group) Group.OnMemberDied(transform.position);
            Died?.Invoke();
            removal = StartCoroutine(RemoveAfterDeath(visual ? visual.CurrentClipDuration : deathDuration));
            return damage;
        }

        private IEnumerator RemoveAfterDeath(float seconds)
        {
            yield return new WaitForSeconds(Mathf.Max(.2f, seconds));
            if (!Group && TryGetComponent<FieldForager>(out var forager) && forager.CanRespawn)
            {
                forager.HideUntilRespawn();
                yield return new WaitUntil(() => forager.ReadyToRespawn);
                removal = null;
                forager.RespawnAtHome();
                yield break;
            }
            if (TryGetComponent<WaterSpiritGuard>(out var guard) && guard.CanRespawn)
            {
                guard.HideUntilRespawn();
                yield return new WaitUntil(() => guard.ReadyToRespawn);
                removal = null;
                guard.RespawnAtOrigin();
                yield break;
            }
            removal = null;
            if (Group) gameObject.SetActive(false);
            else Destroy(gameObject);
        }
    }
}
