using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SacredDrum.Gameplay
{
    public enum LevelState { Playing, Respawning, Won, GameOver }

    public sealed class Level1Manager : MonoBehaviour
    {
        private const string NextScene = "Assets/Scenes/Level2_GiengLang.unity";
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
        public int LivesLeft => int.MaxValue; // Compatibility for older editor diagnostics; retries are unlimited.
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
            DrumFragments.Reset();
        }

        private void Start()
        {
            player = FindAnyObjectByType<PlayerHealth>();
            if (player != null) player.Died += OnPlayerDied;
        }

        private void OnDestroy()
        {
            if (player != null) player.Died -= OnPlayerDied;
            if (pausedByLevel) GameplayFlow.Read(this, false);
            if (Instance == this) Instance = null;
        }

        public void ActivateLamp(Lamp lamp)
        {
            if (!CanPlay || lamp == null || player == null) return;
            if (!lamp.IsLit) { lamp.Light(); LitLamps++; }
            activeLamp = lamp;
            CheckpointName = lamp.name.Replace("Lamp_", "Đèn ");
            player.SetCheckpoint(lamp.transform.position);
            ShowMessage("Đã lưu điểm hồi sinh. Bạn có thể thử lại không giới hạn.");
        }

        public void SetEncounterCheckpoint(Vector2 position, string title)
        {
            player.SetCheckpoint(position);
            CheckpointName = title;
        }

        public bool CollectKey()
        {
            if (!CanPlay || HasKey) return false;
            HasKey = true;
            ShowMessage("Đã lấy chìa khóa. Tìm cổng vào phòng tím!");
            return true;
        }

        public bool OpenGate()
        {
            if (!CanPlay || GateOpen) return false;
            if (!HasKey) { ShowMessage("Cần chìa khóa để mở cổng."); return false; }
            GateOpen = true;
            FindAnyObjectByType<LockedGate>()?.Open();
            ShowMessage("Cổng đã mở. Vào phòng tím lấy mảnh trống.");
            return true;
        }

        public void CollectFragment()
        {
            if (!CanPlay || !HasKey || !GateOpen || FragmentCollected) return;
            FragmentCollected = true;
            DrumFragments.Record(DrumFragmentId.CanhDong);
            FindAnyObjectByType<DrumFragment>()?.Hide();
            Finish(LevelState.Won);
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
            RetryCount++;
            DeathHints.Record(position);
            StartCoroutine(HandleDeath());
        }

        private IEnumerator HandleDeath()
        {
            yield return new WaitForSeconds(.65f);
            // A layout commits its colliders before the player is placed back on the map.
            MapCycle cycle = FindAnyObjectByType<MapCycle>();
            while (cycle != null && cycle.IsChanging) yield return null;
            var retry = EncounterGroup.RetryFailed();
            if (retry.HasValue) SetEncounterCheckpoint(retry.Value, "Đầu nhóm thử thách");
            player.Respawn();
            State = LevelState.Playing;
            ShowMessage("Đã thử lại tại " + CheckpointName + ". Tiến độ đã hoàn thành được giữ.");
        }

        private void Finish(LevelState state)
        {
            State = state;
            player?.GetComponent<PlayerController>().ClearMotion();
            foreach (var body in FindObjectsByType<Rigidbody2D>()) body.linearVelocity = Vector2.zero;
            pausedByLevel = true;
            GameplayFlow.Read(this, true);
        }

        public void RestartLevel()
        {
            if (restarting || (State != LevelState.Won && State != LevelState.GameOver)) return;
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
