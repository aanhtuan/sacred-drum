using System;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(EnemyHealth), typeof(SpriteRenderer))]
    public sealed partial class AshRatKeykeeper : MonoBehaviour
    {
        public const int BossMaxHealth = 500;
        public const int BossArmor = 6;
        private const int QuickDamage = 28;
        private const int HeavyDamage = 38;
        private enum Move { Tail, Pounce, Spit, Claws, Slam, Roar, Call, Burrow }

        [Serializable]
        private sealed class MoveFrames
        {
            public Sprite[] frames;
            [Min(.02f)] public float frameSeconds = .1f;
            public float Duration => frames.Length * frameSeconds;
        }

        [SerializeField] private LevelKey key;
        [SerializeField] private MoveFrames idle;
        [SerializeField] private MoveFrames hitReaction;
        [SerializeField] private MoveFrames[] attacks;
        [SerializeField] private MoveFrames defeat;
        [SerializeField] private FieldForager summonedRat;
        private static readonly Vector2[] SummonOffsets = { new(-1.45f, -.75f), new(1.45f, -.75f) };
        private readonly FieldForager[] minions = new FieldForager[2];
        private Rigidbody2D body;
        private SpriteRenderer sprite;
        private Sprite[] stride;
        private Vector2 lastFootPosition;
        private float stridePhase;
        private bool walking;
        private EnemyHealth health;
        private PlayerHealth player;
        private LineRenderer telegraph;
        private Vector2 home, aim, strikeCenter;
        private float startedAt, readyAt, defeatedAt, reactionAt = float.NegativeInfinity;
        private int turn, nextStrike;
        private bool activeAttack;
        private Move move;
        public string MoveLabel => activeAttack ? move switch
        {
            Move.Tail => "Quét đuôi", Move.Pounce => "Vồ cắn", Move.Spit => "Phun độc",
            Move.Claws => "Vuốt kép", Move.Slam => "Dậm đất", Move.Roar => "Gầm cuồng nộ",
            Move.Call => "Gọi chuột con", Move.Burrow => "Phục kích", _ => "",
        } : "";
        public bool Engaged { get; private set; }
        public bool IsInCombat => Engaged && health && !health.IsDead;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            sprite = GetComponent<SpriteRenderer>();
            health = GetComponent<EnemyHealth>();
            health.Died += Defeat;
            health.Damaged += ReactToHit;
            home = body.position;
            lastFootPosition = home;
            stride = Resources.LoadAll<Sprite>("FieldArt/AshRatStride");
            Array.Sort(stride, (a, b) => string.CompareOrdinal(a.name, b.name));
        }

        private void Start()
        {
            player = FindAnyObjectByType<PlayerHealth>();
            if (player) player.Died += ResetAfterPlayerDefeat;
            key.HideUntilDefeat(home);
            PrepareCircuit();
            telegraph = CreateTelegraph();
        }

        private void OnDestroy()
        {
            if (health)
            {
                health.Died -= Defeat;
                health.Damaged -= ReactToHit;
            }
            if (player) player.Died -= ResetAfterPlayerDefeat;
        }

        private void FixedUpdate()
        {
            SampleFootsteps();
            if (health.IsDead || !player || player.IsDead || !Level1Manager.CanPlay)
            {
                Engaged = false;
                return;
            }
            Vector2 target = player.transform.position;
            Vector2 delta = target - body.position;
            TrackPlayer(target, delta);

            if (!activeAttack && health.ApplyRecoil()) return;
            if (health.IsStaggered)
            {
                activeAttack = false;
                telegraph.enabled = false;
                body.linearVelocity = Vector2.zero;
                readyAt = Time.time + .2f;
                return;
            }

            if (activeAttack)
            {
                AdvanceAttack();
                return;
            }

            if (Mathf.Abs(delta.x) > .1f && Engaged) sprite.flipX = delta.x > 0f;
            if (OnPatrol)
            {
                if (!Engaged || delta.sqrMagnitude > 2.05f * 2.05f)
                {
                    FollowCircuit();
                    return;
                }
                body.linearVelocity = Vector2.zero;
                if (Time.time >= readyAt) BeginAttack(target, delta.normalized);
                return;
            }
            Vector2 stepHome = home - body.position;
            body.linearVelocity = !Engaged && stepHome.sqrMagnitude > .02f
                ? Vector2.ClampMagnitude(stepHome * 4f, 2f) : Vector2.zero;
            if (!Engaged || Time.time < readyAt) return;
            BeginAttack(target, delta.normalized);
        }

        private void SampleFootsteps()
        {
            Vector2 travel = body.position - lastFootPosition;
            lastFootPosition = body.position;
            float distance = travel.magnitude;
            // Ignore wall jitter, teleports and attack displacement.
            walking = !activeAttack && !health.IsStaggered && distance > .002f
                && distance < 5f * Time.fixedDeltaTime && body.linearVelocity.sqrMagnitude > .01f;
            if (!walking) return;

            // Each planted forepaw travels about 64 pixels over half a cycle.
            float cycleLength = 128f * Mathf.Abs(transform.lossyScale.x) / 118f;
            stridePhase = Mathf.Repeat(stridePhase + distance / cycleLength, 1f);
            if (Mathf.Abs(travel.x) > .005f) sprite.flipX = travel.x > 0;
        }

        private void Update()
        {
            if (health.IsDead)
            {
                SetFrame(defeat, Time.time - defeatedAt);
                return;
            }

            if (activeAttack) SetFrame(attacks[(int)move], Time.time - startedAt);
            else if (Time.time - reactionAt < hitReaction.Duration) SetFrame(hitReaction, Time.time - reactionAt);
            else if (walking && stride.Length > 0)
                sprite.sprite = stride[Mathf.Min((int)(stridePhase * stride.Length), stride.Length - 1)];
            else SetFrame(idle, Mathf.Repeat(Time.time, idle.Duration));
        }

        private void ReactToHit()
        {
            if (!activeAttack) reactionAt = Time.time;
        }

        private void BeginAttack(Vector2 target, Vector2 direction)
        {
            bool enraged = health.HealthRemaining * 2 <= health.MaxHealth;
            if (enraged && turn < (int)Move.Roar) turn = (int)Move.Roar;
            int patternLength = enraged ? attacks.Length : (int)Move.Roar;
            if (turn >= patternLength) turn = enraged ? (int)Move.Slam : 0;
            move = (Move)turn++;
            aim = direction == Vector2.zero ? Vector2.down : direction;
            strikeCenter = move switch
            {
                Move.Pounce => body.position + Vector2.ClampMagnitude(target - body.position, 2.8f),
                Move.Spit => body.position + Vector2.ClampMagnitude(target - body.position, 4.5f),
                Move.Burrow => body.position + Vector2.ClampMagnitude(target - body.position, 3.4f),
                Move.Claws => body.position + aim * 1.05f,
                _ => body.position,
            };
            body.linearVelocity = Vector2.zero;
            activeAttack = true;
            startedAt = Time.time;
            nextStrike = 0;
            CombatFeedback.Warning();
            DrawTelegraph();
        }

        private void AdvanceAttack()
        {
            var frames = attacks[(int)move];
            float elapsed = Time.time - startedAt;
            int hitFrame = move switch
            {
                Move.Tail => 6, Move.Pounce => 6, Move.Spit => 8, Move.Claws => 4,
                Move.Slam => 8, Move.Roar => 6, Move.Call => 8, Move.Burrow => 10, _ => 4,
            };
            if (nextStrike == 0 && elapsed >= hitFrame * frames.frameSeconds)
            {
                nextStrike++;
                if (move == Move.Call) Summon();
                else Strike();
                if (move != Move.Claws) telegraph.enabled = false;
            }
            if (move == Move.Claws && nextStrike == 1 && elapsed >= 10 * frames.frameSeconds)
            {
                nextStrike++;
                Strike();
                telegraph.enabled = false;
            }
            if (elapsed < frames.Duration) return;
            activeAttack = false;
            readyAt = Time.time + .68f;
        }

        private float Radius => move switch
        {
            Move.Tail => 2.15f, Move.Slam => 2.35f, Move.Roar => 3f, Move.Claws => 1.22f,
            Move.Spit => 1.12f, _ => 1.25f,
        };

        private void DrawTelegraph()
        {
            telegraph.enabled = move != Move.Call;
            telegraph.startColor = telegraph.endColor = move == Move.Spit
                ? new Color(.71f, .98f, .32f, .82f) : new Color(1f, .44f, .22f, .82f);
            for (int i = 0; i < telegraph.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / telegraph.positionCount;
                telegraph.SetPosition(i, strikeCenter + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Radius);
            }
        }

        private void Strike()
        {
            if (move is Move.Pounce or Move.Burrow)
            {
                Vector2 step = strikeCenter - body.position;
                // Stop short of the locked target; the strike area still uses the telegraphed center.
                const float clearance = 1.24f;
                if (step.sqrMagnitude > clearance * clearance)
                {
                    float distance = step.magnitude - clearance;
                    var filter = new ContactFilter2D().NoFilter();
                    filter.useTriggers = false;
                    var hits = new RaycastHit2D[8];
                    int count = body.Cast(step.normalized, filter, hits, distance);
                    for (int i = 0; i < count; i++) distance = Mathf.Min(distance, Mathf.Max(0, hits[i].distance - .05f));
                    body.MovePosition(body.position + step.normalized * distance);
                }
            }

            Vector2 target = player.transform.position;
            if (!SafeZone.Contains(target) && (!stealth || !stealth.IsHidden) &&
                (target - strikeCenter).sqrMagnitude <= Radius * Radius &&
                CombatSight.IsClear(body.position, target, gameObject, player.gameObject))
            {
                float before = player.HealthRemaining;
                bool heavy = move is not (Move.Claws or Move.Spit);
                player.TakeDamage(heavy ? HeavyDamage : QuickDamage);
                if (!player.IsDead && player.HealthRemaining < before)
                {
                    Vector2 direction = target - body.position;
                    player.GetComponent<PlayerController>().ReactToBoss(direction.sqrMagnitude > .01f ? direction : aim,
                        heavy ? .52f : .22f, heavy);
                    if (move == Move.Spit) player.GetComponent<FieldInventory>()?.Poison();
                }
            }
            HitEffect.Create(strikeCenter, move == Move.Spit ? new Color(.63f, .88f, .27f) : new Color(1f, .56f, .24f), false);
        }

        private void Summon()
        {
            for (int i = 0; i < minions.Length; i++)
            {
                if (minions[i]) continue;
                Vector2 point = body.position + SummonOffsets[i];
                if (SafeZone.Contains(point)) continue;
                if (!CombatSight.IsClear(body.position, point, gameObject, gameObject)) continue;
                minions[i] = Instantiate(summonedRat, point, Quaternion.identity);
            }
        }

        private void Defeat()
        {
            defeatedAt = Time.time;
            Engaged = activeAttack = false;
            telegraph.enabled = false;
            ClearMinions();
            // A doorway can close at the next shift, leaving an uncollected key inside the wall.
            key.transform.position = OnPatrol ? cycle.KeyDropPoint(body.position) : home;
            OnPatrol = false;
            key.Drop();
            FieldLoot.DropPair(player.GetComponent<FieldInventory>(), key.transform.position);
            player.GetComponent<FieldInventory>()?.ReceiveLoot(0, FieldItem.RatFang);
            Level1Manager.Instance?.ShowMessage("Chuột Tro đã gục.");
        }

        private void ResetAfterPlayerDefeat(Vector3 _)
        {
            if (health.IsDead) return;
            activeAttack = Engaged = false;
            telegraph.enabled = false;
            readyAt = Time.time + .8f;
            reactionAt = float.NegativeInfinity;
            turn = 0;
            ClearMinions();
            RestInDen();
            health.ResetForRetry(home);
        }

        private void ClearMinions()
        {
            foreach (var rat in minions) if (rat) Destroy(rat.gameObject);
        }

        private void SetFrame(MoveFrames clip, float elapsed)
        {
            int index = Mathf.Clamp(Mathf.FloorToInt(elapsed / clip.frameSeconds), 0, clip.frames.Length - 1);
            sprite.sprite = clip.frames[index];
        }

        private LineRenderer CreateTelegraph()
        {
            var marker = new GameObject("Attack warning").AddComponent<LineRenderer>();
            marker.transform.SetParent(transform, false);
            marker.enabled = false;
            marker.loop = true;
            marker.positionCount = 40;
            marker.widthMultiplier = .045f;
            marker.sharedMaterial = HitEffect.Material;
            marker.sortingOrder = 111;
            return marker;
        }
    }
}
