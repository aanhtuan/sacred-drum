using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource), typeof(DinhLangDisplay))]
    public sealed class DinhLangEncounter : MonoBehaviour
    {
        private enum Phase { Outside, Checkpoint, Intro, Windup, Wave, Recovery, Exposed, Dissolving, Defeated, Ending }
        private enum Attack { Slam, Wave }

        private const int MaxHealth = 100;
        private const int AttacksPerCycle = 3;
        private const int HitsToWin = 3;
        private const float SlamRadius = 2.45f;
        private const float WaveWidth = 3.6f;
        private const float WaveSpeed = 8f;
        private const float WaveThickness = 0.9f;
        private const float InteractionRange = 1.6f;
        private const string EndingScene = "Assets/Scenes/Ending.unity";

        [Header("Level 2 and courtyard")]
        [SerializeField] private PlayerController player;
        [SerializeField] private Camera view;
        [SerializeField] private PlayerFollowCamera levelCamera;
        [SerializeField] private Transform trailEntrance;
        [SerializeField] private Transform checkpoint;
        [SerializeField] private Transform encounterEntrance;
        [SerializeField] private GameObject arenaGate;
        [SerializeField] private Rect arena;
        [SerializeField] private Rect courtyardCameraBounds;
        [SerializeField, Min(1f)] private float courtyardZoom = 5.5f;
        [SerializeField] private float sideBridgeY = -4.5f;
        [SerializeField] private EnemyHealth[] guardTemplates;
        [SerializeField] private SpriteRenderer courtyardBackdrop;
        [SerializeField] private Color daylightCourtyard = Color.white;
        [SerializeField] private Color daylightBackground = new(0.23f, 0.20f, 0.23f);

        [Header("Encounter")]
        [SerializeField] private Transform weakPoint;
        [SerializeField] private ThuyAnhVisual bossVisual;
        [SerializeField] private SpriteRenderer circle;
        [SerializeField] private SpriteRenderer lane;
        [SerializeField] private SpriteRenderer wave;
        [SerializeField] private SpriteRenderer foamDirection;
        [SerializeField] private SpriteRenderer puddle;
        [SerializeField] private GameObject fragments;
        [SerializeField] private SpriteRenderer restoredDrum;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private AudioClip staffSound;
        [SerializeField] private AudioClip drumSound;
        [SerializeField] private PedestalQuizUI levelQuiz;
        [SerializeField] private GiengLangPuzzleUnlock levelPuzzle;
        [SerializeField] private bool startInCourtyard;

        private static readonly Color SlamWarning = new(1f, 0.22f, 0.21f, 0.86f);
        private static readonly Color WaveWarning = new(0.32f, 0.73f, 1f, 0.67f);

        private InputAction interactAction;
        private Rigidbody2D body;
        private Collider2D playerCollider;
        private PlayerHealthAndScore playerStats;
        private AudioSource sound;
        private Phase phase;
        private Attack attack;
        private Vector2 target;
        private float remaining;
        private Vector2 waveDirection;
        private Vector2 waveCenter;
        private float waveDistance;
        private float waveTravelLength;
        private Vector2 puddleCenter;
        private float puddleRadius;
        private float puddleUntil;
        private float messageTime;
        private int attacks;
        private int hits;
        private const int SegmentHP = 75;
        private float segmentDamage;
        private int fallbackHealth = MaxHealth;
        private bool waveHit;
        private bool secondWave;
        private bool pendingSecondWave;
        private bool waveFromWest;
        private string message;
        private EnemyHealth[] guards;
        private bool courtyardCleared;
        private bool respawning;

        private Vector2 Feet => playerCollider.bounds.center;
        private bool InCombat => phase is Phase.Intro or Phase.Windup or Phase.Wave or Phase.Recovery or Phase.Exposed;
        private bool CanEnterCourtyard => DrumFragments.HasBoth && (!levelPuzzle || levelPuzzle.IsUnlocked);

        private void Awake()
        {
            body = player.GetComponent<Rigidbody2D>();
            playerCollider = player.GetComponent<Collider2D>();
            playerStats = player.GetComponent<PlayerHealthAndScore>();
            if (playerStats) playerStats.Died += OnPlayerDied;
            sound = GetComponent<AudioSource>();
            interactAction = inputActions.FindAction("Player/Interact", true).Clone();
            ClearAttackVisuals();
        }

        private void Start()
        {
            if (startInCourtyard)
            {
                if (!DrumFragments.HasBoth)
                {
                    DrumFragments.Record(DrumFragmentId.CanhDong);
                    DrumFragments.Record(DrumFragmentId.GiengLang);
                }
                EnterCourtyard();
            }
        }

        private void OnEnable()
        {
            interactAction.Enable();
        }

        private void OnDisable()
        {
            interactAction?.Disable();
            ClearAttackVisuals();
            ClearPuddle();
        }

        private void OnDestroy()
        {
            if (playerStats) playerStats.Died -= OnPlayerDied;
            interactAction?.Dispose();
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f || respawning) return;
            UpdatePuddle();
            if (messageTime > 0f) messageTime -= Time.deltaTime;

            if (interactAction.WasPressedThisFrame()) Interact();

            if (phase == Phase.Wave)
            {
                UpdateWave(Time.deltaTime);
                return;
            }

            if (remaining > 0f)
            {
                remaining -= Time.deltaTime;
                if (remaining <= 0f) Advance();
            }
        }

        private void Interact()
        {
            if ((levelQuiz && levelQuiz.IsOpen) || (playerStats && playerStats.currentHP == 0)) return;
            if (phase == Phase.Outside && IsNear(trailEntrance))
            {
                if (CanEnterCourtyard) EnterCourtyard();
                else Notify(DrumFragments.HasBoth ? "Cần giải đủ ba bệ đá ở giếng." : "Cần mang đủ hai mảnh trống về đình.");
            }
            else if (phase == Phase.Checkpoint && IsNear(encounterEntrance))
            {
                if (GuardsRemaining == 0) StartEncounter();
                else Notify("Dọn lính canh hai bên sân trước khi gặp Thủy Ảnh.");
            }
            else if (phase == Phase.Defeated && IsNear(restoredDrum.transform))
            {
                RestoreDrum();
            }
        }

        private bool IsNear(Transform marker) => marker && Vector2.Distance(Feet, marker.position) <= InteractionRange;

        private void EnterCourtyard()
        {
            messageTime = 0f;
            if (playerStats && playerStats.hpText) playerStats.hpText.enabled = false;
            view.backgroundColor = new Color(0.035f, 0.055f, 0.08f);
            ResetAtCheckpoint(false);
        }

        private void ResetAtCheckpoint(bool respawn = true)
        {
            SetPhase(Phase.Checkpoint);
            fallbackHealth = MaxHealth;
            if (playerStats && respawn) playerStats.RestoreHealth(.45f);
            segmentDamage = 0;
            attacks = 0;
            hits = 0;
            secondWave = pendingSecondWave = false;
            waveFromWest = true;
            arenaGate.SetActive(false);
            player.transform.position = checkpoint.position;
            body.position = checkpoint.position;
            body.linearVelocity = Vector2.zero;
            player.ClearMotion();
            player.SetSpeedMultiplier(1f);
            player.GetComponent<PlayerCombat>()?.ResetAttack();
            Physics2D.SyncTransforms();
            bossVisual.Hide();
            ClearAttackVisuals();
            ClearPuddle();
            FrameCourtyard();
            if (!courtyardCleared) ResetGuards();
        }

        private void StartEncounter()
        {
            courtyardCleared = true;
            messageTime = 0f;
            arenaGate.SetActive(true);
            bossVisual.Show(ThuyAnhVisual.Pose.Standing);
            Rect fightBounds = Rect.MinMaxRect(arena.xMin - 8f, arena.yMin - .8f, arena.xMax + 8f, arena.yMax + 3.1f);
            view.orthographicSize = Mathf.Min(courtyardZoom + .85f, courtyardCameraBounds.width / (2f * view.aspect));
            levelCamera.SetBounds(fightBounds);
            SetPhase(Phase.Intro, 2.4f);
        }

        private void ResetGuards()
        {
            if (guards != null)
            {
                foreach (var guard in guards)
                {
                    if (!guard) continue;
                    guard.gameObject.SetActive(false);
                    Destroy(guard.gameObject);
                }
            }

            if (guardTemplates == null) return;
            guards = new EnemyHealth[guardTemplates.Length];
            for (int i = 0; i < guardTemplates.Length; i++)
            {
                var template = guardTemplates[i];
                if (!template) continue;
                var guard = Instantiate(template, template.transform.parent);
                guards[i] = guard;
                guard.name = template.name;
                guard.gameObject.SetActive(true);
                guard.SetSpiritHealth(ScarecrowPatrol.FieldMaxHealth);
            }
        }

        private int GuardsRemaining
        {
            get
            {
                int count = 0;
                if (guards == null) return count;
                foreach (var guard in guards)
                    if (guard && !guard.IsDead) count++;
                return count;
            }
        }

        internal bool GuardsCanAttack => phase == Phase.Checkpoint;
        internal bool HasCourtyardGuards => GuardsRemaining > 0;

        internal Vector2 RouteViaBridge(Vector2 from, Vector2 destination)
        {
            if (from.x < arena.xMin && destination.x >= arena.xMin)
                return BridgeWaypoint(from, arena.xMin + 1f, false);
            if (from.x > arena.xMax && destination.x <= arena.xMax)
                return BridgeWaypoint(from, arena.xMax - 1f, false);
            if (destination.x < arena.xMin && from.x >= arena.xMin)
                return BridgeWaypoint(from, arena.xMin - 1f, true);
            if (destination.x > arena.xMax && from.x <= arena.xMax)
                return BridgeWaypoint(from, arena.xMax + 1f, true);
            return destination;
        }

        private Vector2 BridgeWaypoint(Vector2 from, float crossingX, bool leavingCenter)
        {
            float approachX = leavingCenter ? Mathf.Clamp(from.x, arena.xMin + .6f, arena.xMax - .6f) : from.x;
            return new Vector2(Mathf.Abs(from.y - sideBridgeY) > .18f ? approachX : crossingX, sideBridgeY);
        }

        private void Advance()
        {
            switch (phase)
            {
                case Phase.Intro:
                case Phase.Exposed:
                    BeginAttack();
                    break;
                case Phase.Windup:
                    ReleaseAttack();
                    break;
                case Phase.Recovery:
                    if (pendingSecondWave) { pendingSecondWave = false; secondWave = true; Telegraph(); }
                    else if (attacks == AttacksPerCycle) ExposeCore();
                    else BeginAttack();
                    break;
                case Phase.Dissolving:
                    CompleteVictory();
                    break;
                case Phase.Ending:
                    SceneManager.LoadSceneAsync(EndingScene, LoadSceneMode.Single);
                    break;
            }
        }

        private void BeginAttack()
        {
            secondWave = false;
            attack = AttackFor(hits, attacks);
            Telegraph();
        }
        private static Attack AttackFor(int round, int slot)
        {
            return round == 1 ? (slot == 1 ? Attack.Slam : Attack.Wave) : (slot == 1 ? Attack.Wave : Attack.Slam);
        }
        private void Telegraph()
        {
            ClearAttackVisuals();
            bossVisual.Show(ThuyAnhVisual.Pose.Gathering);
            CombatFeedback.Warning();
            target = Feet;
            if (attack == Attack.Slam)
            {
                var diameter = Vector2.one * (2f * SlamRadius);
                ShowCue(circle, target, diameter, SlamWarning);
                SetPhase(Phase.Windup, 1.15f);
            }
            else
            {
                TelegraphWave();
                SetPhase(Phase.Windup, 1.05f);
            }
        }

        private void TelegraphWave()
        {
            const float margin = WaveWidth * .62f;
            Vector2 end;
            if (hits == 0)
            {
                float x = Mathf.Clamp(target.x, arena.xMin + margin, arena.xMax - margin);
                waveCenter = new Vector2(x, arena.yMax);
                end = new Vector2(x, arena.yMin);
            }
            else
            {
                waveCenter = new Vector2(waveFromWest ? arena.xMin : arena.xMax, sideBridgeY);
                float oppositeSide = waveFromWest ? arena.xMax : arena.xMin;
                float targetHeight = Mathf.Clamp(target.y * 2f - sideBridgeY, arena.yMin + margin, arena.yMax - margin);
                end = new Vector2(oppositeSide, targetHeight);
                waveFromWest = !waveFromWest;
            }

            waveTravelLength = Vector2.Distance(waveCenter, end);
            waveDirection = (end - waveCenter).normalized;
            float angle = Mathf.Atan2(waveDirection.y, waveDirection.x) * Mathf.Rad2Deg;
            Vector2 center = (waveCenter + end) * .5f;
            ShowCue(lane, center, new Vector2(WaveWidth, waveTravelLength), WaveWarning);
            lane.transform.rotation = Quaternion.Euler(0f, 0f, angle + 90f);
            if (!foamDirection) return;
            ShowCue(foamDirection, center, new Vector2(waveTravelLength * .95f, WaveWidth * .82f), Color.white);
            foamDirection.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void ReleaseAttack()
        {
            if (!secondWave) attacks++;
            if (attack == Attack.Wave)
            {
                lane.enabled = false;
                if (foamDirection) foamDirection.enabled = false;
                waveHit = false;
                waveDistance = 0f;
                bossVisual.Show(ThuyAnhVisual.Pose.Wave);
                SetPhase(Phase.Wave);
                ShowCue(wave, waveCenter, new Vector2(WaveWidth, WaveThickness), Color.white);
                wave.transform.rotation = lane.transform.rotation;
                return;
            }

            circle.color = new Color(1f, 0.33f, 0.22f, 1f);
            bossVisual.Show(ThuyAnhVisual.Pose.Slam);
            bossVisual.StrikeWater(target);
            LeavePuddle(target);
            SetPhase(Phase.Recovery, 0.38f);
            if (Vector2.Distance(Feet, target) <= SlamRadius + PlayerRadius()) Hurt(25);
        }

        private void UpdateWave(float deltaTime)
        {
            float previous = waveDistance;
            waveDistance += WaveSpeed * deltaTime;
            wave.transform.position = waveCenter + waveDirection * waveDistance;
            Vector2 offset = Feet - waveCenter;
            Vector2 cross = new Vector2(-waveDirection.y, waveDirection.x);
            float along = Vector2.Dot(offset, waveDirection);
            float margin = WaveThickness * 0.5f + PlayerRadius();
            if (!waveHit && Mathf.Abs(Vector2.Dot(offset, cross)) <= WaveWidth * 0.5f + PlayerRadius()
                && along >= previous - margin && along <= waveDistance + margin)
            {
                waveHit = true;
                Hurt(20);
            }
            if (phase == Phase.Wave && waveDistance > waveTravelLength + WaveThickness)
            {
                ClearAttackVisuals();
                pendingSecondWave = hits >= 2 && attacks == 2 && !secondWave;
                SetPhase(Phase.Recovery, 0.35f);
            }
        }

        private float PlayerRadius() => playerCollider.bounds.extents.x;

        private void LeavePuddle(Vector2 landing)
        {
            if (!puddle) return;
            const float radius = 1.85f;
            Vector2 core = weakPoint.position;
            puddleCenter = landing;
            if (Vector2.Distance(core, landing) < radius + 1.25f) puddleCenter.y = Mathf.Min(landing.y, core.y - radius - 1.25f);
            puddleCenter.x = Mathf.Clamp(puddleCenter.x, arena.xMin + radius, arena.xMax - radius);
            puddleCenter.y = Mathf.Clamp(puddleCenter.y, arena.yMin + radius, arena.yMax - radius);
            puddleRadius = radius;
            puddleUntil = Time.time + 5.2f;
            ShowCue(puddle, puddleCenter, new Vector2(radius * 2f, radius * 2f), Color.white);
        }

        private void UpdatePuddle()
        {
            if (!puddle || !puddle.enabled) return;
            float duration = puddleUntil - Time.time;
            if (duration <= 0f)
            {
                ClearPuddle();
                return;
            }
            player.PuddleSpeed = Vector2.SqrMagnitude(Feet - puddleCenter) < puddleRadius * puddleRadius ? .64f : 1f;
            puddle.color = new Color(1f, 1f, 1f, Mathf.Lerp(.6f, .94f, Mathf.Clamp01(duration / .7f)));
        }

        private void ClearPuddle()
        {
            if (puddle) puddle.enabled = false;
            if (player) player.PuddleSpeed = 1f;
        }

        private void Hurt(int damage)
        {
            if (playerStats)
            {
                int before = Health;
                playerStats.TakeDamage(damage, water: true);
                if (InCombat && Health < before) Notify("Trúng đòn!");
                return;
            }
            fallbackHealth = Mathf.Max(fallbackHealth - damage, 0);
            if (fallbackHealth > 0) Notify("Trúng đòn!");
            else OnPlayerDied();
        }

        private void OnPlayerDied()
        {
            if (!IsInCourtyard || respawning) return;
            respawning = true;
            player.SetInputBlocked(true);
            ClearAttackVisuals();
            ClearPuddle();
            StartCoroutine(Respawn());
        }

        private IEnumerator Respawn()
        {
            yield return new WaitForSeconds(MinhSpriteAnimation.DefeatDuration);
            ResetAtCheckpoint();
            player.SetInputBlocked(false);
            respawning = false;
            Notify("Đã hồi sinh ở lối vào đình. Hai mảnh trống vẫn được giữ.");
        }

        private void ExposeCore()
        {
            messageTime = 0f;
            attacks = 0;
            ClearAttackVisuals();
            bossVisual.Show(ThuyAnhVisual.Pose.Exhausted);
            if (puddle && puddle.enabled) puddleUntil = Time.time + 2.6f;
            SetPhase(Phase.Exposed, 4.8f);
        }

        // Only called by the normal staff overlap after its windup, wall check and cooldown.
        public bool ReceiveStaffHit(float damage)
        {
            if (phase != Phase.Exposed || GameplayFlow.IsReading || !player.CanControl) return false;
            CombatFeedback.Impact(false);
            HitEffect.Create(weakPoint.position, new Color(1f, .85f, .35f), true);
            segmentDamage += damage;
            if (segmentDamage < SegmentHP) return true;
            segmentDamage = 0;
            hits++;
            if (hits < HitsToWin)
            {
                Notify($"Đã đánh trúng mảnh trống ({hits}/{HitsToWin}).");
                BeginAttack();
                return true;
            }
            messageTime = 0f;
            ClearPuddle();
            bossVisual.Show(ThuyAnhVisual.Pose.Dissolve);
            SetPhase(Phase.Dissolving, ThuyAnhVisual.DissolveDuration);
            return true;
        }

        private void CompleteVictory()
        {
            SetPhase(Phase.Defeated);
            arenaGate.SetActive(false);
            bossVisual.Hide();
            fragments.SetActive(true);
            FrameCourtyard();
        }

        private void RestoreDrum()
        {
            fragments.SetActive(false);
            restoredDrum.enabled = true;
            courtyardBackdrop.color = daylightCourtyard;
            view.backgroundColor = daylightBackground;
            if (drumSound) sound.PlayOneShot(drumSound);
            SetPhase(Phase.Ending, drumSound ? Mathf.Max(1.2f, drumSound.length) : 1.5f);
        }

        private void FrameCourtyard()
        {
            view.orthographicSize = Mathf.Min(courtyardZoom, courtyardCameraBounds.width / (2f * view.aspect));
            levelCamera.SetBounds(courtyardCameraBounds);
        }

        private void SetPhase(Phase next, float duration = 0f)
        {
            phase = next;
            remaining = duration;
            if (next != Phase.Wave && next != Phase.Windup && next != Phase.Recovery) ClearAttackVisuals();
        }

        private void ClearAttackVisuals()
        {
            circle.enabled = false;
            lane.enabled = false;
            wave.enabled = false;
            if (foamDirection) foamDirection.enabled = false;
        }

        private static void ShowCue(SpriteRenderer cue, Vector2 position, Vector2 size, Color tint)
        {
            cue.transform.position = new Vector3(position.x, position.y, 0f);
            cue.transform.localScale = new Vector3(size.x / cue.sprite.bounds.size.x, size.y / cue.sprite.bounds.size.y, 1f);
            cue.color = tint;
            cue.enabled = true;
        }

        private void Notify(string text)
        {
            message = text;
            messageTime = 2.6f;
        }

        internal string Prompt
        {
            get
            {
                if (messageTime > 0f) return message;
                return phase switch
                {
                    Phase.Outside when IsNear(trailEntrance) => CanEnterCourtyard
                        ? "E  Về đình làng"
                        : "Lối về đình làng  •  Cần đủ hai mảnh trống",
                    Phase.Checkpoint when GuardsRemaining > 0 => $"Hạ lính canh hai bên sân  •  Còn {GuardsRemaining}",
                    Phase.Checkpoint => IsNear(encounterEntrance) ? "E  Triệu hồi Thủy Ảnh" : "Đi tới bậc đá giữa sân đình.",
                    Phase.Intro => "THỦY ẢNH   Ngươi không thể thoát khỏi nỗi sợ!",
                    Phase.Windup => attack == Attack.Slam ? "Đập đất  •  Rời chỗ nước tụ" :
                        waveDirection == Vector2.down ? "Sóng từ đình  •  Né sang hai bên" :
                        waveDirection.x > 0f ? "Sóng từ cầu tây  •  Bước ra khỏi dải bọt" : "Sóng từ cầu đông  •  Bước ra khỏi dải bọt",
                    Phase.Exposed => "Thủy Ảnh đã mệt  •  Vòng qua vũng nước rồi đánh mảnh trống",
                    Phase.Dissolving => "Thủy Ảnh đang tan vào nước.",
                    Phase.Defeated => IsNear(restoredDrum.transform) ? "E  Ghép trống cổ" : "Thủy Ảnh đã tan biến  •  Đến bệ trống",
                    Phase.Ending => "Minh đánh một tiếng trống.",
                    _ => null
                };
            }
        }

        internal bool IsInCourtyard => phase != Phase.Outside;
        internal bool IsWeakPointExposed => phase == Phase.Exposed;
        internal bool IsDefeated => phase == Phase.Defeated;
        internal bool IsBossActive => InCombat;
        internal const int BossHealthMax = HitsToWin * SegmentHP;
        internal int BossHealthRemaining => (HitsToWin - hits) * SegmentHP - Mathf.FloorToInt(segmentDamage);
        internal float SegmentRemaining => SegmentHP - segmentDamage;
        internal int Health => playerStats ? playerStats.currentHP : fallbackHealth;

#if UNITY_EDITOR
        [ContextMenu("Chơi thử từ lối vào đình (Play Mode)")]
        private void PreviewFromCheckpoint()
        {
            if (!Application.isPlaying || phase != Phase.Outside) return;
            DrumFragments.Record(DrumFragmentId.Both);
            EnterCourtyard();
        }
#endif
    }
}
