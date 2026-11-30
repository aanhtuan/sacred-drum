using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using SacredDrum.Gameplay;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SacredDrum.EditorTools
{
    // Uses temporary fixtures in Play Mode. Stop afterwards to restore the saved scene.
    public static class Level1DetectionChecks
    {
        public static bool Running { get; private set; }
        private static readonly List<string> results = new List<string>();
        private static readonly BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private static ScarecrowPatrol enemy;
        private static PlayerHealth player;
        private static readonly Vector2 origin = new Vector2(-10, -10);

        private static void Check(string name, bool passed)
        {
            results.Add((passed ? "PASS " : "FAIL ") + name);
            System.IO.File.WriteAllText("/tmp/sacreddrum-detection-checks.txt", string.Join("\n", results));
        }

        private static async Task Wait(float seconds)
        {
            float until = Time.time + seconds;
            int frame = Time.frameCount;
            while (Time.frameCount == frame || Time.time < until)
            {
                if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play Mode stopped.");
                await Task.Delay(10);
            }
        }

        private static void Place(Component item, Vector2 position)
        {
            var body = item.GetComponent<Rigidbody2D>();
            body.position = position;
            body.transform.position = position;
            body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }

        private static void Reset(Vector2 enemyPosition, Vector2 playerPosition, Vector2 home)
        {
            enemy.SetRoute(new[] { home, home + Vector2.down });
            Place(enemy, enemyPosition);
            Place(player, playerPosition);
            player.GetComponent<PlayerStealth>().SetHidden(false);
        }

        private static bool Chasing() => (float)typeof(ScarecrowPatrol).GetField("chaseUntil", fields).GetValue(enemy) > Time.time;

        [MenuItem("SacredDrum/LDtk Level 1/Check enemy detection in Play Mode")]
        public static async void Run()
        {
            if (Running || !EditorApplication.isPlaying) return;
            Running = true;
            results.Clear();
            try
            {
                player = Object.FindAnyObjectByType<PlayerHealth>();
                var cycle = Object.FindAnyObjectByType<MapCycle>();
                cycle.period = 300;
                cycle.RestartTimer();
                var enemies = Object.FindObjectsByType<ScarecrowPatrol>();
                enemy = Object.Instantiate(enemies[0], origin, Quaternion.identity);
                enemy.name = "DetectionFixture";
                foreach (var other in enemies) other.gameObject.SetActive(false);
                foreach (var fire in Object.FindObjectsByType<DragonFire>()) fire.enabled = false;
                foreach (var trap in Object.FindObjectsByType<HazardTrap>()) trap.gameObject.SetActive(false);
                await Wait(.1f);

                Reset(origin, origin + Vector2.up * 2, origin + Vector2.down * 8);
                await Wait(.15f);
                Check("nearby player detected beyond old home limit", Chasing());
                Check("moves toward visible player instead of reversing to home", enemy.GetComponent<Rigidbody2D>().linearVelocity.y > 0);

                Reset(origin, origin + Vector2.up * 7, origin);
                await Wait(.1f);
                Check("player outside sight range is not detected", !Chasing());

                Reset(origin, origin + Vector2.up * 2, origin);
                var wall = new GameObject("SightFixtureWall");
                wall.transform.position = origin + Vector2.up;
                wall.AddComponent<BoxCollider2D>().size = new Vector2(2, .2f);
                Physics2D.SyncTransforms();
                await Wait(.1f);
                Check("solid wall blocks detection", !Chasing());
                Object.DestroyImmediate(wall);

                Reset(origin, origin + Vector2.up * 2, origin);
                player.GetComponent<PlayerStealth>().SetHidden(true);
                await Wait(.1f);
                Check("hidden player is not detected", !Chasing());

                Reset(origin, origin + Vector2.up * 2, origin);
                var rest = new GameObject("SightFixtureRest");
                rest.transform.position = player.transform.position;
                rest.AddComponent<SafeZone>();
                await Wait(.1f);
                Check("safe resting area still prevents detection", !Chasing());
                Object.DestroyImmediate(rest);

                Reset(origin, origin + Vector2.up * 2, origin);
                await Wait(.1f);
                Vector2 lastSeen = player.transform.position;
                player.GetComponent<PlayerStealth>().SetHidden(true);
                Place(player, origin + Vector2.left * 3);
                await Wait(1.6f);
                var goal = (Vector2)typeof(ScarecrowPatrol).GetField("pathGoal", fields).GetValue(enemy);
                Check("lost player is searched at last seen position", Vector2.Distance(goal, lastSeen) < .1f);
                await Wait(1.7f);
                Check("chase expires after losing sight", !Chasing());

                Reset(origin, origin + Vector2.up * .9f, origin + Vector2.down * 8);
                player.Respawn();
                Place(player, origin + Vector2.up * .9f);
                await Wait(.85f);
                int hp = player.CurrentHealth;
                await Wait(1.2f);
                Check("nearby enemy can land a claw beyond old home limit", player.CurrentHealth < hp);
                Place(player, origin + Vector2.right * 20);

                // Recreate the upper corridor and route after layout B is applied.
                typeof(MapCycle).GetMethod("Apply", fields).Invoke(cycle, new object[] { 1 });
                Reset(new Vector2(33.5f, -8.5f), new Vector2(33.5f, -6.5f), new Vector2(31.5f, -13.5f));
                await Wait(.2f);
                Check("upper corridor has clear line of sight", CombatSight.IsClear(enemy.transform.position, player.transform.position, enemy.gameObject, player.gameObject));
                Check("detects nearby player after layout changes patrol origin", Chasing());
                Check("chases upward in real corridor after layout change", enemy.GetComponent<Rigidbody2D>().linearVelocity.y > 0);
            }
            catch (Exception error) { Check("exception " + error, false); }
            finally
            {
                Running = false;
                Debug.Log("Level 1 detection\n" + string.Join("\n", results));
            }
        }
    }
}
