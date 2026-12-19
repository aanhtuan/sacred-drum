using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(BoxCollider2D), typeof(AudioSource))]
    public sealed class AnMocBridge : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer westWater, eastWater, houseEcho, treeEcho;
        [SerializeField] private SpriteRenderer ripple;
        [SerializeField] private EnemyHealth keeper;
        [SerializeField] private AudioClip breakSound, chime;
        private BoxCollider2D barrier;
        private AudioSource sound;
        private SpriteRenderer lantern;
        private Vector2 house, tree;
        private bool broken, houseDone, treeDone;
        private float elapsed;

        internal bool Restored => houseDone && treeDone;
        internal bool IsSafe(Vector2 feet) => barrier.OverlapPoint(feet) ||
            (Restored && Vector2.Distance(feet, transform.position) < 5.4f);

        internal void Begin(SpriteRenderer lamp)
        {
            lantern = lamp;
            barrier = GetComponent<BoxCollider2D>();
            sound = GetComponent<AudioSource>();
            house = houseEcho.transform.position;
            tree = treeEcho.transform.position;
            houseDone = treeDone = CampaignRun.Current.reachedVillageBridge;
            barrier.enabled = !Restored;
            lantern.enabled = Restored;
        }

        internal bool Approach(Vector2 feet)
        {
            if (broken || Restored || Vector2.Distance(feet, barrier.ClosestPoint(feet)) > 1.35f) return false;
            broken = true;
            sound.PlayOneShot(breakSound, .55f);
            keeper.gameObject.SetActive(true);
            keeper.SetSpiritHealth(ScarecrowPatrol.FieldMaxHealth);
            keeper.GetComponent<ScarecrowPatrol>().SetRoute(new[] { house, house + Vector2.left });
            return true;
        }

        private void Update()
        {
            if (!broken || Time.deltaTime <= 0) return;
            elapsed += Time.deltaTime;
            float wave = Mathf.Clamp01(elapsed / 1.35f);
            ripple.enabled = wave < 1;
            ripple.transform.localScale = Vector3.one * (.3f + 1.8f * wave);
            ripple.color = new Color(1, 1, 1, 1 - wave);
            Fade(westWater, houseDone);
            Fade(eastWater, treeDone);
            FloatEcho(houseEcho, house, houseDone);
            FloatEcho(treeEcho, tree, treeDone);
            if (Restored && !westWater.enabled && !eastWater.enabled) broken = false;
        }

        private static void Fade(SpriteRenderer water, bool done)
        {
            float opacity = Mathf.MoveTowards(water.color.a, done ? 0 : 1, Time.deltaTime * 1.8f);
            water.color = new Color(1, 1, 1, opacity);
            water.enabled = opacity > 0;
        }

        private void FloatEcho(SpriteRenderer echo, Vector2 target, bool done)
        {
            echo.enabled = !done;
            float t = Mathf.SmoothStep(0, 1, elapsed / 1.7f);
            float lift = 1.4f * Mathf.Sin(t * Mathf.PI) + .16f * Mathf.Sin(elapsed * 4);
            echo.transform.position = Vector2.Lerp(transform.position, target, t) + Vector2.up * lift;
        }

        internal string Recall(Vector2 feet)
        {
            if (!broken || elapsed < 1.7f || Restored) return null;
            if (!houseDone && Vector2.Distance(feet, house) <= 1.8f)
            {
                if (keeper && !keeper.IsDead) return "Bóng Rơm vẫn canh trước hiên nhà…";
                houseDone = true;
            }
            else if (!treeDone && Vector2.Distance(feet, tree) <= 1.8f)
            {
                if (!DrumFragments.HasBoth) return "Bia đá im lìm, còn thiếu mảnh trống.";
                treeDone = true;
            }
            else return null;

            sound.PlayOneShot(chime, .65f);
            barrier.enabled = !Restored;
            lantern.enabled = Restored;
            if (Restored) return "Hai tiếng vọng hòa làm một. Cầu An Mộc đã trở lại.";
            return houseDone ? "Từ gốc đa vang lên một nhịp trống…" : "Ánh đèn còn chờ bên hiên nhà cũ…";
        }
    }
}
