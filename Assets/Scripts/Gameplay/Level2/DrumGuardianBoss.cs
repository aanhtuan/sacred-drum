using System;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(EnemyHealth), typeof(SpriteRenderer), typeof(Rigidbody2D))]
    public sealed class DrumGuardianBoss : MonoBehaviour
    {
        public const int BossMaxHealth = 280;
        public const int BossRewardGold = 45;
        private const int QuickDamage = 24;
        private const int HeavyDamage = 34;
        private const float AttackPixelsPerUnit = 142f;
        private const float FootContactPadding = 10f;

        private enum AttackKind { DoublePincer, WaterSlam, SpinSweep, WaterProjectile, Whirlpool }

        private readonly struct ContactPose
        {
            public readonly int Frame;
            public readonly Vector2 Center;
            private readonly Vector2 artRadii;
            public Vector2 Radii => artRadii + Vector2.one * FootContactPadding;

            public ContactPose(int frame, float x, float y, float radiusX, float radiusY)
            {
                Frame = frame;
                Center = new Vector2(x, y);
                artRadii = new Vector2(radiusX, radiusY);
            }

            public Vector2 CenterFacing(bool flipped) => flipped ? new Vector2(-Center.x, Center.y) : Center;

            public bool Contains(Vector2 point, bool flipped)
            {
                Vector2 offset = point - CenterFacing(flipped);
                return (offset / Radii).sqrMagnitude <= 1f;
            }
        }

        // Frame suffixes and pixel footprints measured from the supplied attack sheets, relative to the sprite pivot.
        private static readonly ContactPose[][] ContactPoses =
        {
            new ContactPose[] { new(6, -91, -113, 63, 40), new(12, -10, -113, 59, 40) },
            new ContactPose[] { new(7, -6, -95, 119, 60) },
            new ContactPose[]
            {
                new(4, -95, -78, 50, 67), new(5, 6, -108, 113, 47),
                new(7, 111, -26, 36, 102), new(9, 38, 105, 110, 49),
                new(11, -108, 35, 46, 107)
            },
            new ContactPose[] { new(7, -108, -123, 39, 31), new(11, -108, -123, 39, 31) },
            new ContactPose[] { new(9, -4, -58, 152, 97) }
        };
        private static readonly ContactPose SweepWarning = new(0, 0, -3, 154, 151);

        [Serializable]
        public sealed class FrameSet
        {
            public Sprite[] frames;
            [Min(.03f)] public float frameSeconds = .09f;
            public float Duration => frames != null && frames.Length > 0 ? frames.Length * frameSeconds : .5f;
        }

        [SerializeField] private GiengLangPuzzleUnlock puzzle;
        [SerializeField] private FrameSet idle;
        [SerializeField] private FrameSet waterShield;
        [SerializeField] private FrameSet hitReaction;
        [SerializeField] private FrameSet death;
        [SerializeField] private FrameSet[] walk8; // 0:N, 1:NE, 2:E, 3:SE, 4:S, 5:SW, 6:W, 7:NW
        [SerializeField] private FrameSet[] attacks; // 0:DoublePincer, 1:WaterSlam, 2:SpinSweep, 3:WaterProjectile, 4:Whirlpool
        [SerializeField] private float moveSpeed = 2.0f;
        [SerializeField] private float engageRange = 6.5f;
        [SerializeField] private Collider2D arena;

        private Rigidbody2D body;
        private SpriteRenderer spriteRenderer;
        private EnemyHealth health;
        private PlayerHealthAndScore playerStats;
        private PlayerController player;
        private LineRenderer telegraph, secondTelegraph;
        private Vector2 home, moveDir = Vector2.down;
        private float startedAt, readyAt, defeatedAt, reactionAt = float.NegativeInfinity, shieldNoticeAt;
        private int turn, nextStrike;
        private bool activeAttack, attackFlipped, landedStrike;
        private AttackKind currentAttack;

        public bool IsShielded => puzzle && !puzzle.IsUnlocked;
        public bool IsDefeated => health && health.IsDead;
        public bool Engaged { get; private set; }
        public bool IsInCombat => isActiveAndEnabled && (Engaged || activeAttack) && !IsShielded && !IsDefeated;
        public event Action Defeated;

        public string MoveLabel => activeAttack ? currentAttack switch
        {
            AttackKind.DoublePincer => "Song Càng Đá",
            AttackKind.WaterSlam => "Giáng Hắc Thủy",
            AttackKind.SpinSweep => "Xoay Vỏ Đá",
            AttackKind.WaterProjectile => "Phun Thủy Tiễn",
            AttackKind.Whirlpool => "Xoáy Nước Đen",
            _ => ""
        } : "";

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            health = GetComponent<EnemyHealth>();
            home = body.position;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        private void Start()
        {
            if (!puzzle) puzzle = FindAnyObjectByType<GiengLangPuzzleUnlock>();
            player = FindAnyObjectByType<PlayerController>();
            if (player)
            {
                playerStats = player.GetComponent<PlayerHealthAndScore>();
                if (playerStats) playerStats.Died += ResetAfterPlayerDefeat;
            }
            telegraph = CreateTelegraph("CrabTelegraph");
            secondTelegraph = CreateTelegraph("CrabSecondTelegraph");
        }

        private void OnDestroy()
        {
            if (health)
            {
                health.Damaged -= OnDamaged;
                health.Died -= OnDied;
            }
            if (playerStats) playerStats.Died -= ResetAfterPlayerDefeat;
        }

        private void FixedUpdate()
        {
            if (GameplayFlow.IsFrozen)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }
            if (health.IsDead || !player || (playerStats && playerStats.currentHP <= 0))
            {
                Engaged = false;
                StopAttack();
                body.linearVelocity = Vector2.zero;
                return;
            }

            if (IsShielded)
            {
                Engaged = false;
                StopAttack();
                body.linearVelocity = Vector2.zero;
                if (health.HealthRemaining < health.MaxHealth) health.ResetForRetry(home);
                return;
            }

            Vector2 target = player.transform.position;
            Vector2 delta = target - body.position;
            Engaged = (!arena || arena.OverlapPoint(target)) &&
                delta.sqrMagnitude <= engageRange * engageRange && (target - home).sqrMagnitude <= 8.5f * 8.5f &&
                CombatSight.IsClear(body.position, target, gameObject, player.gameObject);

            if (health.IsStaggered)
            {
                StopAttack();
                body.linearVelocity = Vector2.zero;
                readyAt = Time.time + .25f;
                return;
            }

            if (activeAttack)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            if (!Engaged)
            {
                Vector2 toHome = home - body.position;
                if (toHome.sqrMagnitude > .04f)
                {
                    moveDir = toHome.normalized;
                    body.linearVelocity = Vector2.ClampMagnitude(toHome * 3f, moveSpeed * .85f);
                }
                else body.linearVelocity = Vector2.zero;
                return;
            }

            if (Time.time >= readyAt && TryBeginAttack(target)) return;

            if (Time.time < readyAt && delta.sqrMagnitude < 1.6f * 1.6f)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            // The attack art only faces forward or mirrors horizontally. Step into reach instead of aiming behind it.
            moveDir = delta.normalized;
            body.linearVelocity = moveDir * moveSpeed;
        }

        private void Update()
        {
            if (health.IsDead)
            {
                SetFrame(death, Time.time - defeatedAt, false);
                return;
            }
            if (IsShielded)
            {
                SetFrame(waterShield, Mathf.Repeat(Time.time, waterShield.Duration), true);
                return;
            }
            if (activeAttack)
            {
                if (!GameplayFlow.IsFrozen) AdvanceAttack();
                if (activeAttack || health.IsDead || (playerStats && playerStats.currentHP <= 0)) return;
            }
            if (Time.time - reactionAt < hitReaction.Duration)
            {
                SetFrame(hitReaction, Time.time - reactionAt, false);
                return;
            }
            if (body.linearVelocity.sqrMagnitude > .08f && walk8 != null && walk8.Length == 8)
            {
                var dirSet = walk8[DirectionIndex8(moveDir)];
                SetFrame(dirSet, Mathf.Repeat(Time.time, dirSet.Duration), true);
                return;
            }
            SetFrame(idle, Mathf.Repeat(Time.time, idle.Duration), true);
        }

        private static int DirectionIndex8(Vector2 dir)
        {
            // 0:N, 1:NE, 2:E, 3:SE, 4:S, 5:SW, 6:W, 7:NW
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float clockwiseFromNorth = (90f - angle + 360f) % 360f;
            return Mathf.RoundToInt(clockwiseFromNorth / 45f) % 8;
        }

        private bool TryBeginAttack(Vector2 target)
        {
            Vector2 targetPixels = (Vector2)transform.InverseTransformPoint(target) * AttackPixelsPerUnit;
            for (int i = 0; i < ContactPoses.Length; i++)
            {
                int candidate = (turn + i) % ContactPoses.Length;
                if (attacks == null || candidate >= attacks.Length) continue;
                bool canMirror = (AttackKind)candidate is AttackKind.DoublePincer or AttackKind.WaterProjectile;
                bool flipped = canMirror && targetPixels.x > 0f;
                var frames = attacks[candidate]?.frames;
                if (frames == null) continue;
                foreach (ContactPose contact in ContactPoses[candidate])
                {
                    if (contact.Frame >= frames.Length || !frames[contact.Frame] ||
                        !IsInContact((AttackKind)candidate, contact, targetPixels, flipped)) continue;

                    turn = (candidate + 1) % ContactPoses.Length;
                    BeginAttack((AttackKind)candidate, flipped);
                    return true;
                }
            }
            return false;
        }

        private void BeginAttack(AttackKind attack, bool flipped)
        {
            currentAttack = attack;
            attackFlipped = flipped;
            body.linearVelocity = Vector2.zero;
            activeAttack = true;
            startedAt = Time.time;
            nextStrike = 0;
            landedStrike = false;
            CombatFeedback.Warning();
            UpdateTelegraph();
        }

        private void AdvanceAttack()
        {
            var set = attacks[(int)currentAttack];
            var poses = ContactPoses[(int)currentAttack];
            float elapsed = Time.time - startedAt;
            int frame = Mathf.FloorToInt(elapsed / set.frameSeconds);
            spriteRenderer.flipX = attackFlipped;

            if (nextStrike < poses.Length && frame >= poses[nextStrike].Frame)
            {
                // Display a contact pose even if a slow render frame would have skipped it.
                ContactPose pose = poses[nextStrike++];
                if (pose.Frame < set.frames.Length && set.frames[pose.Frame])
                {
                    spriteRenderer.sprite = set.frames[pose.Frame];
                    ApplyStrike(pose);
                }
                if (activeAttack) UpdateTelegraph();
                return;
            }

            SetFrame(set, elapsed, false);
            if (elapsed < set.Duration) return;
            StopAttack();
            readyAt = Time.time + .85f;
        }

        private void StopAttack()
        {
            activeAttack = false;
            spriteRenderer.flipX = false;
            if (telegraph) telegraph.enabled = false;
            if (secondTelegraph) secondTelegraph.enabled = false;
        }

        private void ApplyStrike(ContactPose pose)
        {
            if (landedStrike || !playerStats) return;

            Vector2 target = player.transform.position;
            Vector2 targetPixels = (Vector2)transform.InverseTransformPoint(target) * AttackPixelsPerUnit;
            if (!IsInContact(currentAttack, pose, targetPixels, attackFlipped) ||
                !CombatSight.IsClear(body.position, target, gameObject, player.gameObject)) return;

            int damage = currentAttack is AttackKind.DoublePincer or AttackKind.WaterProjectile ? QuickDamage : HeavyDamage;
            int before = playerStats.currentHP;
            Vector2 direction = (target - body.position).normalized;
            playerStats.TakeDamage(damage, water: currentAttack is AttackKind.WaterSlam or AttackKind.WaterProjectile or AttackKind.Whirlpool);
            landedStrike = playerStats.currentHP < before;
            if (!landedStrike || playerStats.currentHP <= 0) return;

            bool spin = currentAttack == AttackKind.SpinSweep;
            bool launch = spin || currentAttack is AttackKind.WaterSlam or AttackKind.Whirlpool;
            float stun = spin ? .72f : launch ? .85f : .14f;
            player.ReactToCrab(direction, stun, launch, spin);
            HitEffect.Create(target + Vector2.up * .2f, launch ? Color.cyan : new Color(1f, .68f, .34f), false);
            CombatFeedback.Impact(false);
            GameplayFlow.HitStop(launch ? .065f : .035f);
        }

        private static bool IsInContact(AttackKind attack, ContactPose pose, Vector2 target, bool flipped)
        {
            return pose.Contains(target, flipped) &&
                (attack != AttackKind.SpinSweep || SweepWarning.Contains(target, false));
        }

        private void UpdateTelegraph()
        {
            telegraph.enabled = secondTelegraph.enabled = false;
            var poses = ContactPoses[(int)currentAttack];
            if (nextStrike >= poses.Length || landedStrike) return;

            if (currentAttack == AttackKind.SpinSweep)
            {
                if (nextStrike == 0) DrawTelegraph(telegraph, SweepWarning);
                return;
            }

            DrawTelegraph(telegraph, poses[nextStrike]);
            if (currentAttack == AttackKind.DoublePincer && nextStrike == 0)
                DrawTelegraph(secondTelegraph, poses[1]);
        }

        private void DrawTelegraph(LineRenderer line, ContactPose pose)
        {
            Vector2 center = pose.CenterFacing(attackFlipped);
            for (int i = 0; i < line.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / line.positionCount;
                Vector2 edge = new Vector2(Mathf.Cos(a) * pose.Radii.x, Mathf.Sin(a) * pose.Radii.y);
                line.SetPosition(i, (center + edge) / AttackPixelsPerUnit);
            }
            line.enabled = true;
        }

        private LineRenderer CreateTelegraph(string objectName)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = 28;
            lr.widthMultiplier = .055f;
            lr.startColor = lr.endColor = new Color(.24f, .82f, 1f, .82f);
            lr.sortingOrder = 60;
            lr.sharedMaterial = HitEffect.Material;
            lr.enabled = false;
            return lr;
        }

        internal bool TryBlockHit()
        {
            if (!IsShielded) return false;
            HitEffect.Create(transform.position + Vector3.up * .4f, new Color(.35f, .85f, 1f), false);
            if (Time.time >= shieldNoticeAt)
            {
                shieldNoticeAt = Time.time + 2.5f;
                FindAnyObjectByType<GiengLangAdventure>()?.ShowExternalNotice(
                    "Giáp Hắc Thủy đang bảo vệ Cua Đá! Hãy thu 3 Ấn và mở đủ 3 Bệ Đá để rút cạn nước.", 4f);
            }
            return true;
        }

        private void OnDamaged()
        {
            if (activeAttack && !health.IsStaggered) return;
            if (activeAttack) StopAttack();
            reactionAt = Time.time;
        }

        private void OnDied()
        {
            defeatedAt = Time.time;
            Engaged = false;
            StopAttack();
            var inventory = FindAnyObjectByType<FieldInventory>();
            if (inventory)
            {
                inventory.ReceiveLoot(0, FieldItem.WaterJade);
                FieldLoot.Drop(inventory, body.position, BossRewardGold, FieldItem.CrabShell, FieldForager.DefaultLootSprite);
                FieldLoot.Drop(inventory, body.position + Vector2.right * .65f, 0, FieldItem.WaterCore, FieldForager.DefaultLootSprite);
            }
            FindAnyObjectByType<GiengLangAdventure>()?.ShowExternalNotice(
                "Cua Đá Hắc Thủy đã bị đánh bại! Hãy nhặt Mảnh Trống thứ hai rồi đi cổng Đông sang Đình Làng.", 5f);
            Defeated?.Invoke();
        }

        private void ResetAfterPlayerDefeat()
        {
            if (health.IsDead) return;
            Engaged = false;
            StopAttack();
            readyAt = Time.time + 1f;
            turn = 0;
            health.ResetForRetry(home);
        }

        private void SetFrame(FrameSet set, float elapsed, bool loop)
        {
            if (set == null || set.frames == null || set.frames.Length == 0) return;
            int idx = Mathf.FloorToInt(elapsed / set.frameSeconds);
            idx = loop ? idx % set.frames.Length : Mathf.Clamp(idx, 0, set.frames.Length - 1);
            spriteRenderer.sprite = set.frames[idx];
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !IsInCombat || FieldInventoryView.IsOpen) return;
            float w = Mathf.Min(420f, Screen.width * 0.45f);
            float x = (Screen.width - w) * 0.5f;
            float y = 20f;
            Color prev = GUI.color;
            GUI.color = new Color(.05f, .07f, .1f, .86f);
            GUI.DrawTexture(new Rect(x - 6f, y - 4f, w + 12f, 38f), Texture2D.whiteTexture);
            GUI.color = new Color(.18f, .68f, .92f, 1f);
            float ratio = Mathf.Clamp01(health.HealthRemaining / Mathf.Max(1f, health.MaxHealth));
            GUI.DrawTexture(new Rect(x, y + 18f, w * ratio, 12f), Texture2D.whiteTexture);
            GUI.color = prev;

            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 13, fontStyle = FontStyle.Bold };
            style.normal.textColor = new Color(.94f, .92f, .82f);
            string label = string.IsNullOrEmpty(MoveLabel)
                ? $"Cua Đá Hắc Thủy   ·   {health.CurrentHealth} / {health.MaxHealth}"
                : $"Cua Đá Hắc Thủy   ·   {MoveLabel}   ({health.CurrentHealth} / {health.MaxHealth})";
            GUI.Label(new Rect(x, y - 2f, w, 18f), label, style);
        }
    }
}
