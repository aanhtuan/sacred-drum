using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(DragonFire))]
    public sealed class DragonFireView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer emberTrack;
        [SerializeField] private SpriteRenderer dragonBreath;
        private DragonFire fire;
        private SpriteRenderer nozzle;
        private LineRenderer[] flames;
        private LineRenderer warning;
        private void Start()
        {
            fire = GetComponent<DragonFire>();
            nozzle = GetComponent<SpriteRenderer>();
            if (emberTrack && dragonBreath) return;
            flames = new LineRenderer[3];
            Color[] colors = { new Color(1, .16f, .02f, .85f), new Color(1, .48f, .03f), new Color(1, .94f, .55f) };
            for (int i = 0; i < flames.Length; i++)
            {
                flames[i] = MakeLine("DragonBreath", 16);
                flames[i].widthMultiplier = .95f - i * .26f;
                flames[i].widthCurve = new AnimationCurve(new Keyframe(0, .25f), new Keyframe(.25f, .75f), new Keyframe(.7f, 1), new Keyframe(1, .02f));
                flames[i].startColor = colors[i];
                Color end = colors[i]; end.a = .15f;
                flames[i].endColor = end;
                flames[i].sortingOrder = 120 + i;
            }
            warning = MakeLine("HeatWarning", 2);
            warning.startWidth = warning.endWidth = .05f;
            warning.SetPosition(0, fire.direction * .5f);
            warning.SetPosition(1, fire.direction * (fire.length + .5f));
        }
        private LineRenderer MakeLine(string name, int count)
        {
            var child = new GameObject(name);
            child.transform.SetParent(transform, false);
            var line = child.AddComponent<LineRenderer>();
            line.sharedMaterial = HitEffect.Material;
            line.useWorldSpace = false;
            line.positionCount = count;
            line.sortingOrder = 115;
            return line;
        }
        private void Update()
        {
            if (emberTrack && dragonBreath)
            {
                emberTrack.enabled = fire.IsWarning;
                dragonBreath.enabled = fire.IsFiring;
                if (fire.IsFiring)
                {
                    float shimmer = Mathf.Sin(Time.time * 26f);
                    dragonBreath.color = new Color(1f, 1f, 1f, .93f + shimmer * .07f);
                    dragonBreath.flipY = Mathf.FloorToInt(Time.time * 12f) % 2 == 0;
                }
                return;
            }
            if (flames == null) return;
            Vector2 side = new Vector2(-fire.direction.y, fire.direction.x);
            for (int n = 0; n < flames.Length; n++)
            {
                var line = flames[n];
                line.enabled = fire.IsFiring;
                if (!fire.IsFiring) continue;
                for (int i = 0; i < 16; i++)
                {
                    float t = i / 15f;
                    float wobble = Mathf.Sin(Time.time * 27 - i * 1.8f + n) * .12f * t;
                    line.SetPosition(i, fire.direction * (.5f + t * fire.length * (1 - n * .06f)) + side * wobble);
                }
            }
            warning.enabled = fire.IsWarning;
            warning.startColor = warning.endColor = new Color(1, .45f, .1f, .45f + Mathf.Sin(Time.time * 24) * .35f);
            if (nozzle != null) nozzle.color = fire.IsWarning ? Color.Lerp(Color.white, new Color(1, .3f, .1f), .5f + Mathf.Sin(Time.time * 24) * .5f) : Color.white;
        }
    }
}
