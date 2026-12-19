using UnityEngine;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class FieldSweepingSaw : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer blade;
        [SerializeField] private Vector2 travel = new(2.1f, 0f);
        [SerializeField, Min(.15f)] private float bladeRadius = .34f;
        private const float SweepSeconds = 1.15f;
        private const float EndPause = .65f;
        private PlayerController player;
        private GiengLangAdventure well;
        private Collider2D feet;
        private int knownRetries;
        private float started;
        private bool reverse;

        private void OnEnable() => started = Time.time;

        private void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            well = FindAnyObjectByType<GiengLangAdventure>();
            if (player) feet = player.GetComponent<Collider2D>();
            knownRetries = RetryCount;
        }

        private void FixedUpdate()
        {
            if (!player || !blade) return;
            int retries = RetryCount;
            if (knownRetries != retries && player.CanControl)
            {
                if ((retries - knownRetries) % 2 != 0) reverse = !reverse;
                knownRetries = retries;
                started = Time.time;
            }

            float halfCycle = SweepSeconds + EndPause;
            float moment = Mathf.Repeat(Time.time - started, 2f * halfCycle);
            float t = Mathf.Clamp01((moment % halfCycle - EndPause) / SweepSeconds);
            float progress = (moment >= halfCycle) != reverse ? 1f - t : t;
            Vector2 position = (Vector2)transform.position + travel * (progress - .5f);
            blade.transform.position = position;
            blade.transform.Rotate(0f, 0f, -520f * Time.fixedDeltaTime);
            if ((feet.ClosestPoint(position) - position).sqrMagnitude <= bladeRadius * bladeRadius)
                PlayerTrapFall.HitFieldHazard(player, 20, (Vector2)feet.bounds.center - position);
        }

        private int RetryCount => Level1Manager.Instance ? Level1Manager.Instance.RetryCount : well ? well.RetryCount : 0;
    }
}
