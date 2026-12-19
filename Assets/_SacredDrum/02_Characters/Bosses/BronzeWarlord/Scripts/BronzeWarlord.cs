using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class BronzeWarlord : MonoBehaviour
    {
        // Numbers match the source GIFs. Frame zero is the first pose.
        internal enum Move { Chop = 6, Sweep = 7, Combo = 8, Pulse = 10, Twin = 12,
            Slam = 13, Fire = 14, Tide = 16, Birds = 17, Quake = 20 }
        private static readonly int[] Frames = { 0,12,12,12,9,12,12,12,16,12,12,12,12,12,12,12,12,12,9,12,16,16 };
        private static readonly Move[] Close = { Move.Chop, Move.Sweep, Move.Slam, Move.Combo };
        private static readonly Move[] Far = { Move.Pulse, Move.Twin, Move.Tide, Move.Birds, Move.Fire, Move.Quake };
        internal const float DeathDuration = 16 * .13f;
        [SerializeField] private Texture2D atlas;
        [SerializeField] private SpriteRenderer marker;
        [SerializeField] private Sprite vortex, bird, tide, fire, mark;
        [SerializeField] private AudioClip swing, drum;
        private readonly Sprite[][] clips = new Sprite[22][];
        private readonly SpriteRenderer[] shots = new SpriteRenderer[5];
        private readonly Vector2[] paths = new Vector2[5];
        private readonly float[] lengths = new float[5];
        private readonly LineRenderer[] guides = new LineRenderer[5];
        private SpriteRenderer art;
        private AudioSource sound;
        private Vector2 home, aim, previousFeet;
        private Rect bounds;
        private float elapsed, stride, recoil;
        private Vector2 recoilOrigin, recoilDirection;
        private int meleeIndex, castIndex, contactMask;
        private Move move;
        private bool moving, released;
        private Vector2 Origin => transform.position;
        private static readonly Color Warning = new(1,.36f,.12f,.62f);
        private static readonly Color Impact = new(1,.87f,.36f,.94f);
        internal string ActionName => moving ? "Áp sát" : move switch
        {
            Move.Chop => "Bổ rìu", Move.Sweep => "Quét ngang", Move.Combo => "Liên trảm",
            Move.Pulse => "Sóng trống", Move.Twin => "Song lốc", Move.Slam => "Chấn địa",
            Move.Fire => "Hỏa trận", Move.Tide => "Thủy triều", Move.Birds => "Chim Lạc",
            _ => "Địa chấn kép"
        };

        private void Awake()
        {
            home = Origin;
            art = GetComponent<SpriteRenderer>();
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            int index = 0;
            for (int i = 1; i < clips.Length; i++)
            {
                clips[i] = new Sprite[Frames[i]];
                for (int j = 0; j < Frames[i]; j++, index++)
                {
                    var rect = new Rect(index % 16 * 192, atlas.height - (index / 16 + 1) * 192, 192, 192);
                    clips[i][j] = Sprite.Create(atlas, rect, new Vector2(.5f, 61f / 192), 31, 0, SpriteMeshType.FullRect);
                }
            }
            for (int i = 0; i < shots.Length; i++)
            {
                var fx = new GameObject("Vệt chiêu " + i);
                fx.transform.SetParent(transform, false);
                var line = guides[i] = fx.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.sharedMaterial = art.sharedMaterial;
                line.sortingOrder = 65;
                line.numCapVertices = 4;
                var projectile = new GameObject("Linh lực").AddComponent<SpriteRenderer>();
                projectile.transform.SetParent(fx.transform, false);
                projectile.sharedMaterial = art.sharedMaterial;
                projectile.sortingOrder = 110;
                shots[i] = projectile;
            }
            Hide();
        }

        private void OnDestroy()
        {
            foreach (var clip in clips)
                if (clip != null) foreach (var frame in clip) Destroy(frame);
        }

        internal void Hide()
        {
            if (!art) return;
            Clear();
            art.enabled = false;
            transform.position = home;
            meleeIndex = castIndex = 0;
        }

        internal void Clear()
        {
            if (marker) marker.enabled = false;
            foreach (var shot in shots) if (shot) shot.enabled = false;
            foreach (var guide in guides) if (guide) guide.enabled = false;
            art.color = Color.white;
            if (recoil > 0) transform.position = recoilOrigin;
            recoil = 0;
        }

        private static float Step(int clip) => clip switch
        {
            4 or 20 => .12f, 10 or 12 or 13 or 14 or 16 or 17 => .11f, 21 => .13f, _ => .1f
        };

        private void Play(int clip, float time, bool loop = false)
        {
            int frame = Mathf.Max(0, Mathf.FloorToInt(time / Step(clip)));
            art.sprite = clips[clip][loop ? frame % Frames[clip] : Mathf.Min(frame, Frames[clip]-1)];
            art.enabled = true;
        }

        internal void Idle(float time, bool vulnerable)
        {
            marker.enabled = vulnerable;
            if (recoil > 0)
            {
                recoil = Mathf.Max(0, recoil - Time.deltaTime);
                float t = Mathf.Clamp01((.6f - recoil) / .26f);
                transform.position = recoilOrigin + recoilDirection * (.22f * 4 * t * (1 - t));
                Play(18, .6f - recoil);
            }
            else Play(4, time, true);
        }

        internal void Flinch(Vector2 attacker)
        {
            if (recoil <= 0) recoilOrigin = Origin;
            recoilDirection = (recoilOrigin - attacker).normalized;
            recoil = .6f;
        }
        internal void Fall(float time) => Play(21, time);

        internal void Pursue()
        {
            Clear();
            moving = true;
            elapsed = 0;
        }

        private void Approach(Vector2 feet, Rect arena)
        {
            bounds = arena;
            Vector2 goal = feet + Vector2.up * 1.94f;
            goal.x = Mathf.Clamp(goal.x, arena.xMin + 1.65f, arena.xMax - 1.65f);
            goal.y = Mathf.Clamp(goal.y, arena.yMin + 1.45f, arena.yMax - 1.3f);
            Vector2 delta = goal - Origin;
            if (delta.magnitude > .16f && elapsed < 1.15f)
            {
                transform.position = Vector2.MoveTowards(Origin, goal, 3.55f * Time.deltaTime);
                stride += Time.deltaTime;
                int walk = delta.y > Mathf.Abs(delta.x)*1.6f ? 1 :
                    delta.y > Mathf.Abs(delta.x)*.45f ? (delta.x > 0 ? 11 : 5) :
                    Mathf.Abs(delta.x) > Mathf.Abs(delta.y)*1.5f ? (delta.x > 0 ? 2 : 9) :
                    Mathf.Abs(delta.x) < .3f ? 3 : delta.x > 0 ? 15 : 19;
                Play(walk, stride, true);
                return;
            }
            Vector2 offset = feet - Origin;
            bool close = offset.magnitude <= 2.15f && Vector2.Dot(offset.normalized, Vector2.down) > .78f;
            Begin(close && meleeIndex <= castIndex ? Close[meleeIndex++ % Close.Length] : Far[castIndex++ % Far.Length], feet);
        }

        internal void Begin(Move next, Vector2 feet)
        {
            Clear();
            move = next;
            moving = released = false;
            contactMask = 0;
            elapsed = -.38f;
            previousFeet = feet;
            aim = (feet - Origin).normalized;
            if (aim == Vector2.zero) aim = Vector2.down;
            CombatFeedback.Warning();
            Play((int)move, 0);
            PreparePaths(feet);
        }

        private float Release => move switch
        {
            Move.Chop => .7f, Move.Sweep => .4f, Move.Combo => .2f, Move.Slam => .66f,
            Move.Pulse => .44f, Move.Quake => .48f, _ => .55f
        };

        internal bool Tick(PlayerController player, Collider2D feetCollider, Rect arena, PlayerHealthAndScore stats)
        {
            Vector2 feet = feetCollider.bounds.center;
            player.KeepDistance(transform, 1.85f, .09f);
            elapsed += Time.deltaTime;
            if (moving) { Approach(feet, arena); return false; }
            float time = elapsed - Release;
            float last = time - Time.deltaTime;
            if (time >= 0 && !released)
            {
                released = true;
                sound.PlayOneShot(IsAxe ? swing : drum, .65f);
            }
            int clip = (int)move;
            // Hold the two recovery poses so consecutive contacts outlast normal hit immunity.
            float pose = elapsed;
            if (move == Move.Combo)
                pose -= Mathf.Clamp(elapsed - .45f, 0, .55f) + Mathf.Clamp(elapsed - 1.5f, 0, .25f);
            float duration = Frames[clip] * Step(clip);
            if (pose < duration) Play(clip, pose);
            else Play(4, elapsed - duration, true);
            float radius = feetCollider.bounds.extents.x;
            if (IsAxe) Axe(feet, radius, stats, time, last);
            else if (move is Move.Pulse or Move.Quake) Rings(player, feet, radius, stats, time, last);
            else Projectiles(feet, radius, stats, time, last);
            if (stats.currentHP <= 0) { Hide(); return false; }
            previousFeet = feet;
            float tail = IsAxe ? 0 : move == Move.Quake ? 2.86f : move == Move.Fire ? 1f : 1.85f;
            if (pose < duration || time < tail) return false;
            Clear();
            return true;
        }

        private bool IsAxe => move is Move.Chop or Move.Sweep or Move.Combo or Move.Slam;

        private void Hit(PlayerHealthAndScore stats, int beat, int damage, Vector2 direction)
        {
            if ((contactMask & (1 << beat)) != 0) return;
            contactMask |= 1 << beat;
            float before = stats.PreciseHP;
            stats.TakeDamage(damage, water: move == Move.Tide);
            if (stats.currentHP <= 0 || stats.PreciseHP >= before) return;
            bool launch = damage >= 50 || move == Move.Twin;
            stats.GetComponent<PlayerController>().ReactToBoss(direction.sqrMagnitude > .001f ? direction : aim,
                launch ? .56f : .22f, launch, move == Move.Twin);
        }

        private static Vector2 Rotate(Vector2 v, float degrees) => Quaternion.Euler(0, 0, degrees) * v;

        private void Line(int index, int count, float width, Color color)
        {
            var line = guides[index];
            line.enabled = true;
            line.positionCount = count;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
        }

        private void ArcAt(Vector2 center, int index, float radius, Color tint)
        {
            Line(index, 33, .07f, tint);
            for (int j = 0; j <= 32; j++)
                guides[index].SetPosition(j, center + Rotate(Vector2.up, j * 360f / 32) * radius);
        }

        private void Arc(int index, Vector2 axis, float start, float end, float distance, float width, Color color)
        {
            const int steps = 48;
            Line(index, steps + 1, width, color);
            for (int i = 0; i <= steps; i++)
                guides[index].SetPosition(i, Origin + Rotate(axis, Mathf.Lerp(start, end, i / (float)steps)) * distance);
        }

        private void Axe(Vector2 feet, float radius, PlayerHealthAndScore stats, float time, float last)
        {
            if (move is Move.Sweep or Move.Combo)
            {
                Sweep(feet, radius, stats, 0, time, last);
                if (move == Move.Sweep) return;
                Sweep(feet, radius, stats, 1, time - .95f, last - .95f);
                time -= 1.9f;
                last -= 1.9f;
                if (time < -.33f) return;
            }
            float reach = move == Move.Slam ? 1.18f : .84f;
            Vector2 center = Origin + Vector2.down * 1.38f;
            var disk = shots[2];
            disk.enabled = time <= .19f;
            disk.sprite = mark;
            disk.transform.rotation = Quaternion.identity;
            disk.transform.position = center;
            disk.transform.localScale = Vector3.one * (2 * reach / mark.bounds.size.x);
            disk.color = time < 0 ? Warning : Impact;
            if (time >= 0 && last < .14f && Vector2.Distance(feet, center) <= reach + radius)
                Hit(stats, 2, 50, feet - Origin);
        }

        private void Sweep(Vector2 feet, float radius, PlayerHealthAndScore stats, int beat, float time, float last)
        {
            float duration = move == Move.Combo ? .21f : .34f;
            guides[beat].enabled = false;
            if (time < (beat == 0 ? -.8f : -.18f) || last >= duration) return;
            float sign = beat == 0 ? 1 : -1;
            float a = sign * Mathf.Lerp(-74, 74, last / duration);
            float b = sign * Mathf.Lerp(-74, 74, time / duration);
            if (time < 0)
            {
                Arc(beat, Vector2.down, -74, 74, 1.47f, 1.05f, new Color(1,.32f,.09f,.33f));
                return;
            }
            Arc(beat, Vector2.down, a - sign * 9, b + sign * 9, 1.47f, 1.05f, Impact);
            Vector2 offset = feet - Origin;
            float angle = Vector2.SignedAngle(Vector2.down, offset);
            float closest = Mathf.Clamp(angle, Mathf.Min(a,b)-9, Mathf.Max(a,b)+9);
            if (Vector2.Distance(offset, Rotate(Vector2.down, closest) * 1.47f) <= .525f + radius)
                Hit(stats, beat, 36, offset.normalized + Vector2.right * sign);
        }

        private void Rings(PlayerController player, Vector2 feet, float radius, PlayerHealthAndScore stats, float time, float last)
        {
            for (int i = 0; i < (move == Move.Quake ? 2 : 1); i++)
            {
                float t = time - i * 1.06f;
                guides[i].enabled = false;
                if (t < -.85f || t > 1.74f) continue;
                float r = .65f + 6.8f * Mathf.Max(0, t);
                Arc(i, Vector2.down, 0, 360, r, .36f, t < 0 ? Warning : i == 0 ? Impact : Color.magenta);
                if (t < 0 || player.IsAirborne) continue;
                float before = Vector2.Distance(previousFeet, Origin) - (.65f + 6.8f * Mathf.Max(0, last - i * 1.06f));
                float now = Vector2.Distance(feet, Origin) - r;
                if (Mathf.Min(now,before) <= radius + .18f && Mathf.Max(now,before) >= -radius - .18f)
                    Hit(stats, i, move == Move.Quake ? 50 : 36, feet - Origin);
            }
        }

        private int Count => move == Move.Fire ? 5 : move == Move.Twin ? 2 : 3;

        private void PreparePaths(Vector2 target)
        {
            if (IsAxe || move is Move.Pulse or Move.Quake) return;
            for (int i = 0; i < Count; i++)
            {
                if (move == Move.Fire)
                {
                    paths[i] = i == 0 ? target : target + Rotate(Vector2.up, 90 * i) * 2.65f;
                    continue;
                }
                paths[i] = Rotate(aim, (i - (Count - 1) * .5f) * (move == Move.Twin ? 26 : 21));
                lengths[i] = 14;
                foreach (var hit in Physics2D.RaycastAll(Origin, paths[i], lengths[i]))
                {
                    if (hit.collider.isTrigger || hit.collider.GetComponentInParent<PlayerController>() ||
                        hit.collider.GetComponentInParent<EnemyHealth>()) continue;
                    lengths[i] = hit.distance;
                    break;
                }
            }
        }

        private void Projectiles(Vector2 feet, float radius, PlayerHealthAndScore stats, float time, float last)
        {
            bool inferno = move == Move.Fire;
            float size = move switch { Move.Fire => .88f, Move.Twin => .64f, Move.Birds => .37f, _ => .5f };
            float speed = move == Move.Birds ? 10f : 8f;
            for (int i = 0; i < Count; i++)
            {
                Vector2 dir = paths[i];
                var shot = shots[i];
                if (inferno && i > 0 && !bounds.Contains(dir)) continue;
                guides[i].enabled = false;
                if (!inferno && time < 0)
                {
                    Line(i, 2, .105f, move == Move.Tide ? Color.cyan : Warning);
                    guides[i].SetPosition(0, Origin);
                    guides[i].SetPosition(1, Origin + dir * lengths[i]);
                    continue;
                }
                float end = inferno ? .68f : lengths[i] / speed;
                shot.enabled = time <= end;
                if (last > end) continue;
                shot.sprite = move switch { Move.Birds => bird, Move.Tide => tide, Move.Twin => vortex, _ => time < 0 ? mark : fire };
                shot.color = time < 0 ? Warning : Color.white;
                shot.transform.localScale = Vector3.one * (2 * size / shot.sprite.bounds.size.x);
                shot.transform.right = inferno || move == Move.Twin ? Vector2.right : dir;
                Vector2 point = inferno ? dir : Origin + dir * (speed * Mathf.Min(time, end));
                // Anchor the fire at its footprint; the flame above it is decorative.
                shot.transform.position = inferno && time >= 0 ? point + Vector2.up * (.95f * size) : point;
                if (inferno && time >= 0 && shot.enabled)
                    ArcAt(point, i, size, Impact);
                if (time < 0) continue;
                Vector2 old = inferno ? dir : Origin + dir * (speed * Mathf.Max(0, last));
                // Sweep in relative space, so a fast projectile cannot skip over moving feet.
                Vector2 start = old - previousFeet;
                Vector2 delta = point - feet - start;
                float t = Mathf.Clamp01(-Vector2.Dot(start, delta) / Mathf.Max(.000001f, delta.sqrMagnitude));
                if ((start + delta * t).magnitude <= size + radius) Hit(stats, 0, inferno ? 50 : 36, inferno ? feet - point : dir);
            }
        }
    }
}
