using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource), typeof(DinhLangDisplay))]
    public sealed partial class DinhLangEncounter : MonoBehaviour
    {
        private enum Phase { Outside, Checkpoint, Intro, Attacking, Recovery, Exposed, Dissolving, Defeated, Ending }
        private const int MaxHealth = 100;
        private const int AttacksPerCycle = 3;
        private const float Armor = 8f;
        private const float InteractionRange = 1.6f;
        private const string EndingScene = "Assets/_SacredDrum/03_Levels/Ending/Scenes/Ending.unity";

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
        [SerializeField] private BronzeWarlord warlord;
        [SerializeField] private GameObject fragments;
        [SerializeField] private SpriteRenderer restoredDrum;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private AudioClip staffSound;
        [SerializeField] private AudioClip drumSound;
        [SerializeField] private PedestalQuizUI levelQuiz;
        [SerializeField] private GiengLangPuzzleUnlock levelPuzzle;
        [SerializeField] private bool startInCourtyard;
        [SerializeField] private Transform villageGate;
        [SerializeField] private Sprite moonlight;
        [SerializeField] private Sprite dawn;
        private Sprite harvest;
        private SpriteRenderer transition;
        internal bool IsVillageJourney => villageGate != null;

        private InputAction interactAction;
        private Rigidbody2D body;
        private Collider2D playerCollider;
        private PlayerHealthAndScore playerStats;
        private AudioSource sound;
        private AudioSource courtyardMusic, battleMusic, victoryMusic;
        private Phase phase;
        private float remaining;
        private float messageTime;
        private int attacks;
        private float nextPoison, poisonDamage;
        private int poisonTicks;
        private float bossHealth = BossHealthMax;
        private string message;
        private EnemyHealth[] guards;
        private readonly CheckpointRest rest = new();
        private readonly CheckpointRest altarRest = new();
        private readonly CheckpointRest gateRest = new();
        private SpriteRenderer gateLamp, bridgeLamp, altarLamp;
        private Sprite lampOff, lampOn;
        private Transform activeRest;
        private bool gateLit;
        private string RestName => activeRest == encounterEntrance ? "sân đình" : activeRest == checkpoint ? "cầu An Mộc" : "cổng làng";
        private bool AtAltar => CampaignRun.Current.reachedAltar;
        private bool courtyardCleared;
        private bool respawning;

        [SerializeField] private AnMocBridge bridge;
        [SerializeField] private AnMocTrap[] traps;
        private bool BridgeReady => !bridge || bridge.Restored;
        private Vector2 Feet => playerCollider.bounds.center;
        private bool InCombat => phase is Phase.Intro or Phase.Attacking or Phase.Recovery or Phase.Exposed;
        private bool CanEnterCourtyard => DrumFragments.HasBoth && (!levelPuzzle || levelPuzzle.IsUnlocked);

        private void Awake()
        {
            body = player.GetComponent<Rigidbody2D>();
            playerCollider = player.GetComponent<Collider2D>();
            playerStats = player.GetComponent<PlayerHealthAndScore>();
            if (playerStats)
            {
                playerStats.reloadSceneOnDeath = false;
                playerStats.Died += OnPlayerDied;
            }
            sound = GetComponent<AudioSource>();
            interactAction = inputActions.FindAction("Player/Interact", true).Clone();
        }

        private void Start()
        {
            if (startInCourtyard)
            {
                courtyardMusic = CreateMusic("DinhLangCourtyard", true);
                battleMusic = CreateMusic("DinhLangThuyAnh", true);
                victoryMusic = CreateMusic("DinhLangVictory", false);
                if (!DrumFragments.HasBoth)
                {
                    DrumFragments.Record(DrumFragmentId.CanhDong);
                    DrumFragments.Record(DrumFragmentId.GiengLang);
                }
                if (villageGate)
                {
                    harvest = courtyardBackdrop.sprite;
                    transition = new GameObject("Ánh sáng An Mộc").AddComponent<SpriteRenderer>();
                    transition.transform.SetParent(courtyardBackdrop.transform, false);
                    transition.sortingOrder = courtyardBackdrop.sortingOrder + 1;
                }
                courtyardCleared = AtAltar;
                var saved = FieldInventory.LoadedPoint;
                activeRest = saved?.point switch
                {
                    "Gate" when villageGate => villageGate,
                    "Bridge" => checkpoint,
                    "Altar" => encounterEntrance,
                    _ => AtAltar ? encounterEntrance : villageGate && !CampaignRun.Current.reachedVillageBridge ? villageGate : checkpoint
                };
                gateLit = saved?.point == "Gate";
                if (saved != null) RestFor(activeRest).Restore(saved.rest);
                lampOff = Resources.Load<Sprite>("FieldArt/Lantern");
                lampOn = Resources.Load<Sprite>("FieldArt/LanternLit");
                if (villageGate) gateLamp = MakeLamp(villageGate, "Đèn cổng làng", -1.25f);
                bridgeLamp = MakeLamp(checkpoint, "Đèn cầu An Mộc", -.9f);
                altarLamp = MakeLamp(encounterEntrance, "Đèn sân đình", -2.25f);
                if (bridge) bridge.Begin(bridgeLamp);
                EnterCourtyard();
                if (villageGate) Notify(saved != null || CampaignRun.Current.reachedVillageBridge ?
                    $"Minh trở lại {RestName}." : "Hai mảnh trống đã về làng. Minh còn nhớ tiếng trống dưới gốc đa…");
            }
        }

        private SpriteRenderer MakeLamp(Transform point, string label, float offset)
        {
            var lamp = new GameObject(label).AddComponent<SpriteRenderer>();
            lamp.transform.SetParent(point, false);
            lamp.transform.position = point.position + Vector3.right * offset;
            lamp.sortingOrder = 140;
            return lamp;
        }

        private CheckpointRest RestFor(Transform point) =>
            point == checkpoint ? rest : point == encounterEntrance ? altarRest : gateRest;

        private void RefreshLamps()
        {
            void Paint(SpriteRenderer lamp, Transform point, bool lit)
            {
                if (!lamp) return;
                lamp.sprite = lit ? lampOn : lampOff;
                lamp.color = Lamp.Tint(activeRest == point && lit, lit);
                if (lamp.sprite) lamp.transform.localScale = Vector3.one * (1.35f / (lamp.sprite.bounds.size.y * point.lossyScale.y));
            }
            Paint(gateLamp, villageGate, gateLit);
            Paint(bridgeLamp, checkpoint, CampaignRun.Current.reachedVillageBridge);
            Paint(altarLamp, encounterEntrance, AtAltar);
            if (altarLamp) altarLamp.enabled = true;
        }

        private void SaveRest(Transform point)
        {
            activeRest = point;
            if (point == villageGate) gateLit = true;
            if (point == checkpoint || bridge && bridge.Restored) CampaignRun.Current.reachedVillageBridge = true;
            var lamp = point == checkpoint ? bridgeLamp : point == encounterEntrance ? altarLamp : gateLamp;
            bool first = lamp && lamp.sprite != lampOn;
            RefreshLamps();
            if (first) HitEffect.Create(lamp.transform.position + Vector3.up * .4f, GoldLight, false);
            var timer = RestFor(point);
            string heal = timer.Heal(player);
            bool saved = player.GetComponent<FieldInventory>().SaveCheckpoint(point == checkpoint ? "Bridge" : point == encounterEntrance ? "Altar" : "Gate", timer);
            Notify(saved ? $"Đã lưu tại {RestName}. {heal}" : "Không ghi được bản lưu. Điểm hồi sinh chỉ có hiệu lực trong phiên này. " + heal);
        }

        private static readonly Color GoldLight = new(1f, .85f, .4f);

        private AudioSource CreateMusic(string track, bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.volume = 0f;
            source.clip = Resources.Load<AudioClip>(track);
            return source;
        }

        private void LateUpdate()
        {
            if (!courtyardMusic) return;
            float gain = GameplayFlow.IsReading || respawning ? .08f : .32f;
            FadeLoop(courtyardMusic, phase == Phase.Checkpoint ? gain : 0f);
            FadeLoop(battleMusic, InCombat ? gain : 0f);
            victoryMusic.volume = Mathf.MoveTowards(victoryMusic.volume,
                phase == Phase.Ending && remaining < 1f ? 0f : gain, Time.unscaledDeltaTime * .85f);
        }

        private static void FadeLoop(AudioSource source, float target)
        {
            if (!source.clip) return;
            if (target > 0f && !source.isPlaying) source.Play();
            source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * .45f);
            if (source.volume == 0f && source.isPlaying) source.Stop();
        }

        private void OnEnable()
        {
            interactAction.Enable();
        }

        private void OnDisable()
        {
            if (courtyardMusic) courtyardMusic.Stop();
            if (battleMusic) battleMusic.Stop();
            if (victoryMusic) victoryMusic.Stop();
            interactAction?.Disable();
            if (warlord) warlord.Hide();
        }

        private void OnDestroy()
        {
            if (playerStats) playerStats.Died -= OnPlayerDied;
            ReleaseFinaleSprites();
            interactAction?.Dispose();
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f || respawning) return;
            if (messageTime > 0f) messageTime -= Time.deltaTime;

            if (phase == Phase.Defeated)
            {
                fragments.transform.position = restoredDrum.transform.position +
                    Vector3.up * (.24f + .10f * Mathf.Sin(Time.time * 3f));
                if (IsNear(restoredDrum.transform) && player.CanControl && DrumFragments.HasBoth)
                    RestoreDrum();
                return;
            }

            if (bridge && phase == Phase.Checkpoint && player.CanControl)
            {
                if (bridge.Approach(Feet)) Notify("Cầu tan trong sương… Hai đốm sáng bay về hiên nhà và gốc đa.");
                if (AtSafePoint) StopTraps();
                else foreach (var trap in traps) trap.Tick(player, Feet);
            }

            if (respawning) return;
            if (BridgeReady && villageGate && phase == Phase.Checkpoint && !CampaignRun.Current.reachedVillageBridge && IsNear(checkpoint))
            {
                SaveRest(checkpoint);
            }

            if (phase == Phase.Checkpoint && BridgeReady && !AtAltar && GuardsRemaining == 0 && IsNear(encounterEntrance))
                SaveAltar();

            if (CanTrain && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                warlord.Hide();
                ResetGuards();
                Notify("Lính đã trở lại quanh hồ sen.");
            }
            else if (interactAction.WasPressedThisFrame()) Interact();

            if (phase == Phase.Attacking)
            {
                if (warlord.Tick(player, playerCollider, arena, playerStats) && !respawning)
                {
                    attacks++;
                    SetPhase(Phase.Recovery, .4f);
                }
                return;
            }
            if (phase is Phase.Intro or Phase.Recovery or Phase.Exposed ||
                (phase == Phase.Checkpoint && BridgeReady && GuardsRemaining == 0))
                warlord.Idle(Time.time, phase == Phase.Exposed);
            else if (phase == Phase.Dissolving)
                warlord.Fall(BronzeWarlord.DeathDuration - remaining);

            if (phase == Phase.Exposed && poisonTicks > 0 && Time.time >= nextPoison)
            {
                nextPoison += 1;
                poisonTicks--;
                DamageCore(poisonDamage);
            }
            if (remaining > 0f)
            {
                remaining -= Time.deltaTime;
                if (remaining <= 0f) Advance();
            }
        }

        private void SaveAltar()
        {
            var run = CampaignRun.Current;
            run.reachedVillageBridge = run.reachedAltar = courtyardCleared = true;
            StopTraps();
            SaveRest(encounterEntrance);
        }

        private void Interact()
        {
            if ((levelQuiz && levelQuiz.IsOpen) || (playerStats && playerStats.currentHP == 0)) return;
            if (phase == Phase.Checkpoint && gateLamp && IsNear(gateLamp.transform))
            {
                SaveRest(villageGate);
                return;
            }
            if (phase == Phase.Checkpoint && !BridgeReady)
            {
                string memory = bridge.Recall(Feet);
                if (memory != null) Notify(memory);
                return;
            }
            if (phase == Phase.Outside && IsNear(trailEntrance))
            {
                if (CanEnterCourtyard) EnterCourtyard();
                else Notify(DrumFragments.HasBoth ? "Cần giải đủ ba bệ đá ở giếng." : "Cần mang đủ hai mảnh trống về đình.");
            }
            else if (phase == Phase.Checkpoint && (IsNear(checkpoint) || bridgeLamp && IsNear(bridgeLamp.transform)))
                SaveRest(checkpoint);
            else if (phase == Phase.Checkpoint && altarLamp && IsNear(altarLamp.transform) && !IsNear(encounterEntrance))
            {
                if (GuardsRemaining == 0) SaveAltar();
                else Notify($"Còn {GuardsRemaining} lính canh quanh hồ sen.");
            }
            else if (phase == Phase.Checkpoint && IsNear(encounterEntrance))
            {
                if (GuardsRemaining == 0)
                {
                    if (!AtAltar) SaveAltar();
                    StartEncounter();
                }
                else Notify($"Còn {GuardsRemaining} lính canh quanh hồ sen.");
            }
        }

        private bool CanTrain => BridgeReady && phase == Phase.Checkpoint && GuardsRemaining == 0 &&
            player.CanControl && IsNear(checkpoint);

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
            RefreshLamps();
            if (playerStats && respawn) playerStats.RestoreHealth(CheckpointRest.RespawnProtection);
            bossHealth = BossHealthMax;
            attacks = 0;
            arenaGate.SetActive(false);
            var spawn = activeRest ? activeRest : checkpoint;
            player.transform.position = spawn.position;
            body.position = spawn.position;
            if (villageGate)
            {
                courtyardBackdrop.sprite = harvest;
                transition.enabled = false;
            }
            body.linearVelocity = Vector2.zero;
            player.ClearMotion();
            player.SetSpeedMultiplier(1f);
            player.GetComponent<PlayerCombat>()?.ResetAttack();
            Physics2D.SyncTransforms();
            if (warlord) warlord.Hide();
            FrameCourtyard();
            if (!courtyardCleared) ResetGuards();
        }

        private void StopTraps()
        {
            if (!bridge) return;
            foreach (var trap in traps) trap.Disarm();
            player.GetComponent<FieldInventory>()?.ClearPoison();
        }

        private void StartEncounter()
        {
            StopTraps();
            courtyardCleared = true;
            messageTime = 0f;
            arenaGate.SetActive(true);
            if (moonlight) StartCoroutine(ChangeLight(moonlight, 2.2f));
            if (altarLamp) altarLamp.enabled = false;
            warlord.Idle(0, false);
            Rect fightBounds = Rect.MinMaxRect(arena.xMin - 8f, arena.yMin - .8f, arena.xMax + 8f, arena.yMax + 3.1f);
            view.orthographicSize = Mathf.Min(courtyardZoom + .85f, courtyardCameraBounds.width / (2f * view.aspect));
            levelCamera.SetBounds(fightBounds);
            SetPhase(Phase.Intro, 2.4f);
        }

        private IEnumerator ChangeLight(Sprite next, float duration)
        {
            transition.sprite = next;
            transition.enabled = true;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                if (!transition.enabled) yield break;
                transition.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0, 1, elapsed / duration));
                yield return null;
            }
            courtyardBackdrop.sprite = next;
            transition.enabled = false;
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

        private bool AtSafePoint => (bridge && bridge.IsSafe(Feet)) || (gateLamp && IsNear(gateLamp.transform)) ||
            (AtAltar && (IsNear(encounterEntrance) || altarLamp && IsNear(altarLamp.transform)));
        internal bool GuardsCanAttack => phase == Phase.Checkpoint && !respawning && !AtSafePoint;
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
                case Phase.Recovery:
                    if (attacks == AttacksPerCycle) ExposeCore();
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
            warlord.Pursue();
            SetPhase(Phase.Attacking);
        }

        private void OnPlayerDied()
        {
            if (!IsInCourtyard || respawning) return;
            respawning = true;
            StopTraps();
            SoulLives.LoseLife();
            player.SetInputBlocked(true);
            if (warlord) warlord.Hide();
            StartCoroutine(Respawn());
        }

        private IEnumerator Respawn()
        {
            yield return new WaitForSeconds(MinhSpriteAnimation.DefeatDuration);
            if (!SoulLives.CanRespawn(this)) yield break;
            ResetAtCheckpoint();
            player.SetInputBlocked(false);
            respawning = false;
            Notify($"Đã hồi sinh tại {RestName}.");
        }

        private void ExposeCore()
        {
            messageTime = 0f;
            attacks = 0;
            warlord.Clear();
            warlord.Idle(Time.time, true);
            SetPhase(Phase.Exposed, 4.8f);
        }

        // Only called by the normal staff overlap after its windup, wall check and cooldown.
        public float ReceiveStaffHit(float damage)
        {
            if (GameplayFlow.IsReading || !player.CanControl || damage <= 0) return 0;
            var inventory = player.GetComponent<FieldInventory>();
            float armor = Armor * (1f - (inventory ? inventory.Pierce : 0f));
            float dealt = Mathf.Min(bossHealth, Mathf.Max(0f, damage - armor));
            return DamageCore(dealt) ? dealt : 0;
        }

        internal void ReactToWeapon(float stagger, float poison)
        {
            if (!IsWeakPointExposed) return;
            remaining += stagger;
            if (poison <= 0) return;
            poisonDamage = poison;
            nextPoison = Time.time + 1;
            poisonTicks = 3;
        }

        internal void TryWave(Vector2 center, float damage)
        {
            if (IsWeakPointExposed && Vector2.Distance(center, weakPoint.GetComponent<Collider2D>().ClosestPoint(center)) <= 1.65f &&
                CombatSight.IsClear(player.transform.position, weakPoint.position, player.gameObject, weakPoint.gameObject))
                DamageCore(damage - Armor);
        }

        internal bool TryCharm(FieldItem id, float damage, float range)
        {
            if (phase != Phase.Exposed || respawning || Health <= 0 || !weakPoint ||
                Vector2.Distance(player.transform.position, weakPoint.GetComponent<Collider2D>().ClosestPoint(player.transform.position)) > range ||
                !CombatSight.IsClear(player.transform.position, weakPoint.position, player.gameObject, weakPoint.gameObject))
                return false;
            if (id == FieldItem.BindingCharm)
            {
                remaining += .5f;
                Notify("Trấn Yểm · Điểm yếu mở thêm 0,5 giây.");
                return true;
            }
            return id == FieldItem.FireCharm && DamageCore(damage - Armor);
        }

        private bool DamageCore(float damage)
        {
            if (phase != Phase.Exposed || respawning || damage <= 0) return false;
            CombatFeedback.Impact(false);
            HitEffect.Create(weakPoint.position, new Color(1f, .85f, .35f), true);
            bossHealth = Mathf.Max(0, bossHealth - damage);
            warlord.Flinch(Feet);
            if (bossHealth > 0) return true;
            messageTime = 0f;
            CampaignRun.Current.BossDefeated();
            warlord.Clear();
            warlord.Fall(0);
            SetPhase(Phase.Dissolving, BronzeWarlord.DeathDuration);
            return true;
        }

        private void CompleteVictory()
        {
            SetPhase(Phase.Defeated);
            if (victoryMusic && victoryMusic.clip) victoryMusic.Play();
            arenaGate.SetActive(false);
            warlord.Hide();
            fragments.SetActive(true);
            var echo = fragments.GetComponent<SpriteRenderer>();
            pairedPieces = echo.sprite;
            echo.sprite = Resources.Load<Sprite>("FieldArt/BronzeSun");
            echo.sortingOrder = 155;
            echo.transform.localScale = Vector3.one * (.82f / echo.sprite.bounds.size.y);
            Notify("Hồn trống đã trở về bệ đá.");
            FrameCourtyard();
        }

        private void FrameCourtyard()
        {
            view.orthographicSize = Mathf.Min(courtyardZoom, courtyardCameraBounds.width / (2f * view.aspect));
            levelCamera.SetBounds(courtyardCameraBounds);
        }

        private void SetPhase(Phase next, float duration = 0f)
        {
            if (next != Phase.Exposed) poisonTicks = 0;
            phase = next;
            remaining = duration;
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
                    Phase.Intro => "QUỶ TRỐNG ĐỒNG   Không ai được đánh thức tiếng trống này!",
                    Phase.Dissolving => "Quỷ Trống Đồng đã gục ngã.",
                    Phase.Ending => FinaleLine,
                    _ => null
                };
            }
        }

        internal bool IsInCourtyard => phase != Phase.Outside;
        internal bool IsWeakPointExposed => phase == Phase.Exposed;
        internal bool IsDefeated => phase == Phase.Defeated;
        internal bool IsBossActive => InCombat;
        internal const int BossHealthMax = 750;
        internal int BossHealthRemaining => Mathf.CeilToInt(bossHealth);
        internal string BossAction => phase == Phase.Attacking ? warlord.ActionName :
            IsWeakPointExposed ? "Lộ điểm yếu" : "Hộ giáp";
        internal int Health => playerStats ? playerStats.currentHP : MaxHealth;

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
