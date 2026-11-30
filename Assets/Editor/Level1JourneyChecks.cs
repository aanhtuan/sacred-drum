using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SacredDrum.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace SacredDrum.EditorTools
{
    // An automated keyboard playthrough, not a substitute for human difficulty feedback.
    public static class Level1JourneyChecks
    {
        private static readonly List<string> results = new List<string>();
        public static bool Running { get; private set; }
        public static string Stage { get; private set; }
        private static PlayerController player;
        private static Level1Manager manager;
        private static MapCycle cycle;
        private static float nextAttack;
        private static readonly Vector3Int[] steps = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
        private static void Check(string name, bool passed)
        {
            results.Add((passed ? "PASS " : "FAIL ") + name);
            System.IO.File.WriteAllText("/tmp/sacreddrum-journey-checks.txt", string.Join("\n", results));
        }
        private static async Task Wait(float seconds)
        {
            float until = Time.unscaledTime + seconds;
            int firstFrame = Time.frameCount;
            while (Time.frameCount == firstFrame || Time.unscaledTime < until)
            {
                if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play Mode stopped");
                await Task.Delay(10);
            }
        }
        private static void Keys(params Key[] keys) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
        private static async Task Interact()
        {
            Keys(Key.E); await Wait(.1f); Keys(); await Wait(.1f);
        }

        [MenuItem("SacredDrum/LDtk Level 1/Play full journey with two real map cycles")]
        public static async void Run()
        {
            if (Running || !EditorApplication.isPlaying) return;
            Running = true;
            results.Clear();
            var oldInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            var oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
            try
            {
                player = Object.FindAnyObjectByType<PlayerController>();
                manager = Level1Manager.Instance;
                cycle = Object.FindAnyObjectByType<MapCycle>();
                Check("authored 90 second period with 5 second warning", cycle.period == 90 && cycle.warningSeconds == 5 && Time.timeScale == 1);
                Stage = "activate starting lamp";
                await Interact();
                Check("starting lamp activated through E", manager.ActiveLamp != null);
                Stage = "wait for two full 90 second cycles";
                float start = Time.time;
                int count = cycle.ChangeCount;
                float deadline = Time.realtimeSinceStartup + 250;
                while (cycle.ChangeCount < count + 2)
                {
                    if (Time.realtimeSinceStartup > deadline) throw new TimeoutException(Stage);
                    await Wait(.25f);
                }
                Check("two automatic changes at normal time scale", cycle.ChangeCount >= count + 2 && Time.time - start >= 170 && Time.timeScale == 1);
                Check("two cycles return to A without losing checkpoint", cycle.CurrentLayout == 0 && manager.ActiveLamp != null);
                var walls = cycle.layouts[cycle.CurrentLayout].collision;
                Check("all enemies remain outside walls after two cycles", Object.FindObjectsByType<ScarecrowPatrol>().All(e => !MapNavigation.IsSolid(walls, walls.WorldToCell(e.transform.position))));

                foreach (var point in new[] { new Vector2(24.5f,-19.5f), new Vector2(37.5f,-20.5f), new Vector2(15.5f,-11.5f) })
                {
                    Stage = "walk to lamp " + point;
                    await WalkTo(point, 110);
                    await Interact();
                    Check("walked to and saved lamp " + point, manager.ActiveLamp != null && Vector2.Distance(manager.ActiveLamp.transform.position, point) < .1f);
                }
                Stage = "walk to key";
                var key = Object.FindAnyObjectByType<LevelKey>();
                await WalkTo(key.transform.position, 110);
                Check("key acquired during keyboard playthrough", manager.HasKey);
                Stage = "walk to purple gate";
                var gate = Object.FindAnyObjectByType<LockedGate>();
                await WalkTo((Vector2)gate.transform.position + Vector2.left * 2f, 110);
                await Interact();
                Check("gate opened during keyboard playthrough", manager.GateOpen);
                Stage = "walk into safe room and collect fragment";
                await WalkTo(Object.FindAnyObjectByType<DrumFragment>().transform.position, 20);
                Check("keyboard playthrough reaches win", manager.State == LevelState.Won && manager.FragmentCollected);
                Check("survived with remaining lives", manager.LivesLeft > 0);
            }
            catch (Exception error) { Check("exception at " + Stage + ": " + error, false); }
            finally
            {
                Keys();
                InputSystem.settings.editorInputBehaviorInPlayMode = oldInput;
                InputSystem.settings.backgroundBehavior = oldBackground;
                Running = false;
                Stage = "Finished";
                System.IO.File.WriteAllText("/tmp/sacreddrum-journey-checks.txt", string.Join("\n", results));
                Debug.Log(string.Join("\n", results));
            }
        }

        private static async Task WalkTo(Vector2 goal, float timeout)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (Vector2.Distance(player.transform.position, goal) > .22f)
            {
                if (manager.State == LevelState.Won) return;
                if (manager.State == LevelState.GameOver) throw new InvalidOperationException("Out of lives");
                if (Time.realtimeSinceStartup > deadline) throw new TimeoutException(Stage + " at " + player.transform.position);
                if (!Level1Manager.CanPlay || cycle.IsChanging || cycle.IsWarning)
                {
                    Keys(); await Wait(.1f); continue;
                }
                var path = FindSafePath(goal);
                if (path.Count == 0) { Keys(); await Wait(.15f); continue; }
                Vector2 next = path[0];
                Vector2 delta = next - (Vector2)player.transform.position;
                if (delta.magnitude < .14f && path.Count > 1) delta = path[1] - (Vector2)player.transform.position;
                Key direction = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? (delta.x > 0 ? Key.D : Key.A) : (delta.y > 0 ? Key.W : Key.S);
                bool nearby = Object.FindObjectsByType<EnemyHealth>().Any(e => !e.IsDead && Vector2.Distance(e.transform.position, player.transform.position) < 1.5f);
                if (nearby && Time.time >= nextAttack)
                {
                    Keys(direction, Key.LeftShift, Key.J);
                    nextAttack = Time.time + .7f;
                }
                else Keys(direction, Key.LeftShift);
                await Wait(.035f);
            }
            Keys();
            await Wait(.08f);
        }

        private static List<Vector2> FindSafePath(Vector2 goal)
        {
            Tilemap map = cycle.layouts[cycle.CurrentLayout].collision;
            Vector3Int start = map.WorldToCell(player.transform.position);
            Vector3Int end = map.WorldToCell(goal);
            var blocked = new HashSet<Vector3Int>();
            // Prefer the safe alternate lane beside spikes/saws; wait out active dragon breath.
            foreach (var trap in Object.FindObjectsByType<HazardTrap>()) blocked.Add(map.WorldToCell(trap.transform.position));
            var fires = Object.FindObjectsByType<DragonFire>();
            var parent = new Dictionary<Vector3Int, Vector3Int> { [start] = start };
            var queue = new Queue<Vector3Int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Vector3Int cell = queue.Dequeue();
                if (cell == end) break;
                foreach (var step in steps)
                {
                    Vector3Int next = cell + step;
                    if (!map.cellBounds.Contains(next) || parent.ContainsKey(next) || MapNavigation.IsSolid(map, next) || blocked.Contains(next)) continue;
                    Vector2 point = map.GetCellCenterWorld(next);
                    if (fires.Any(fire => fire.IsFiring && fire.Covers(point))) continue;
                    parent[next] = cell;
                    queue.Enqueue(next);
                }
            }
            var result = new List<Vector2>();
            if (!parent.ContainsKey(end)) return result;
            for (Vector3Int cell = end; cell != start; cell = parent[cell]) result.Add(map.GetCellCenterWorld(cell));
            result.Reverse();
            if (result.Count == 0) result.Add(goal);
            return result;
        }
    }
}
