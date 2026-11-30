using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SacredDrum.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SacredDrum.EditorTools
{
    public static class Level1MovementChecks
    {
        private static bool running;
        private static readonly List<string> results = new List<string>();
        private static void Check(string name, bool pass) => results.Add((pass ? "PASS " : "FAIL ") + name);
        private static async Task NextPhysics()
        {
            float before = Time.fixedTime;
            while (Time.fixedTime == before)
            {
                if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play Mode stopped.");
                await Task.Delay(1);
            }
        }
        [MenuItem("SacredDrum/LDtk Level 1/Check continuous movement in Play Mode")]
        public static async void Run()
        {
            if (!EditorApplication.isPlaying || running) return;
            running = true;
            results.Clear();
            try
            {
                var cycle = UnityEngine.Object.FindAnyObjectByType<MapCycle>();
                cycle.period = 300;
                cycle.RestartTimer();
                var player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
                player.GetComponent<Rigidbody2D>().position = new Vector2(-10, -10);
                player.transform.position = new Vector2(-10, -10);
                foreach (var enemy in cycle.enemyRoutes) enemy.enemy.gameObject.SetActive(false);
                foreach (var fire in UnityEngine.Object.FindObjectsByType<DragonFire>()) fire.enabled = false;
                foreach (var trap in UnityEngine.Object.FindObjectsByType<HazardTrap>()) trap.gameObject.SetActive(false);
                var test = UnityEngine.Object.Instantiate(cycle.enemyRoutes[2].enemy, new Vector2(17.5f, -23.5f), Quaternion.identity);
                test.gameObject.SetActive(true);
                var route = new[] { new Vector2(17.5f,-23.5f), new Vector2(21.5f,-23.5f), new Vector2(21.5f,-21.5f) };
                test.SetRoute(route);
                var body = test.GetComponent<Rigidbody2D>();
                int samples = 0, stalls = 0, backtracks = 0;
                var pointField = typeof(ScarecrowPatrol).GetField("point",System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                int previousPoint = -1;
                float turningUntil = 0;
                var reached = new bool[route.Length];
                float end = Time.time + 10;
                await NextPhysics();
                while (Time.time < end)
                {
                    await NextPhysics();
                    for (int i = 0; i < route.Length; i++) if (Vector2.Distance(body.position,route[i]) < .2f) reached[i] = true;
                    int point = (int)pointField.GetValue(test);
                    if (point != previousPoint) { previousPoint = point; turningUntil = Time.time + .15f; }
                    if (Time.time < turningUntil) continue;
                    samples++;
                    if (body.linearVelocity.magnitude < .1f) stalls++;
                    if (Vector2.Dot(body.linearVelocity, route[point] - body.position) < -.1f) backtracks++;
                }
                Check("physics interpolation enabled", body.interpolation == RigidbodyInterpolation2D.Interpolate);
                Check("patrol crosses straight section and corner", reached.All(value => value));
                Check("no stops between patrol steps", samples > 100 && stalls == 0);
                Check("no direction reversal before patrol target", backtracks == 0);
                results.Add("MEASURE samples=" + samples + " stalls=" + stalls + " backtracks=" + backtracks);

                var navigation = MapNavigation.Instance;
                var path = new List<Vector2>(2048);
                navigation.FindPath(new Vector2(17.5f,-23.5f),new Vector2(41.5f,-5.5f),path);
                long before = GC.GetAllocatedBytesForCurrentThread();
                var timer = System.Diagnostics.Stopwatch.StartNew();
                long stopwatchBytes = GC.GetAllocatedBytesForCurrentThread() - before;
                for (int i = 0; i < 100; i++) navigation.FindPath(new Vector2(17.5f,-23.5f),new Vector2(41.5f,-5.5f),path);
                timer.Stop();
                long allocated = GC.GetAllocatedBytesForCurrentThread() - before - stopwatchBytes;
                Check("reused path search has no managed allocations", allocated == 0);
                Check("path reaches safe room without solid cells", path.Count > 0 && path.Last() == new Vector2(41.5f,-5.5f) && path.All(p => !MapNavigation.IsSolid(navigation.Walls,navigation.Walls.WorldToCell(p))));
                results.Add("MEASURE 100 searches=" + timer.Elapsed.TotalMilliseconds.ToString("F2") + " ms; allocated=" + allocated + " bytes (Editor)");
                foreach (var layout in cycle.layouts)
                {
                    var road = layout.layers.SelectMany(g => g.GetComponentsInChildren<Tilemap>()).First(m => m != layout.collision && m != layout.walls);
                    var cells = new HashSet<Vector3Int>();
                    foreach (var cell in road.cellBounds.allPositionsWithin) if (road.HasTile(cell)) cells.Add(cell);
                    var seen = new HashSet<Vector3Int>();
                    var queue = new Queue<Vector3Int>();
                    queue.Enqueue(road.WorldToCell(new Vector2(5.5f,-32.5f)));
                    while (queue.Count > 0)
                    {
                        var cell = queue.Dequeue();
                        if (!cells.Contains(cell) || MapNavigation.IsSolid(layout.collision,cell) || !seen.Add(cell)) continue;
                        foreach (var step in new[] {Vector3Int.up,Vector3Int.down,Vector3Int.left,Vector3Int.right}) queue.Enqueue(cell+step);
                    }
                    Check(road.transform.parent.name + " all rendered roads connected", seen.Count == cells.Count);
                    Check(road.transform.parent.name + " all lamps/checkpoint on connected road", UnityEngine.Object.FindObjectsByType<Lamp>().All(lamp => seen.Contains(road.WorldToCell(lamp.transform.position))));
                }
            }
            catch (Exception error) { results.Add("FAIL exception " + error); }
            finally
            {
                running = false;
                string report = string.Join("\n",results);
                System.IO.File.WriteAllText("/tmp/sacreddrum-movement-checks.txt",report);
                Debug.Log("Level 1 continuous movement\n" + report);
            }
        }
    }
}
