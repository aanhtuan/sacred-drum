using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed class AnMocTrap : MonoBehaviour
    {
        public enum Kind { Bow, Leaves, Dragon, Lotus }

        [SerializeField] private Kind kind;
        [SerializeField] private Sprite warning, attack;
        [SerializeField] private AudioClip cue;
        private SpriteRenderer prop, effect, bolt;
        private AudioSource sound;
        private Vector2 direction;
        private bool armed, hitPlayer;
        private float elapsed, cooldown;
        private Vector2 Origin => transform.position;
        private float WarningTime => kind switch
        {
            Kind.Bow => .9f, Kind.Leaves => .6f, Kind.Dragon => 1.1f, _ => 1.2f
        };
        private float Duration => kind switch
        {
            Kind.Bow => 1.1f, Kind.Leaves => .38f, Kind.Dragon => 1.65f, _ => 2f
        };

        private void Awake()
        {
            prop = GetComponentInChildren<SpriteRenderer>();
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            effect = MakeEffect("Tín hiệu");
            if (kind == Kind.Bow) bolt = MakeEffect("Tên thứ hai");
        }

        private SpriteRenderer MakeEffect(string label)
        {
            var sprite = new GameObject(label).AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(transform, false);
            sprite.sharedMaterial = prop.sharedMaterial;
            sprite.sortingOrder = 35;
            sprite.enabled = false;
            return sprite;
        }

        internal void Disarm()
        {
            if (!armed) return;
            armed = false;
            effect.enabled = false;
            if (bolt) bolt.enabled = false;
            prop.transform.localScale = Vector3.one;
            prop.transform.localRotation = Quaternion.identity;
            cooldown = 4;
        }

        internal void Tick(PlayerController player, Vector2 feet)
        {
            if (!armed)
            {
                cooldown -= Time.deltaTime;
                float range = kind switch { Kind.Bow => 5.4f, Kind.Leaves => 1.65f, Kind.Dragon => 3.4f, _ => 3f };
                if (cooldown > 0 || (feet - Origin).sqrMagnitude > range * range ||
                    !CombatSight.IsClear(Origin, feet, gameObject, player.gameObject)) return;
                Arm(feet);
            }

            elapsed += Time.deltaTime;
            if (elapsed < WarningTime)
            {
                float pulse = Mathf.Sin(elapsed * 34);
                if (kind == Kind.Leaves) prop.transform.localRotation = Quaternion.Euler(0, 0, pulse * 12);
                if (kind == Kind.Lotus) prop.transform.localScale = Vector3.one * (1 + elapsed * .32f);
                effect.color = new Color(1, 1, 1, .8f + pulse * .2f);
                return;
            }

            float time = elapsed - WarningTime;
            if (time >= Duration) { Disarm(); return; }
            if (effect.sprite != attack)
            {
                effect.drawMode = SpriteDrawMode.Simple;
                effect.sprite = attack;
                effect.color = Color.white;
                effect.transform.localScale = Vector3.one;
                effect.transform.localPosition = Vector3.zero;
                if (bolt)
                {
                    bolt.sprite = attack;
                    bolt.transform.rotation = effect.transform.rotation;
                    bolt.enabled = false;
                }
            }
            if (bolt)
            {
                Fly(effect, time, player);
                Fly(bolt, time - .35f, player);
            }
            else
            {
                if (kind == Kind.Leaves)
                {
                    float lift = Mathf.SmoothStep(0, 1, Mathf.Min(time, Duration - time) / .085f);
                    effect.transform.localScale = new Vector3(1, .48f + .52f * lift, 1);
                    effect.transform.localPosition = Vector3.down * (.55f * (1 - lift));
                }
                else effect.transform.localScale = Vector3.one * (1 + .04f * Mathf.Sin(time * 32));
                if (kind == Kind.Lotus) effect.transform.rotation = Quaternion.Euler(0, 0, time * 34);
                StrikeArea(player, feet);
            }
        }

        private void Arm(Vector2 feet)
        {
            armed = true;
            elapsed = 0;
            hitPlayer = false;
            sound.PlayOneShot(cue, .45f);
            effect.sprite = warning;
            effect.enabled = true;
            effect.transform.localScale = Vector3.one;
            if (!bolt) return;

            direction = (feet - Origin).normalized;
            if (direction == Vector2.zero) direction = Vector2.right;
            effect.transform.right = direction;
            prop.transform.right = direction;
            float length = 9;
            foreach (var hit in Physics2D.RaycastAll(Origin, direction, length))
            {
                if (hit.collider.isTrigger || hit.collider.GetComponentInParent<EnemyHealth>() ||
                    hit.collider.GetComponentInParent<PlayerController>()) continue;
                length = hit.distance;
                break;
            }
            effect.transform.position = Origin + direction * length * .5f;
            effect.drawMode = SpriteDrawMode.Tiled;
            effect.size = new Vector2(length, warning.bounds.size.y);
        }

        private void Fly(SpriteRenderer arrow, float time, PlayerController player)
        {
            if (time < 0) return;
            if (time <= Time.deltaTime && arrow == bolt) arrow.enabled = true;
            if (!arrow.enabled) return;
            float start = Mathf.Max(0, time - Time.deltaTime) * 12;
            var from = Origin + direction * start;
            arrow.transform.position = Origin + direction * time * 12;
            foreach (var hit in Physics2D.RaycastAll(from, direction, time * 12 - start))
            {
                if (hit.collider.GetComponentInParent<EnemyHealth>()) continue;
                if (hit.collider.GetComponentInParent<PlayerController>() == player)
                {
                    if (player.IsDashing) continue;
                    player.GetComponent<PlayerHealthAndScore>().TakeDamage(18);
                }
                else if (hit.collider.isTrigger) continue;
                arrow.enabled = false;
                return;
            }
        }

        private bool Contains(Vector2 point)
        {
            var delta = point - Origin;
            if (kind == Kind.Dragon) return Mathf.Abs(delta.x) <= .82f && Mathf.Abs(delta.y) <= 2.55f;
            return delta.magnitude <= (kind == Kind.Lotus ? 2.55f : 1.27f);
        }

        private void StrikeArea(PlayerController player, Vector2 feet)
        {
            int damage = kind == Kind.Leaves ? 16 : 22;
            if (!hitPlayer && Contains(feet) && !player.IsDashing &&
                !(kind == Kind.Leaves && player.IsAirborne) &&
                CombatSight.IsClear(Origin, feet, gameObject, player.gameObject))
            {
                hitPlayer = true;
                if (kind == Kind.Lotus) player.GetComponent<FieldInventory>()?.Poison();
                else player.GetComponent<PlayerHealthAndScore>().TakeDamage(damage);
            }
        }
    }
}
