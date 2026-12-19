using UnityEngine;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ThuyAnhVisual : MonoBehaviour
    {
        public enum Pose { Standing, Gathering, Slam, Wave, Exhausted, Dissolve }

        [SerializeField] private Sprite standing;
        [SerializeField] private Sprite gathering;
        [SerializeField] private Sprite slam;
        [SerializeField] private Sprite wave;
        [SerializeField] private Sprite exhausted;
        [SerializeField] private Sprite ripple;
        [SerializeField] private SpriteRenderer weakPointMarker;
        [SerializeField] private SpriteRenderer impact;

        internal const float DissolveDuration = 0.75f;
        private const float ImpactDuration = 0.34f;
        private const float WaveGestureDuration = 0.45f;

        private SpriteRenderer body;
        private Vector3 restPosition;
        private Vector3 restScale;
        private Pose pose;
        private float elapsed;
        private float impactElapsed;

        private void Awake()
        {
            body = GetComponent<SpriteRenderer>();
            restPosition = transform.localPosition;
            restScale = transform.localScale;
            Hide();
        }

        internal void Show(Pose next)
        {
            pose = next;
            elapsed = 0f;
            transform.localPosition = restPosition;
            transform.localScale = restScale;
            body.color = Color.white;
            body.sprite = next switch
            {
                Pose.Gathering => gathering,
                Pose.Slam => slam,
                Pose.Wave => wave,
                Pose.Exhausted => exhausted,
                Pose.Dissolve => ripple,
                _ => standing
            };
            body.enabled = true;
            weakPointMarker.enabled = next == Pose.Exhausted;
        }

        internal void StrikeWater(Vector2 groundPosition)
        {
            impactElapsed = 0f;
            impact.transform.position = new Vector3(groundPosition.x, groundPosition.y, 0f);
            impact.transform.localScale = new Vector3(0.8f, 0.55f, 1f);
            impact.color = Color.white;
            impact.enabled = true;
        }

        internal void Hide()
        {
            if (body) body.enabled = false;
            weakPointMarker.enabled = false;
            impact.enabled = false;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (body.enabled)
            {
                elapsed += deltaTime;
                UpdateBody();
            }
            if (impact.enabled) UpdateImpact(deltaTime);
        }

        private void UpdateBody()
        {
            switch (pose)
            {
                case Pose.Standing:
                    transform.localPosition = restPosition + Vector3.up * (Mathf.Sin(elapsed * 4f) * 0.07f);
                    break;
                case Pose.Gathering:
                    transform.localScale = Vector3.Scale(restScale, new Vector3(1f, 1f + Mathf.Min(elapsed, 1f) * 0.055f, 1f));
                    break;
                case Pose.Wave when elapsed >= WaveGestureDuration:
                    Show(Pose.Standing);
                    break;
                case Pose.Dissolve:
                    float progress = Mathf.Clamp01(elapsed / DissolveDuration);
                    transform.localScale = Vector3.Scale(restScale, new Vector3(1f + progress * 0.24f, 1f, 1f));
                    body.color = new Color(1f, 1f, 1f, 1f - progress);
                    break;
            }
        }

        private void UpdateImpact(float deltaTime)
        {
            impactElapsed += deltaTime;
            if (impactElapsed >= ImpactDuration)
            {
                impact.enabled = false;
                return;
            }

            float rise = Mathf.Clamp01(impactElapsed / 0.09f);
            float fade = Mathf.InverseLerp(0.1f, ImpactDuration, impactElapsed);
            impact.transform.localScale = new Vector3(Mathf.Lerp(0.8f, 1f, rise), Mathf.Lerp(0.55f, 1f, rise), 1f);
            impact.color = new Color(1f, 1f, 1f, 1f - fade);
        }
    }
}
