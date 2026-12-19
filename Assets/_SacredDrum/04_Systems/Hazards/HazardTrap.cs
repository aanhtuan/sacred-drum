using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class HazardTrap : MonoBehaviour
    {
        public enum TrapType { Spikes, Fire, Saw }

        [SerializeField] private TrapType trapType;
        [SerializeField, Min(1)] private int damage = 15;
        [SerializeField, Min(0f)] private float activeTime = 1.2f;
        [SerializeField, Min(0f)] private float inactiveTime = 1.2f;
        [SerializeField, Min(0f)] private float hitCooldown = 0.8f;
        [SerializeField] private Color activeColor = Color.white;
        [SerializeField] private Color inactiveColor = new Color(1f, 1f, 1f, 0.35f);
        [SerializeField] private bool fatalInField;

        private Collider2D hitbox;
        private SpriteRenderer sprite;
        private float nextHitTime;
        private bool isActive = true;
        private float cycleStartedAt;
        private LineRenderer flame;

        private void Awake()
        {
            hitbox = GetComponent<Collider2D>();
            hitbox.isTrigger = true;
            sprite = GetComponent<SpriteRenderer>();
            cycleStartedAt = Time.time - Mathf.Repeat(transform.position.x * .37f, activeTime + inactiveTime);
            if (trapType == TrapType.Fire)
            {
                var jet = new GameObject("FlameJet");
                jet.transform.SetParent(transform, false);
                flame = jet.AddComponent<LineRenderer>();
                flame.useWorldSpace = false;
                flame.sharedMaterial = HitEffect.Material;
                flame.sortingOrder = 110;
                flame.positionCount = 6;
                flame.startWidth = .32f;
                flame.endWidth = .015f;
                flame.startColor = new Color(1, .8f, .25f);
                flame.endColor = new Color(1, .15f, .02f, .2f);
            }
            UpdateVisual();
        }

        private void Update()
        {
            if (flame != null)
            {
                flame.enabled = isActive;
                for (int i = 0; i < 6; i++)
                    flame.SetPosition(i, new Vector3(Mathf.Sin(Time.time * 24 + i * 2) * .07f * i / 5, i * .15f, 0));
            }
            if (trapType == TrapType.Spikes)
            {
                Vector3 scale = transform.localScale;
                scale.y = Mathf.MoveTowards(scale.y, isActive ? 1 : .2f, Time.deltaTime * 8);
                transform.localScale = scale;
            }
            if (trapType == TrapType.Saw)
            {
                transform.Rotate(0, 0, -360 * Time.deltaTime);
                return;
            }
            if (activeTime <= 0f || inactiveTime <= 0f) return;
            float cycleLength = activeTime + inactiveTime;
            float cycleTime = Mathf.Repeat(Time.time - cycleStartedAt, cycleLength);
            bool shouldBeActive = cycleTime < activeTime;
            if (!shouldBeActive && cycleTime > cycleLength - .6f && sprite != null)
                sprite.color = Mathf.Sin(Time.time * 25) > 0 ? Color.yellow : inactiveColor;
            if (shouldBeActive == isActive) return;
            isActive = shouldBeActive;
            hitbox.enabled = isActive;
            UpdateVisual();
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!isActive) return;
            if (Time.time < nextHitTime) return;
            PlayerHealth health = other.GetComponent<PlayerHealth>();
            if (health == null || (trapType == TrapType.Spikes && health.GetComponent<PlayerController>().IsAirborne)) return;
            nextHitTime = Time.time + hitCooldown;
            if (fatalInField)
            {
                health.HeavyTrap();
                return;
            }
            Vector2 direction = other.transform.position - transform.position;
            if (direction.sqrMagnitude < .01f) direction = Vector2.up;
            health.TakeDamage(damage, direction);
        }

        private void UpdateVisual()
        {
            if (sprite != null) sprite.color = isActive ? activeColor : inactiveColor;
        }
    }
}
