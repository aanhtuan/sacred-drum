using UnityEngine;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class RiverCurrent : MonoBehaviour
    {
        [SerializeField] private RiverDrain river;
        [SerializeField] private PlayerController player;
        [SerializeField] private SpriteRenderer[] foam;
        [SerializeField] private float channelCenter = 20.68f;
        [SerializeField, Min(.1f)] private float channelHalfWidth = .8f;
        private const float Cycle = 4.4f;
        private const float WarningAt = 1.8f;
        private const float SurgeAt = 2.65f;
        private const float RecedeAt = 3.45f;
        private Collider2D feet;

        private void Awake() => feet = player.GetComponent<Collider2D>();

        private void Update()
        {
            float moment = Mathf.Repeat(Time.timeSinceLevelLoad, Cycle);
            bool surging = moment >= SurgeAt && moment < RecedeAt;
            bool warning = moment >= WarningAt && moment < SurgeAt;
            float swell = surging ? Mathf.Sin(Mathf.PI * Mathf.InverseLerp(SurgeAt, RecedeAt, moment)) : 0f;
            Vector2 position = feet.bounds.center;
            bool inChannel = Mathf.Abs(position.x - channelCenter) <= channelHalfWidth;
            player.CurrentVelocity = surging && inChannel && player.CanControl && river.IsWetAt(position)
                ? Vector2.down * (1.4f + swell * 1.1f)
                : Vector2.zero;

            foreach (var spray in foam)
            {
                Vector3 anchor = spray.transform.parent.position;
                spray.enabled = (warning || surging) && river.IsWetAt(anchor) &&
                    river.IsWetAt(anchor + Vector3.up) && river.IsWetAt(anchor + Vector3.down);
                if (!spray.enabled) continue;
                spray.transform.position = anchor + Vector3.down * Mathf.Lerp(0f, .7f,
                    Mathf.InverseLerp(WarningAt, RecedeAt, moment));
                float opacity = warning ? Mathf.Lerp(.38f, .82f, Mathf.InverseLerp(WarningAt, SurgeAt, moment)) : .8f + swell * .2f;
                spray.color = new Color(1f, 1f, 1f, opacity);
            }
        }

        private void OnDisable()
        {
            if (player) player.CurrentVelocity = Vector2.zero;
            foreach (var spray in foam) if (spray) spray.enabled = false;
        }
    }
}
