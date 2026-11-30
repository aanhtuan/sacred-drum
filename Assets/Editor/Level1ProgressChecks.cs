using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SacredDrum.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace SacredDrum.EditorTools
{
    // Play Mode integration fixtures. Stop Play Mode afterwards to restore the authored scene.
    public static class Level1ProgressChecks
    {
        private static readonly List<string> results = new List<string>();
        public static bool Running { get; private set; }
        public static string Stage { get; private set; }
        private static PlayerHealth player;
        private static Level1Manager manager;
        private static MapCycle cycle;
        private static Rigidbody2D body;
        private static InputSettings.EditorInputBehaviorInPlayMode oldEditorInput;
        private static InputSettings.BackgroundBehavior oldBackground;

        private static void Cache()
        {
            player = Object.FindAnyObjectByType<PlayerHealth>();
            body = player.GetComponent<Rigidbody2D>();
            manager = Level1Manager.Instance;
            cycle = Object.FindAnyObjectByType<MapCycle>();
        }
        private static void Check(string name, bool passed)
        {
            results.Add((passed ? "PASS " : "FAIL ") + name);
            System.IO.File.WriteAllText("/tmp/sacreddrum-progress-checks.txt", string.Join("\n", results));
        }
        private static async Task Wait(float seconds)
        {
            float end = Time.unscaledTime + seconds;
            int firstFrame = Time.frameCount;
            while (Time.frameCount == firstFrame || Time.unscaledTime < end)
            {
                if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play Mode stopped");
                await Task.Delay(10);
            }
        }
        private static async Task Until(Func<bool> condition, float timeout = 12)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) throw new TimeoutException(Stage);
                await Wait(.02f);
            }
        }
        private static void Place(Vector2 position)
        {
            body.position = position;
            body.transform.position = position;
            body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }
        private static void Keys(params Key[] keys) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
        private static async Task Interact()
        {
            Keys(Key.E);
            await Wait(.08f);
            Keys();
            await Wait(.08f);
        }
        private static void Begin()
        {
            Running = true;
            results.Clear();
            oldEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
            Cache();
        }
        private static void End(string report)
        {
            Keys();
            InputSystem.settings.editorInputBehaviorInPlayMode = oldEditorInput;
            InputSystem.settings.backgroundBehavior = oldBackground;
            Running = false;
            Stage = "Finished";
            System.IO.File.WriteAllText(report, string.Join("\n", results));
            Debug.Log(string.Join("\n", results));
        }

        [MenuItem("SacredDrum/LDtk Level 1/Check lives and objectives in Play Mode")]
        public static async void Run()
        {
            if (!EditorApplication.isPlaying || Running) return;
            Begin();
            try
            {
                Stage = "initial state";
                Check("starts with 3 lives and 3 health", manager.LivesLeft == 3 && player.CurrentHealth == 3);
                Check("starts without key and with closed gate", !manager.HasKey && !manager.GateOpen && !manager.OpenGate());
                var stones = player.GetComponent<ThrowingStone>();
                Vector2 spawn = player.transform.position;
                Vector2 deathPoint = new Vector2(10.5f, -31.5f);
                // Keep ambient claws out of the death fixtures. Map relocation tests remain separate.
                foreach (var ai in Object.FindObjectsByType<ScarecrowPatrol>())
                    if (Vector2.Distance(ai.transform.position, deathPoint) < 8f) ai.PauseFor(60f);
                Place(deathPoint);
                await Wait(.9f);
                Stage = "death before checkpoint";
                player.TakeDamage(99);
                player.TakeDamage(99);
                Check("first death decrements only once: 3 to 2", manager.LivesLeft == 2 && manager.State == LevelState.Respawning);
                Check("dead player cannot move, attack or throw", !player.GetComponent<PlayerController>().CanControl &&
                    !player.GetComponent<PlayerCombat>().TryAttack() && !stones.TryThrow());
                await Wait(.75f);
                Check("without checkpoint returns to original spawn", player.CurrentHealth == 3 && Vector2.Distance(body.position, spawn) < .1f);
                Check("respawn protection blocks immediate damage", manager.LivesLeft == 2 && player.CurrentHealth == 3);

                Stage = "checkpoint interaction";
                var lamp = Object.FindObjectsByType<Lamp>().OrderBy(l => Vector2.Distance(l.transform.position, new Vector2(24.5f,-19.5f))).First();
                Place(lamp.transform.position);
                await Wait(.1f);
                await Interact();
                Check("real E saves lamp checkpoint", manager.ActiveLamp == lamp && lamp.IsLit && Vector2.Distance(player.CheckpointPosition, lamp.transform.position) < .01f);
                await Interact();
                Check("repeated E does not add progress or lives", manager.LitLamps == 1 && manager.LivesLeft == 2);
                await Wait(.9f);
                player.TakeDamage(99);
                Check("lamp is a safe resting area", player.CurrentHealth == 3 && manager.LivesLeft == 2);

                Stage = "key and inventory";
                var key = Object.FindAnyObjectByType<LevelKey>();
                Place(key.transform.position);
                await Wait(.12f);
                Check("key picked up through real trigger", manager.HasKey && !key.gameObject.activeSelf);
                Check("key cannot be collected twice", !manager.CollectKey());
                stones.TryThrow();
                int stonesLeft = stones.StonesLeft;
                var enemy = Object.FindObjectsByType<EnemyHealth>().First();
                enemy.TakeDamage(99, Vector2.right);
                await Wait(1.15f);
                int alive = Object.FindObjectsByType<EnemyHealth>().Length;
                Place(deathPoint);
                await Wait(.9f);
                cycle.period = 2f;
                cycle.warningSeconds = 2f;
                cycle.RestartTimer();
                Check("death fixture occurs during warning", cycle.IsWarning && !cycle.IsChanging);
                player.TakeDamage(99);
                Check("second death: 2 to 1", manager.LivesLeft == 1);
                await Wait(.75f);
                cycle.period = 90f;
                cycle.warningSeconds = 5f;
                cycle.RestartTimer();
                Check("saved lamp respawn restores all health", player.CurrentHealth == 3 && Vector2.Distance(body.position, lamp.transform.position) < .1f);
                Check("respawn keeps key, lamps, stones and defeated enemies", manager.HasKey && manager.LitLamps == 1 && stones.StonesLeft == stonesLeft && Object.FindObjectsByType<EnemyHealth>().Length == alive);
                Place(deathPoint);
                player.TakeDamage(99);
                Check("0.8 second respawn immunity rejects damage outside safe zone", player.CurrentHealth == 3);
                await Wait(.9f);

                Stage = "death during map transition";
                cycle.period = 1f;
                cycle.warningSeconds = .4f;
                cycle.RestartTimer();
                await Until(() => cycle.IsChanging, 20);
                player.TakeDamage(99);
                Check("third death: 1 to 0 during transition", manager.LivesLeft == 0 && manager.State == LevelState.Respawning);
                await Until(() => manager.State == LevelState.GameOver);
                Check("transition finishes before Game Over", !cycle.IsChanging && cycle.ChangeCount > 0);
                Check("zero lives never auto-respawn", player.IsDead && manager.LivesLeft == 0 && Time.timeScale == 0);
                Check("third death unlocks same-region hint", DeathHints.CountAt(deathPoint) >= 3 && DeathHints.UnlockedCount > 0);
                int changes = cycle.ChangeCount;
                var trap = Object.FindObjectsByType<HazardTrap>().First();
                Quaternion rotation = trap.transform.rotation;
                await Wait(.3f);
                Check("terminal state freezes traps and map", cycle.ChangeCount == changes && Quaternion.Angle(trap.transform.rotation, rotation) < .01f);
                Check("terminal state rejects actions", !stones.TryThrow() && !player.GetComponent<PlayerCombat>().TryAttack() && !manager.OpenGate());
                var ui = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
                Check("Game Over panel visible with replay button", ui.Q("result").resolvedStyle.display == DisplayStyle.Flex && ui.Q<Button>("restart") != null);

                Stage = "restart from UI";
                Level1Manager previous = manager;
                await ClickRestart();
                await Until(() => Level1Manager.Instance != null && Level1Manager.Instance != previous);
                await Wait(.15f);
                Cache();
                Check("restart resets health, lives, key, lamps, enemies and stones", player.CurrentHealth == 3 && manager.LivesLeft == 3 && !manager.HasKey && !manager.GateOpen && manager.LitLamps == 0 && Object.FindObjectsByType<EnemyHealth>().Length == 5 && player.GetComponent<ThrowingStone>().StonesLeft == 3);
                Check("restart restores layout A and 90 second timer", cycle.CurrentLayout == 0 && cycle.ChangeCount == 0 && cycle.period == 90 && cycle.Remaining > 85 && Time.timeScale == 1);
                Check("restart preserves unlocked hints in this session", DeathHints.CountAt(deathPoint) >= 3);
                await Wait(.1f);
                Check("fireflies visible near previously failed area", Object.FindAnyObjectByType<DeathHintView>().IsShowing);

                Stage = "win sequence";
                var gate = Object.FindAnyObjectByType<LockedGate>();
                Place((Vector2)gate.transform.position + Vector2.left * 2f);
                await Wait(.1f);
                await Interact();
                Check("gate rejects real E before key", !manager.GateOpen && gate.GetComponent<Collider2D>().enabled);
                Place(Object.FindAnyObjectByType<LevelKey>().transform.position);
                await Wait(.12f);
                Place((Vector2)gate.transform.position + Vector2.left * 2f);
                await Wait(.12f);
                await Interact();
                Check("real E opens gate after key", manager.HasKey && manager.GateOpen && !gate.GetComponent<Collider2D>().enabled);
                Place(Object.FindAnyObjectByType<DrumFragment>().transform.position);
                await Wait(.12f);
                Check("reward trigger wins and pauses gameplay", manager.State == LevelState.Won && manager.FragmentCollected && Time.timeScale == 0);
                manager.CollectFragment();
                Check("win is idempotent", manager.State == LevelState.Won && manager.LivesLeft == 3);
            }
            catch (Exception error) { Check("exception " + Stage + ": " + error, false); }
            finally { End("/tmp/sacreddrum-progress-checks.txt"); }
        }

        private static async Task ClickRestart()
        {
            var document = Object.FindAnyObjectByType<UIDocument>();
            var button = document.rootVisualElement.Q<Button>("restart");
            Vector2 center = button.worldBound.center;
            float scale = Screen.width / document.rootVisualElement.worldBound.width;
            var mouse = new MouseState { position = new Vector2(center.x * scale, Screen.height - center.y * scale) };
            InputSystem.QueueStateEvent(Mouse.current, mouse);
            await Wait(.1f);
            mouse = mouse.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left);
            InputSystem.QueueStateEvent(Mouse.current, mouse);
            await Wait(.1f);
            InputSystem.QueueStateEvent(Mouse.current, mouse.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, false));
            await Wait(.15f);
        }
    }
}
