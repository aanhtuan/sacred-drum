using UnityEngine;
using UnityEngine.Serialization;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class CorridorTrap : MonoBehaviour
    {
        public enum TrapKind { Spikes, Sluice, FalseFloor, DoubleStrike }

        [SerializeField] private TrapKind kind;
        [SerializeField] private Vector2 size = new(3f, .9f);
        [SerializeField] private bool eastWestTravel;
        [SerializeField] private float phaseOffset;
        [SerializeField] private SpriteRenderer[] plates;
        [SerializeField] private SpriteRenderer[] strikes;
        [SerializeField] private SpriteRenderer pit;
        [SerializeField] private BoxCollider2D barrier;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip impactSound;
        [FormerlySerializedAs("fatalInField")]
        [SerializeField] private bool fatal;

        private const float Cycle = 4.1f;
        private const float WarningAt = 1.9f;
        private const float StrikeAt = 2.65f;
        private const float RecoverAt = 3.35f;
        private PlayerController player;
        private Collider2D feet;
        private PlayerTrapFall fall;
        private float startedAt;
        private float surpriseAt = float.PositiveInfinity;
        private bool surprisePlayed;
        private bool sprung;
        private bool struck;
        private bool playedImpact;
        private Vector2 previousFeet;

        private Vector2 Travel => eastWestTravel ? Vector2.right : Vector2.up;
        private Vector2 Across => eastWestTravel ? Vector2.up : Vector2.right;
        private float Width => eastWestTravel ? size.y : size.x;
        private float Depth => eastWestTravel ? size.x : size.y;

        private void OnEnable()
        {
            startedAt = Time.time + phaseOffset;
            struck = playedImpact = false;
        }

        private void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            feet = player.GetComponent<Collider2D>();
            fall = player.GetComponent<PlayerTrapFall>();
            previousFeet = feet.bounds.center;
        }

        private void FixedUpdate()
        {
            if (!player) return;
            Vector2 position = feet.bounds.center;
            bool playerReady = player.CanControl && !player.IsDashing && (!player.IsAirborne || kind == TrapKind.Sluice) && (fatal || !player.IsStunned);
            if (kind == TrapKind.FalseFloor) UpdateFalseFloor(position, playerReady);
            else UpdateCycle(position, playerReady);
            previousFeet = position;
        }

        private void UpdateCycle(Vector2 position, bool playerReady)
        {
            float time = Mathf.Repeat(Mathf.Max(0f, Time.time - startedAt), Cycle);
            bool warning = time >= WarningAt && time < StrikeAt;
            bool active = time >= StrikeAt && time < RecoverAt;
            if (kind == TrapKind.DoubleStrike)
            {
                warning = time >= 1.1f && time < 1.72f || time >= 2.15f && time < 2.37f;
                active = time >= 1.72f && time < 1.95f || time >= 2.37f && time < 3.05f;
            }
            SetVisuals(warning, active);
            if (barrier)
            {
                barrier.enabled = active;
                if (active && kind != TrapKind.Sluice && feet.enabled)
                    Physics2D.IgnoreCollision(feet, barrier, player.IsAirborne || player.IsDashing);
            }
            if (!active) { struck = playedImpact = false; return; }
            PlayImpact();
            if (!struck && playerReady && Contains(position))
                struck = Hit(kind == TrapKind.Sluice ? 24 : 19);
        }

        private void UpdateFalseFloor(Vector2 position, bool playerReady)
        {
            float across = Vector2.Dot(position - (Vector2)transform.position, Across);
            bool inTrap = Contains(position);
            if (playerReady && inTrap && across <= 0f && !sprung)
            {
                Vector2 back = EscapeDirection();
                Vector2 landing = (Vector2)transform.position - Across * Width * .25f;
                Vector2 exit = landing + back * (Depth * .5f + .85f);
                bool caught = fatal ? Hit(27) : fall && fall.Begin(landing, exit);
                if (caught)
                {
                    sprung = true;
                    pit.enabled = true;
                    playedImpact = false;
                    PlayImpact();
                }
                return;
            }

            float ahead = Mathf.Abs(Vector2.Dot(position - (Vector2)transform.position, Travel));
            if (sprung && playerReady && ahead < Depth * .5f + 1.4f &&
                across > 0f && across <= Width * .5f && float.IsPositiveInfinity(surpriseAt))
                surpriseAt = Time.time + .48f;
            bool warning = Time.time < surpriseAt && !float.IsPositiveInfinity(surpriseAt);
            bool active = Time.time >= surpriseAt && Time.time < surpriseAt + .52f;
            SetVisuals(warning, active);
            if (active && !struck && playerReady && inTrap && across > 0f)
                struck = Hit(22);
            if (active && !surprisePlayed)
            {
                surprisePlayed = true;
                playedImpact = false;
                PlayImpact();
            }
        }

        private bool Hit(int wellDamage)
        {
            if (fatal) return PlayerTrapFall.TryHeavyHit(player);
            return PlayerTrapFall.Damage(player, EscapeDirection(), wellDamage);
        }

        private bool Contains(Vector2 point)
        {
            Vector2 delta = point - (Vector2)transform.position;
            return Mathf.Abs(delta.x) <= size.x * .5f + .12f &&
                Mathf.Abs(delta.y) <= size.y * .5f + .12f;
        }

        private Vector2 EscapeDirection()
        {
            float side = Vector2.Dot(previousFeet - (Vector2)transform.position, Travel);
            return side >= 0f ? Travel : -Travel;
        }

        private void SetVisuals(bool warning, bool active)
        {
            foreach (var plate in plates)
            {
                plate.enabled = kind != TrapKind.FalseFloor || warning || active;
                plate.color = warning ? new Color(1f, .78f, .47f) : Color.white;
            }
            foreach (var strike in strikes) strike.enabled = active;
        }

        private void PlayImpact()
        {
            if (playedImpact) return;
            playedImpact = true;
            if (audioSource && impactSound) audioSource.PlayOneShot(impactSound, .5f);
        }

        private void OnDisable()
        {
            if (barrier) barrier.enabled = false;
            foreach (var strike in strikes) if (strike) strike.enabled = false;
        }
    }
}
