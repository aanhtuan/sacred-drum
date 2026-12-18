using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using SacredDrum.Gameplay;

namespace SacredDrum.EditorTools
{
    // Runs only in Play Mode. Stop Play Mode afterwards to restore the saved scene.
    public static class Level1CombatChecks
    {
        private static readonly List<string> results = new List<string>();
        private static bool running;
        private static void Check(string name, bool passed) => results.Add((passed ? "PASS " : "FAIL ") + name);
        private static void Place(Rigidbody2D body, Vector2 position)
        {
            body.position = position;
            body.transform.position = position;
            body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }
        private static async Task Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play Mode stopped during checks.");
                await Task.Delay(10);
            }
        }
        [MenuItem("SacredDrum/LDtk Level 1/Check combat in Play Mode")]
        public static async void Run()
        {
            if (!EditorApplication.isPlaying || running) return;
            running = true;
            results.Clear();
            // Synthetic input must still reach the game when automation moves editor focus.
            var inputSettings = UnityEngine.InputSystem.InputSystem.settings;
            var editorInput = inputSettings.editorInputBehaviorInPlayMode;
            var backgroundInput = inputSettings.backgroundBehavior;
            inputSettings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            inputSettings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
            try
            {
                var player = UnityEngine.Object.FindAnyObjectByType<PlayerHealth>();
                var movement = player.GetComponent<PlayerController>();
                var combat = player.GetComponent<PlayerCombat>();
                var body = player.GetComponent<Rigidbody2D>();
                var enemies = UnityEngine.Object.FindObjectsByType<ScarecrowPatrol>()
                    .Select(ai => ai.GetComponent<EnemyHealth>()).ToArray();

                foreach (var ai in UnityEngine.Object.FindObjectsByType<ScarecrowPatrol>()) ai.enabled = false;
                foreach (var rat in UnityEngine.Object.FindObjectsByType<FieldForager>())
                {
                    rat.enabled = false;
                    rat.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
                }
                foreach (var e in enemies) e.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
                player.Respawn();
                Place(body, new Vector2(-10, -10));
                // Clone the configured enemies into an empty test area to avoid map hazards.
                var enemy = UnityEngine.Object.Instantiate(enemies[0], body.position + Vector2.down * .9f, Quaternion.identity);
                var second = UnityEngine.Object.Instantiate(enemies[1], body.position + Vector2.up * 5, Quaternion.identity);
                var attacker = UnityEngine.Object.Instantiate(enemies[2], body.position + Vector2.up * 10, Quaternion.identity);
                // Use the same open field cell as the farm rat fixture, and face the target with input.
                Vector2 origin = new Vector2(4.5f, -31.42f);
                Place(body, origin);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,
                    new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.W));
                await Wait(.08f);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,
                    new UnityEngine.InputSystem.LowLevel.KeyboardState());
                await Wait(.07f);
                Place(body, origin);
                Vector2 direction = movement.LastFacingDirection;
                Place(enemy.GetComponent<Rigidbody2D>(), origin + direction * .9f);
                int before = enemy.CurrentHealth;
                Check("staff accepted", combat.TryAttack());
                await Wait(.2f);
                Check("windup does not deal damage", enemy.CurrentHealth == before);
                await Wait(.32f);
                Check("staff removes 15 HP", enemy.CurrentHealth == before - 15);
                Check("straw fragments spawned", UnityEngine.Object.FindObjectsByType<HitEffect>().Length > 0);
                Check("Minh uses staff animation", player.GetComponent<MinhSpriteAnimation>().CurrentState == "StaffAttack");
                Check("enemy knocked back", Vector2.Distance(enemy.transform.position, origin + direction * .9f) > .1f);
                await Wait(0.5f);
                Place(enemy.GetComponent<Rigidbody2D>(), origin - direction * 2);
                before = enemy.CurrentHealth;
                combat.TryAttack();
                await Wait(0.5f);
                Check("staff misses enemy behind player", enemy.CurrentHealth == before);

                origin = new Vector2(-10, -10);
                Place(body, origin);
                await Wait(0.85f);
                // The real trigger callback must apply damage on contact.
                var trap = UnityEngine.Object.FindObjectsByType<HazardTrap>().First(t => t.name == "SawTrap");
                player.Respawn();
                await Wait(0.85f);
                Place(body, (Vector2)trap.transform.position + Vector2.right * .15f);
                await Wait(0.16f);
                Check("saw trigger damages player", player.CurrentHealth == player.MaxHealth - 20);
                int hp = player.CurrentHealth;
                player.TakeDamage(15, Vector2.right);
                Check("invulnerability rejects immediate second hit", player.CurrentHealth == hp);

                Place(body, origin);
                await Wait(0.9f);
                foreach (string trapName in new[] { "SpikeTrap" })
                {
                    var timedTrap = UnityEngine.Object.FindObjectsByType<HazardTrap>().First(t => t.name == trapName);
                    var trigger = timedTrap.GetComponent<Collider2D>();
                    while (trigger.enabled) await Wait(.02f);
                    Place(body, (Vector2)timedTrap.transform.position + Vector2.right * .15f);
                    int beforeTrap = player.CurrentHealth;
                    while (!trigger.enabled) await Wait(.02f);
                    await Wait(.1f);
                    Check(trapName + " activates and damages on contact", player.CurrentHealth == beforeTrap - 15);
                    Place(body, origin);
                    player.Respawn();
                    Place(body, origin);
                    await Wait(.9f);
                }

                var maps = UnityEngine.Object.FindObjectsByType<Tilemap>();
                var water = maps.First(t => t.transform.parent.name == "Water");
                var walls = maps.First(t => t.transform.parent.name == "Collision");
                Vector3 waterPoint = Vector3.zero;
                int solidWater = 0;
                foreach (var cell in water.cellBounds.allPositionsWithin)
                {
                    if (!water.HasTile(cell)) continue;
                    if (water.HasTile(cell + Vector3Int.left) && water.HasTile(cell + Vector3Int.right)
                        && water.HasTile(cell + Vector3Int.up) && water.HasTile(cell + Vector3Int.down))
                        waterPoint = water.GetCellCenterWorld(cell);
                    if (walls.GetColliderType(walls.WorldToCell(water.GetCellCenterWorld(cell))) != Tile.ColliderType.None) solidWater++;
                }
                Check("all 70 water cells are walkable", solidWater == 0);
                Place(body, waterPoint);
                await Wait(0.12f);
                Check("water detected and slows player", player.GetComponent<WaterWading>().InWater && movement.WaterSpeed < 1);
                EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
                await Wait(.05f);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,
                    new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.D));
                await Wait(0.3f);
                Check("water movement input received", movement.MoveInput.sqrMagnitude > .01f);
                Check("moving in water creates ripples", UnityEngine.Object.FindObjectsByType<WaterRipple>().Length > 0);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,
                    new UnityEngine.InputSystem.LowLevel.KeyboardState());
                Place(body, origin);
                await Wait(0.12f);
                Check("normal speed restored on shore", !player.GetComponent<WaterWading>().InWater && movement.WaterSpeed == 1);

                // Let a real AI choose, telegraph and land a claw attack.
                var aiAttack = attacker.GetComponent<ScarecrowPatrol>();
                Vector2 attackPoint = attacker.transform.position;
                Place(body, attackPoint + Vector2.down * .9f);
                player.Respawn();
                Place(body, attackPoint + Vector2.down * .9f);
                await Wait(0.85f);
                int healthBeforeClaw = player.CurrentHealth;
                aiAttack.enabled = true;
                bool sawWindup = false;
                float windupDeadline = Time.time + .3f;
                while (Time.time < windupDeadline && player.CurrentHealth == healthBeforeClaw)
                {
                    if (attacker.GetComponent<ScarecrowIdleVariation>().CurrentState.StartsWith("Attack"))
                    {
                        sawWindup = true;
                        break;
                    }
                    await Wait(.01f);
                }
                Check("claw has a visible attack animation before damage", sawWindup && player.CurrentHealth == healthBeforeClaw);
                await Wait(0.55f);
                Check("AI claw causes 14 damage", player.CurrentHealth == healthBeforeClaw - 14);
                aiAttack.enabled = false;
                attacker.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
                Place(body, origin);
                await Wait(0.9f);
                player.TakeDamage(15, Vector2.right);
                await Wait(0.07f);
                Check("knockback survives FixedUpdate", body.linearVelocity.x > .1f);
                await Wait(0.9f);

                // Test the engine's dynamic-body contact solver with overlapping enemy bodies.
                Place(enemy.GetComponent<Rigidbody2D>(), origin + Vector2.up * 1.5f);
                Place(second.GetComponent<Rigidbody2D>(), origin + new Vector2(.15f, 1.5f));
                await Wait(0.35f);
                Check("enemy colliders separate instead of overlapping", Physics2D.Distance(enemy.GetComponent<Collider2D>(), second.GetComponent<Collider2D>()).distance > -.02f);
                enemy.TakeDamage(enemy.MaxHealth, Vector2.right);
                Check("zero health disables enemy collision", enemy.IsDead && !enemy.GetComponent<Collider2D>().enabled);
                float deathClipDuration = enemy.GetComponent<ScarecrowIdleVariation>().CurrentClipDuration;
                await Wait(Mathf.Max(.2f, deathClipDuration) + .15f);
                Check("dead enemy removed after animation", enemy == null);
                player.Respawn();
                await Wait(2.1f);
                Place(body, origin);
                player.TakeDamage(player.MaxHealth, Vector2.right);
                await Wait(0.85f);
                Check("player death respawns with full health", player.CurrentHealth == 100);

                // The pit must respect respawn protection before dealing a single half-health hit.
                var pit = UnityEngine.Object.FindObjectsByType<FieldFlipPit>().First();
                var pitData = new SerializedObject(pit);
                Vector2 across = pitData.FindProperty("eastWestTravel").boolValue ? Vector2.up : Vector2.right;
                float side = pitData.FindProperty("startOnUpperSide").boolValue ? 1f : -1f;
                Vector2 feetOffset = (Vector2)player.GetComponent<Collider2D>().bounds.center - body.position;
                Place(body, (Vector2)pit.transform.position + across * (.15f * side) - feetOffset);
                await Wait(.07f);
                Check("pit respects spawn protection", player.CurrentHealth == player.MaxHealth);
                await Wait(2.1f);
                Check("pit costs half health without armor", player.CurrentHealth == player.MaxHealth / 2);
            }
            catch (Exception error) { results.Add("FAIL exception " + error); }
            finally
            {
                UnityEngine.InputSystem.InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
                UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = backgroundInput;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,
                    new UnityEngine.InputSystem.LowLevel.KeyboardState());
                running = false;
                string report = string.Join("\n", results);
                System.IO.File.WriteAllText("/tmp/sacreddrum-combat-checks.txt", report);
                Debug.Log("Level1 combat checks\n" + report);
            }
        }
    }
}
