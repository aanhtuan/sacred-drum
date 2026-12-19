using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SacredDrum.Gameplay
{
    public enum LevelState { Playing, Respawning, Won, GameOver }

    public sealed class Level1Manager : MonoBehaviour
    {
        private const string NextScene = "Assets/_SacredDrum/03_Levels/Level02_GiengLang/Scenes/Level2_GiengLang.unity";
        public static Level1Manager Instance { get; private set; }
        public static bool CanPlay => Instance == null || Instance.State == LevelState.Playing;

        [SerializeField, Min(1)] private int lampCount = 4;
        private PlayerHealth player;
        private Lamp activeLamp;
        private bool pausedByLevel;
        private bool restarting;
        private float messageUntil;

        public LevelState State { get; private set; } = LevelState.Playing;
        public int RetryCount { get; private set; }
        public int LivesLeft => SoulLives.Lives;
        public int LitLamps { get; private set; }
        public int LampCount => lampCount;
        public bool HasKey { get; private set; }
        public bool GateOpen { get; private set; }
        public bool FragmentCollected { get; private set; }
        public Lamp ActiveLamp => activeLamp;
        public string CheckpointName { get; private set; } = "Xuất phát";
        public string Message { get; private set; }
        public string VisibleMessage => Time.unscaledTime < messageUntil ? Message : "";

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (FieldInventory.LoadedPoint != null) return;
            DrumFragments.Reset();
            SoulLives.Reset();
            FieldInventory.ResetCarryOver();
        }

        private void Start()
        {
            player = FindAnyObjectByType<PlayerHealth>();
            if (player != null) player.Died += OnPlayerDied;
            if (FieldInventory.LoadedPoint is { } saved) RestoreLamp(saved);
            StartCoroutine(PlayFieldAmbience());
        }

        private void RestoreLamp(FieldInventory.CheckpointData saved)
        {
            foreach (var lamp in FindObjectsByType<Lamp>())
            {
                if (Array.IndexOf(saved.lamps ?? Array.Empty<string>(), lamp.name) >= 0) { lamp.Light(); LitLamps++; }
                if (lamp.name != saved.point) continue;
                activeLamp = lamp;
                lamp.Rest.Restore(saved.rest);
                CheckpointName = lamp.name.Replace("Lamp_", "Đèn ");
                player.SetCheckpoint(lamp.transform.position);
                player.transform.position = lamp.transform.position;
                player.GetComponent<Rigidbody2D>().position = lamp.transform.position;
            }
            HasKey = player.GetComponent<FieldInventory>().HasTempleKey;
            if (saved.ratDead)
            {
                var rat = FindAnyObjectByType<AshRatKeykeeper>();
                if (rat) rat.gameObject.SetActive(false);
                var key = FindAnyObjectByType<LevelKey>();
                if (key && HasKey) key.gameObject.SetActive(false);
                else if (key) { key.transform.position = saved.keyPosition; key.Drop(); }
            }
            if (saved.gate) OpenGate();
            Physics2D.SyncTransforms();
        }

        private IEnumerator PlayFieldAmbience()
        {
            // The lobby shares the field scene. Only start the loop after entering the map.
            yield return new WaitUntil(() => !GameplayFlow.IsReading && !restarting);
            var clip = Resources.Load<AudioClip>("FieldArt/FieldDusk");
            if (!clip) yield break;
            var ambience = gameObject.AddComponent<AudioSource>();
            ambience.playOnAwake = false;
            ambience.spatialBlend = 0f;
            ambience.loop = true;
            ambience.clip = clip;
            ambience.volume = 0f;
            ambience.Play();
            while (ambience)
            {
                float target = State == LevelState.Playing && !GameplayFlow.IsReading ? .32f : .10f;
                ambience.volume = Mathf.MoveTowards(ambience.volume, target, Time.unscaledDeltaTime * .22f);
                yield return null;
            }
        }

        private void OnDestroy()
        {
            if (player != null) player.Died -= OnPlayerDied;
            if (pausedByLevel) GameplayFlow.Read(this, false);
            if (Instance == this) Instance = null;
        }

        public void ActivateLamp(Lamp lamp)
        {
            if (!CanPlay || !lamp || !player || player.IsDead || !lamp.ContainsPlayer(player)) return;
            if (!lamp.IsLit) { lamp.Light(); LitLamps++; }
            activeLamp = lamp;
            CheckpointName = lamp.name.Replace("Lamp_", "Đèn ");
            player.SetCheckpoint(lamp.transform.position);
            string heal = lamp.Rest.Heal(player.GetComponent<PlayerController>());
            bool saved = player.GetComponent<FieldInventory>().SaveCheckpoint(lamp.name, lamp.Rest);
            ShowMessage(saved ? $"Đã lưu tại {CheckpointName}. {heal}" : "Không ghi được bản lưu. Điểm hồi sinh chỉ có hiệu lực trong phiên này. " + heal);
        }

        public bool CollectKey()
        {
            if (!CanPlay || HasKey) return false;
            HasKey = true;
            if (player && player.TryGetComponent<FieldInventory>(out var inventory))
                inventory.ReceiveLoot(0, FieldItem.TempleKey);
            ShowMessage("Đã lấy chìa khóa.");
            return true;
        }

        public bool OpenGate()
        {
            if (!CanPlay || GateOpen) return false;
            if (!HasKey || (player && player.TryGetComponent<FieldInventory>(out var inventory) && !inventory.HasTempleKey))
            { ShowMessage("Cần chìa khóa để mở cổng."); return false; }
            GateOpen = true;
            FindAnyObjectByType<LockedGate>()?.Open();
            ShowMessage("Cổng đã mở.");
            return true;
        }

        public void CollectFragment()
        {
            if (!CanPlay || !HasKey || !GateOpen || FragmentCollected) return;
            FragmentCollected = true;
            CampaignRun.Current.Add(50);
            DrumFragments.Record(DrumFragmentId.CanhDong);
            FindAnyObjectByType<DrumFragment>()?.Hide();
            Finish(LevelState.Won);
            if (player) CampaignRun.Current.FinishStage(1, player.GetComponent<FieldInventory>());
        }

        public void ShowMessage(string text, float seconds = 4f)
        {
            Message = text;
            messageUntil = Time.unscaledTime + seconds;
        }

        private void OnPlayerDied(Vector3 position)
        {
            if (State != LevelState.Playing) return;
            State = LevelState.Respawning;
            SoulLives.LoseLife();
            RetryCount++;
            DeathHints.Record(position);
            StartCoroutine(HandleDeath());
        }

        private IEnumerator HandleDeath()
        {
            yield return new WaitForSeconds(MinhSpriteAnimation.DefeatDuration);
            if (!SoulLives.CanRespawn(this))
            {
                State = LevelState.GameOver;
                yield break;
            }
            // A layout commits its colliders before the player is placed back on the map.
            MapCycle cycle = FindAnyObjectByType<MapCycle>();
            while (cycle != null && cycle.IsChanging) yield return null;
            EncounterGroup.RetryFailed();
            player.Respawn();
            State = LevelState.Playing;
            ShowMessage("Đã thử lại tại " + CheckpointName + ". Tiến độ đã hoàn thành được giữ.");
        }

        private void Finish(LevelState state)
        {
            State = state;
            player?.GetComponent<PlayerController>().ClearMotion();
            foreach (var body in FindObjectsByType<Rigidbody2D>())
                if (body.bodyType != RigidbodyType2D.Static) body.linearVelocity = Vector2.zero;
            pausedByLevel = true;
            GameplayFlow.Read(this, true);
        }

        public void RestartLevel()
        {
            if (restarting || (State != LevelState.Won && State != LevelState.GameOver)) return;
            CampaignRun.Retry();
            LoadScene(gameObject.scene.path);
        }

        public void ContinueJourney()
        {
            if (restarting || State != LevelState.Won) return;
            if (!Application.CanStreamedLevelBeLoaded(NextScene))
            {
                ShowMessage("Chưa thể mở Giếng Làng. Hãy kiểm tra danh sách scene.");
                return;
            }
            if (player && player.TryGetComponent<FieldInventory>(out var inventory))
                FieldInventory.SaveMap(inventory, 1);
            LoadScene(NextScene);
        }

        private void LoadScene(string path)
        {
            restarting = true;
            GameplayFlow.Read(this, false);
            Time.timeScale = 1f;
            pausedByLevel = false;
            SceneManager.LoadSceneAsync(path);
        }
    }
}
