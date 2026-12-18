using UnityEngine;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class FieldPrankTrap : MonoBehaviour
    {
        public enum PrankKind { ReturnPlate, CrumblingFloor }
        private enum Phase { Ready, Warning, Active, Recovery, Spent }

        [SerializeField] private PrankKind kind;
        [SerializeField] private bool eastWestTravel;
        [SerializeField] private Vector2 size = new(3f, 1f);
        [SerializeField] private SpriteRenderer[] warnings = System.Array.Empty<SpriteRenderer>();
        [SerializeField] private SpriteRenderer[] strikes = System.Array.Empty<SpriteRenderer>();
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip impactSound;

        private PlayerController player;
        private Collider2D feet;
        private Phase phase;
        private float phaseUntil;
        private int entrySide;
        private bool crossed;

        private float HalfDepth => (eastWestTravel ? size.x : size.y) * .5f;
        private float HalfWidth => (eastWestTravel ? size.y : size.x) * .5f;

        private void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            if (player) feet = player.GetComponent<Collider2D>();
        }

        private void FixedUpdate()
        {
            if (!player || phase == Phase.Spent) return;
            Vector2 relative = feet.bounds.center - transform.position;
            float along = eastWestTravel ? relative.x : relative.y;
            float across = eastWestTravel ? relative.y : relative.x;
            bool inLane = Mathf.Abs(across) <= HalfWidth + .10f;
            bool occupied = inLane && Mathf.Abs(along) <= HalfDepth + .13f;
            bool alive = player.CanControl && !player.IsAirborne;

            if (phase == Phase.Ready && alive)
            {
                if (kind == PrankKind.ReturnPlate) TrackCrossing(along, inLane);
                else if (occupied) OpenPit();
            }
            else if (phase == Phase.Warning && Time.time >= phaseUntil)
                OpenPit();
            else if (phase == Phase.Active && Time.time >= phaseUntil)
            {
                SetVisible(strikes, false);
                phase = kind == PrankKind.ReturnPlate ? Phase.Spent : Phase.Recovery;
                phaseUntil = Time.time + 1.45f;
            }
            else if (phase == Phase.Recovery && Time.time >= phaseUntil && !occupied)
                phase = Phase.Ready;

            if (phase == Phase.Active && occupied && alive)
            {
                if (kind == PrankKind.CrumblingFloor) PlayerTrapFall.TryHeavyHit(player);
                else PlayerTrapFall.HitFieldHazard(player, 15, eastWestTravel ? Vector2.right : Vector2.up);
            }
        }

        private void OpenPit()
        {
            phase = Phase.Active;
            phaseUntil = Time.time + .72f;
            SetVisible(warnings, false);
            SetVisible(strikes, true);
            if (kind == PrankKind.ReturnPlate && audioSource && impactSound)
                audioSource.PlayOneShot(impactSound, .5f);
        }

        private void TrackCrossing(float along, bool inLane)
        {
            if (!inLane) return;
            float distance = Mathf.Abs(along);
            int side = along < 0 ? -1 : 1;
            if (entrySide == 0 && distance > HalfDepth && distance < HalfDepth + 1.2f)
                entrySide = side;
            if (!crossed && entrySide != 0 && side != entrySide && distance >= HalfDepth + .35f)
            {
                crossed = true;
                return;
            }
            if (crossed && side != entrySide && distance < HalfDepth + .20f) StartWarning(.23f);
        }

        private void StartWarning(float duration)
        {
            phase = Phase.Warning;
            phaseUntil = Time.time + duration;
            SetVisible(warnings, true);
        }

        private void OnDisable()
        {
            if (phase == Phase.Warning || phase == Phase.Active)
                phase = kind == PrankKind.ReturnPlate ? Phase.Spent : Phase.Ready;
            SetVisible(warnings, false);
            SetVisible(strikes, false);
        }

        private static void SetVisible(SpriteRenderer[] renderers, bool visible)
        {
            foreach (var sprite in renderers)
                if (sprite) sprite.enabled = visible;
        }
    }
}
