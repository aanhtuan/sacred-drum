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

namespace SacredDrum.EditorTools
{
    public static class Level1MapCycleChecks
    {
        private static bool running;
        private static readonly List<string> results = new List<string>();
        private static void Check(string name, bool pass) => results.Add((pass ? "PASS " : "FAIL ") + name);
        private static async Task Wait(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play Mode stopped.");
                await Task.Delay(10);
            }
        }
        private static void Place(Rigidbody2D body, Vector2 position)
        {
            body.position = position;
            body.transform.position = position;
            body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }
        private static void Key(params Key[] keys) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
        [MenuItem("SacredDrum/LDtk Level 1/Check fire and map cycle in Play Mode")]
        public static async void Run()
        {
            if (!EditorApplication.isPlaying || running) return;
            running = true;
            results.Clear();
            var settings = InputSystem.settings;
            var oldEditorInput = settings.editorInputBehaviorInPlayMode;
            var oldBackground = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
            try
            {
                var cycle = UnityEngine.Object.FindAnyObjectByType<MapCycle>();
                cycle.period = 90;
                cycle.RestartTimer();
                var player = UnityEngine.Object.FindAnyObjectByType<PlayerHealth>();
                var body = player.GetComponent<Rigidbody2D>();
                foreach (var route in cycle.enemyRoutes)
                {
                    route.enemy.enabled = false;
                    Place(route.enemy.GetComponent<Rigidbody2D>(), route.routeA[0]);
                }
                Place(body, new Vector2(-10, -10));
                await Wait(.9f);
                var fire = UnityEngine.Object.FindObjectsByType<DragonFire>().First();
                fire.enabled = false;
                fire.restTime = .8f;
                fire.warningTime = .6f;
                fire.activeTime = 1;
                fire.enabled = true;
                Check("fire starts with a safe rest", !fire.IsFiring);
                await Wait(.9f);
                Check("warning before damage", fire.IsWarning && !fire.IsFiring && !fire.GetComponents<BoxCollider2D>().Any(c => c.enabled));
                await Wait(.6f);
                Check("breath covers full doorway with physical barrier", fire.IsFiring && fire.length == 3 && fire.GetComponents<BoxCollider2D>().Any(c => !c.isTrigger && c.enabled));
                Check("breath has layered visual effect", fire.GetComponentsInChildren<LineRenderer>().Count(l => l.enabled) >= 3);
                player.Respawn();
                // Remove respawn invulnerability before testing the next breath.
                Place(body, new Vector2(-10, -10));
                await Wait(.9f);
                while (fire.IsFiring) await Wait(.02f);
                while (!fire.IsFiring) await Wait(.02f);
                Place(body, fire.Mouth + fire.direction * 1.5f + Vector2.down * .9f);
                int hp = player.CurrentHealth;
                Key(UnityEngine.InputSystem.Key.W);
                await Wait(.25f);
                Key();
                Check("active breath damages on real contact", player.CurrentHealth == hp - 20);
                Check("active breath stops crossing", body.position.y < fire.Mouth.y - .4f);
                Place(body, new Vector2(-10, -10));
                while (fire.IsFiring) await Wait(.02f);
                Place(body, fire.Mouth + fire.direction * 1.5f + Vector2.down * .9f);
                await Wait(.25f);
                Key(UnityEngine.InputSystem.Key.W);
                await Wait(.3f);
                Key();
                Check("can cross doorway after breath stops", body.position.y > fire.Mouth.y - .35f);
                results.Add("MEASURE crossing y=" + body.position.y + "; fire y=" + fire.Mouth.y + "; input=" + player.GetComponent<PlayerController>().MoveInput + "; stunned=" + player.GetComponent<PlayerController>().IsStunned);

                foreach (var f in UnityEngine.Object.FindObjectsByType<DragonFire>(FindObjectsInactive.Include)) f.enabled = false;
                Place(body, new Vector2(10.5f, -27.5f));
                cycle.period = 3;
                cycle.warningSeconds = 1;
                cycle.RestartTimer();
                int version = MapNavigation.Instance.Version;
                await Wait(2.2f);
                Check("timer announces change and marks closing cells", cycle.IsWarning && GameObject.Find("ClosingCellWarning") != null);
                await Wait(1);
                Check("occupied closing gate postpones transition", cycle.ChangeCount == 0 && cycle.WaitingForPlayer);
                Place(body, new Vector2(5.5f, -32.5f));
                await Wait(1);
                Check("automatic A to B transition completes", cycle.CurrentLayout == 1 && cycle.ChangeCount == 1);
                Check("wall collision toggles together", !cycle.layouts[0].collision.GetComponent<Collider2D>().enabled && cycle.layouts[1].collision.GetComponent<Collider2D>().enabled);
                Check("phase props and traps switch together", !cycle.layouts[0].details.activeSelf && cycle.layouts[1].details.activeSelf && UnityEngine.Object.FindObjectsByType<DragonFire>().Length == 3);
                Check("navigation uses the new collision grid", MapNavigation.Instance.Walls == cycle.layouts[1].collision && MapNavigation.Instance.Version > version);
                var ai = cycle.enemyRoutes[0].enemy;
                var routeField = typeof(ScarecrowPatrol).GetField("worldRoute", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Check("patrol route changes to layout B", ((Vector2[])routeField.GetValue(ai)).SequenceEqual(cycle.enemyRoutes[0].routeB));
                var a = cycle.layouts[0].collision;
                var b = cycle.layouts[1].collision;
                bool sameRoom = true;
                for (int y = 27; y < 36; y++) for (int x = 37; x < 48; x++)
                    if (a.GetColliderType(new Vector3Int(x, y, 0)) != b.GetColliderType(new Vector3Int(x, y, 0))) sameRoom = false;
                Check("purple room collision unchanged", sameRoom);
                Check("old gate closes and new gate opens", MapNavigation.IsSolid(b, b.WorldToCell(new Vector2(10.5f, -27.5f))) && !MapNavigation.IsSolid(b, b.WorldToCell(new Vector2(27.5f, -27.5f))));
                Place(ai.GetComponent<Rigidbody2D>(), new Vector2(27.5f, -27.5f));
                ai.enabled = true;
                cycle.RestartTimer();
                await Wait(4.5f);
                Check("B to A repeats automatically", cycle.CurrentLayout == 0 && cycle.ChangeCount == 2);
                Check("enemy leaves future wall safely", !MapNavigation.IsSolid(a, a.WorldToCell(ai.transform.position)));
                Check("patrol route restores with layout A", ((Vector2[])routeField.GetValue(ai)).SequenceEqual(cycle.enemyRoutes[0].routeA));
                Check("both layouts keep objectives reachable", Reachable(a) && Reachable(b));
                cycle.period = 90;
                cycle.warningSeconds = 5;
                cycle.RestartTimer();
            }
            catch (Exception error) { results.Add("FAIL exception " + error); }
            finally
            {
                settings.editorInputBehaviorInPlayMode = oldEditorInput;
                settings.backgroundBehavior = oldBackground;
                Key();
                running = false;
                string report = string.Join("\n", results);
                System.IO.File.WriteAllText("/tmp/sacreddrum-map-cycle-checks.txt", report);
                Debug.Log("Level 1 map cycle checks\n" + report);
            }
        }
        private static bool Reachable(Tilemap map)
        {
            var start = map.WorldToCell(new Vector2(5.5f, -32.5f));
            var seen = new HashSet<Vector3Int> { start };
            var queue = new Queue<Vector3Int>(); queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var step in new[] { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right })
                {
                    var next = cell + step;
                    if (!map.cellBounds.Contains(next) || MapNavigation.IsSolid(map, next) || !seen.Add(next)) continue;
                    queue.Enqueue(next);
                }
            }
            return UnityEngine.Object.FindObjectsByType<Lamp>().Select(lamp => (Vector2)lamp.transform.position)
                .Concat(UnityEngine.Object.FindObjectsByType<LevelKey>(FindObjectsInactive.Include).Select(key => (Vector2)key.transform.position))
                .Concat(new[] { new Vector2(41.5f,-5.5f), new Vector2(44.5f,-5.5f) })
                .All(p => seen.Contains(map.WorldToCell(p)));
        }
    }
}
