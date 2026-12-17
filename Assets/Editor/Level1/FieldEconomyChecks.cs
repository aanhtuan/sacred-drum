using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SacredDrum.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Key = UnityEngine.InputSystem.Key;
using Object = UnityEngine.Object;
using CanvasButton = UnityEngine.UI.Button;
using CanvasImage = UnityEngine.UI.Image;
using CanvasText = UnityEngine.UI.Text;

namespace SacredDrum.EditorTools
{
    public static class FieldEconomyChecks
    {
        private static bool running;
        private static Keyboard keyboard;
        private static readonly List<string> Results = new();
        private static void Check(bool value, string name) => Results.Add((value ? "PASS " : "FAIL ") + name);

        [MenuItem("SacredDrum/LDtk Level 1/Check field economy in Play Mode")]
        public static async void Run()
        {
            if (!EditorApplication.isPlaying || running || SceneManager.GetActiveScene().buildIndex != 0) return;
            running = true;
            Results.Clear();
            var settings = InputSystem.settings;
            var previousInput = settings.editorInputBehaviorInPlayMode;
            var previousBackground = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
            keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            try { await ExerciseScene(); }
            catch (Exception error) { Results.Add("FAIL " + error); }
            finally
            {
                if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
                settings.editorInputBehaviorInPlayMode = previousInput;
                settings.backgroundBehavior = previousBackground;
                running = false;
                string report = string.Join("\n", Results);
                System.IO.File.WriteAllText("/tmp/sacreddrum-field-economy-checks.txt", report);
                Debug.Log("SacredDrum field economy\n" + report);
            }
        }

        private static async Task ExerciseScene()
        {
            var player = Object.FindAnyObjectByType<PlayerHealth>();
            var cycle = Object.FindAnyObjectByType<MapCycle>();
            var inventory = player.GetComponent<FieldInventory>();
            var boss = Object.FindAnyObjectByType<AshRatKeykeeper>();
            var bossHealth = boss.GetComponent<EnemyHealth>();
            var key = Object.FindAnyObjectByType<LevelKey>();
            var view = Object.FindAnyObjectByType<FieldInventoryView>();
            var hud = view.GetComponent<UIDocument>().rootVisualElement;
            var canvas = view.transform.Find("Field UI Canvas");
            Check(FieldItemCatalog.Items.Select(item => FieldItemCatalog.Icon(item.Id)).Distinct().Count() == FieldItemCatalog.Items.Count &&
                FieldItemCatalog.Items.All(item => FieldItemCatalog.Icon(item.Id)), "all inventory icons are distinct and imported");
            Check(canvas && canvas.GetComponent<Canvas>() && canvas.Find("field-belt").childCount == 5,
                "Canvas HUD has four quick slots and its gold shortcut strip");
            var manager = Level1Manager.Instance;
            var wardBuff = hud.Q("ward-buff");
            var teaBuff = hud.Q("tea-buff");
            Check(wardBuff.resolvedStyle.display == DisplayStyle.None &&
                teaBuff.resolvedStyle.display == DisplayStyle.None, "inactive buff badges start hidden");
            cycle.period = 600f;
            cycle.RestartTimer();
            var scouts = cycle.enemyRoutes.Select(route => route.enemy).ToArray();
            var starts = scouts.Select(ai => (Vector2)ai.transform.position).ToArray();
            var rats = Object.FindObjectsByType<FieldForager>();
            var ratStarts = rats.Select(rat => rat.GetComponent<Rigidbody2D>().position).ToArray();
            var moved = new bool[scouts.Length];
            await Until(() =>
            {
                for (int i = 0; i < scouts.Length; i++)
                    moved[i] |= Vector2.Distance(starts[i], scouts[i].transform.position) > .15f;
                return moved.All(value => value);
            }, 3f);
            Check(scouts.Length == 5 && moved.All(value => value), "all five original scarecrows move on Map 1");
            await Until(() => rats.Select((rat, i) =>
                Vector2.Distance(ratStarts[i], rat.GetComponent<Rigidbody2D>().position)).All(distance => distance > .4f), 2.5f);
            Check(rats.Length == 12 && rats.Select((rat, i) =>
                    Vector2.Distance(ratStarts[i], rat.GetComponent<Rigidbody2D>().position)).All(distance => distance > .4f),
                "all twelve small rats patrol");
            foreach (var ai in scouts)
            {
                ai.enabled = false;
                ai.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            }

            Place(player, new Vector2(40.5f, -7.5f));
            Send(Key.D);
            await Wait(.42f);
            Send();
            Check(player.transform.position.x > 41.45f, "input moves the player across off-road terrain");
            Place(player, new Vector2(46.35f, -7.5f));
            Send(Key.D);
            await Wait(.45f);
            Send();
            Check(player.transform.position.x <= 46.95f, "natural map wall stops the player");
            Check(boss.transform.parent.name == "Hang Chuột Tro" && cycle.layouts.All(layout =>
                MapNavigation.IsSolid(layout.collision, layout.collision.WorldToCell(new Vector2(13.5f, -2.5f))) &&
                !MapNavigation.IsSolid(layout.collision, layout.collision.WorldToCell(new Vector2(13.5f, -4.5f)))),
                "cave walls and east opening agree in both layouts");
            Check(!key.CanCollect && key.transform.parent == boss.transform && !key.GetComponent<Collider2D>().enabled,
                "key visibly rides the boss and cannot be taken alive");

            Vector2 arena = boss.transform.position;
            Check(player.MaxHealth == 100 && player.CurrentHealth == 100 &&
                hud.Q<ProgressBar>("field-hp").title == "HP  100 / 100", "player starts with 100 HP on the HUD");
            Check(bossHealth.MaxHealth == 500, "boss starts with 500 HP");
            Check(hud.Q("keykeeper-status").resolvedStyle.display == DisplayStyle.None, "boss HUD is hidden out of combat");

            int retries = manager.RetryCount;
            Place(player, arena + Vector2.right * 1.18f);
            await Until(() => boss.Engaged && !GameplayFlow.IsFrozen, 1f);
            // Isolate armor and the HUD here. The farm and final boss fights use real attack input.
            float starterDamage = bossHealth.TakeStaffDamage(inventory.StaffStrike(1f, out _), Vector2.zero);
            await Until(() => hud.Q<ProgressBar>("keykeeper-hp").title == "491 / 500", .5f);
            Check(Near(starterDamage, 9f) && Near(bossHealth.HealthRemaining, 491f),
                "starter staff deals 9 damage through boss armor");
            Check(boss.Engaged && hud.Q("keykeeper-status").resolvedStyle.display == DisplayStyle.Flex &&
                hud.Q<ProgressBar>("keykeeper-hp").title == "491 / 500", "engaging the boss reveals its name and current HP");
            await Until(() => player.CurrentHealth < 100, 2f);
            Check(player.CurrentHealth == 62, "the real tail attack deals 38 damage");
            Place(player, new Vector2(17.5f, -4.5f));
            await Until(() => !boss.Engaged, .6f);
            await Wait(.05f);
            Check(hud.Q("keykeeper-status").resolvedStyle.display == DisplayStyle.None, "retreat hides the boss HUD");

            // Isolate the retry from subsequent boss move choice and phase timing.
            Place(player, new Vector2(4.5f, -30.5f));
            await WaitGame(.85f);
            player.TakeDamage(38);
            Check(player.CurrentHealth == 24, "two heavy hits leave 24 HP");
            await WaitGame(.85f);
            player.TakeDamage(38);
            Check(manager.RetryCount == retries + 1, "a third heavy hit defeats the unprepared player");
            await Until(() => !player.IsDead, 2f);
            Check(player.CurrentHealth == 100 && bossHealth.CurrentHealth == 500, "checkpoint retry restores the player and living boss");

            foreach (var rat in rats)
            {
                rat.enabled = false;
                rat.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            }
            var target = rats.OrderBy(rat => rat.name).First();
            var targetHealth = target.GetComponent<EnemyHealth>();
            Check(rats.All(rat => rat.GetComponent<EnemyHealth>().CurrentHealth == 45), "all twelve farm rats start with 45 HP");
            Check(rats.All(rat => rat.GetComponent<HealthBarWorld>()), "all twelve farm rats have an overhead health bar");
            // Keep the combat fixture in an open cell after measuring the moving patrols.
            Vector2 duel = new(4.5f, -30.5f);
            int relocated = 0;
            foreach (var rat in rats)
                if (rat != target && Vector2.Distance(rat.transform.position, duel) < 3f)
                    Place(rat, new Vector2(39.5f + relocated++ * .8f, -8.5f));
            Vector2 patrolStart = target.GetComponent<Rigidbody2D>().position;
            await WaitGame(.85f); // Let the checkpoint immunity expire.
            Place(target, duel);
            Place(player, duel + new Vector2(-.3f, -.42f));
            var ratSprite = target.GetComponent<SpriteRenderer>();
            var ratBody = target.GetComponent<Rigidbody2D>();
            target.enabled = true;
            int beforeBite = player.CurrentHealth;
            await Until(() => ratSprite.sprite.name == "FieldRatBite_00", .65f);
            Check(ratSprite.sprite.name == "FieldRatBite_00" && !ratSprite.flipX && ratBody.linearVelocity.sqrMagnitude < .001f,
                "farm rat stops and crouches facing the player on its left");
            Place(player, duel + new Vector2(.3f, -.42f));
            await Until(() => ratSprite.sprite.name == "FieldRatBite_01", .65f);
            Check(ratSprite.sprite.name == "FieldRatBite_01" && ratSprite.flipX && player.CurrentHealth == beforeBite,
                "open jaws face the player on the right before damage");
            await Until(() => player.CurrentHealth < beforeBite, 1.3f);
            Check(player.CurrentHealth == beforeBite - 8, "farm rat bites a nearby player for 8 damage");
            await Until(() => ratSprite.sprite.name == "FieldRatBite_02", .12f);
            Check(ratSprite.sprite.name == "FieldRatBite_02" && ratSprite.flipX &&
                    Vector2.Distance(ratBody.position, duel) < .06f && ratBody.linearVelocity.sqrMagnitude < .001f,
                "damage lands on the snap pose while the farm rat remains stopped");
            await Wait(.3f);
            Place(target, duel);
            Place(player, duel + Vector2.down * .55f);
            await Wait(.95f);
            Check(player.CurrentHealth == beforeBite - 8, "farm rat does not immediately bite again after player immunity ends");
            Place(player, new Vector2(40.5f, -7.5f));
            Place(target, patrolStart);
            await Until(() => Vector2.Distance(patrolStart, target.GetComponent<Rigidbody2D>().position) > .3f, 1.5f);
            Check(Vector2.Distance(patrolStart, target.GetComponent<Rigidbody2D>().position) > .3f, "farm rat continues moving after the player retreats");
            target.enabled = false;
            player.TryHeal(player.MaxHealth);
            Place(target, duel);
            await Face(Key.W, player, (Vector2)target.transform.position + Vector2.down * .92f);
            Send(Key.J);
            await Wait(.19f);
            Send();
            Check(targetHealth.CurrentHealth == 45, "staff windup does not damage the rat");
            await Until(() => targetHealth.CurrentHealth == 30, 1.5f);
            Check(targetHealth.CurrentHealth == 30, "first extended staff frame damages once");
            for (int expectedHealth = 15; expectedHealth >= 0; expectedHealth -= 15)
            {
                await WaitGame(.66f);
                await Face(Key.W, player, targetHealth.GetComponent<Rigidbody2D>().position + Vector2.down * .9f);
                Send(Key.J);
                await Until(() => targetHealth.CurrentHealth <= expectedHealth, 1.5f);
                Send();
                Check(targetHealth.CurrentHealth == expectedHealth, $"staff strike leaves the rat with {expectedHealth} health");
            }
            Check(targetHealth.IsDead && !targetHealth.GetComponent<Collider2D>().enabled, "lethal hit disables collision immediately");
            float firstDeathAt = Time.time;
            await CollectDrop(player, inventory, targetHealth, FieldInventory.FarmGold);
            await Until(() => !ratSprite.enabled, 1.8f);
            Check(!ratSprite.enabled && !ratBody.simulated && inventory.Gold == FieldInventory.FarmGold &&
                inventory.Count(FieldItem.BronzeShard) == 1, "dead farm rat hides after releasing its first gear and gold");
            Check(inventory.IsEquipped(FieldItem.BronzeShard) && Near(inventory.StaffDamage, 17.25f) &&
                manager.VisibleMessage.Contains("Đã trang bị: Mảnh Đồng Cổ"), "first real pickup auto-equips and shows its notice");

            var second = rats.Where(rat => rat != target).OrderBy(rat => rat.name).First().GetComponent<EnemyHealth>();
            Place(second, duel);
            second.TakeDamage(second.MaxHealth, Vector2.zero);
            await CollectDrop(player, inventory, second, FieldInventory.FarmGold * 2);
            Check(inventory.Gold == FieldInventory.FarmGold * 2, $"second pickup adds its gold once (wallet: {inventory.Gold})");

            await ExerciseInventory(canvas, hud, player, inventory, rats);

            Vector2 retreat = new(17.5f, -4.5f);
            // Fixtures deliberately move enemies away from their authored spawn points.
            Vector2 home = (Vector2)typeof(FieldForager)
                .GetField("home", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(target);
            Place(player, home);
            float respawnDeadline = firstDeathAt + 28.2f;
            await Until(() => Time.time >= respawnDeadline, 50f);
            Check(Time.time >= respawnDeadline && targetHealth.IsDead && !ratSprite.enabled,
                "farm rat stays hidden past its timer while the player camps at home");
            Place(player, new Vector2(40.5f, -7.5f));
            await Until(() => !targetHealth.IsDead, 1.5f);
            Check(targetHealth.CurrentHealth == 45 && ratSprite.enabled && ratBody.simulated &&
                target.GetComponent<Collider2D>().enabled && Vector2.Distance(ratBody.position, home) < .05f,
                $"farm rat returns at home after 28 game seconds with full HP and restored collision " +
                $"(HP {targetHealth.CurrentHealth}, visible {ratSprite.enabled}, simulated {ratBody.simulated}, " +
                $"collider {target.GetComponent<Collider2D>().enabled}, home {home}, position {ratBody.position}, " +
                $"player {player.transform.position}, elapsed {Time.time - firstDeathAt:0.0}s)");

            // The real checkpoint retry expedites a new cooldown.
            float secondDeathAt = Time.time;
            targetHealth.TakeDamage(45, Vector2.zero);
            await Until(() => !ratSprite.enabled && !GameplayFlow.IsFrozen, 2f);
            var savedCheckpoint = player.CheckpointPosition;
            player.SetCheckpoint(home + Vector2.right * 6f);
            Place(player, new Vector2(4.5f, -30.5f));
            player.TakeDamage(500);
            await Until(() => !player.IsDead && !targetHealth.IsDead, 2f);
            player.SetCheckpoint(savedCheckpoint);
            Check(!player.IsDead && targetHealth.CurrentHealth == 45 && Time.time - secondDeathAt < 5f,
                "player checkpoint retry expedites hidden farm rat respawn");

            var minionPrefab = (FieldForager)new SerializedObject(boss).FindProperty("summonedRat").objectReferenceValue;
            var minion = Object.Instantiate(minionPrefab, (Vector3)duel, Quaternion.identity);
            minion.GetComponent<EnemyHealth>().TakeDamage(FieldForager.SummonedHealth, Vector2.zero);
            await Until(() => !minion, 2f);
            Check(!minion, "summoned rat is destroyed after its death animation");

            inventory.ReceiveLoot(20, null);
            int shopGold = inventory.Gold;
            int elixirs = inventory.Count(FieldItem.SmallElixir);
            Place(player, arena + Vector2.right * 4.6f);
            await Until(() => boss.Engaged, 1f);
            await Tap(Key.B);
            Check(boss.Engaged && !FieldInventoryView.IsOpen && Time.timeScale > 0 &&
                hud.Q<Label>("field-notice").text == "Không thể mở Cửa hàng khi đang giao tranh với Boss",
                "B is blocked without freezing time and shows the warning in boss combat");
            Check(!inventory.Buy(FieldItem.SmallElixir) && inventory.Gold == shopGold &&
                inventory.Count(FieldItem.SmallElixir) == elixirs, "direct purchase with enough gold is also blocked in boss combat");
            Place(player, retreat);
            await Until(() => !boss.Engaged, 1f);
            await Tap(Key.B);
            Check(FieldInventoryView.IsOpen && inventory.Buy(FieldItem.SmallElixir),
                "retreat reopens the Shop and permits purchases");
            await Tap(Key.B);

            // Use staff input; isolate dodge timing by repositioning between strikes.
            bool armorPierced = false;
            for (int i = 0; i < 40 && !bossHealth.IsDead && !player.IsDead; i++)
            {
                // Bait the next move from across the room, then hit during its recovery.
                Place(player, arena + Vector2.right * 4.6f);
                await Until(() => boss.MoveLabel.Length > 0 || player.IsDead, 2f);
                Place(player, retreat);
                await Until(() => boss.MoveLabel.Length == 0, 4f);
                float before = bossHealth.HealthRemaining;
                Vector2 at = bossHealth.GetComponent<Rigidbody2D>().position;
                await Face(Key.A, player, at + Vector2.right * 1.18f);
                Send(Key.J);
                await Until(() => bossHealth.HealthRemaining < before || player.IsDead, .62f);
                Send();
                if (before - bossHealth.HealthRemaining > .1f) armorPierced = true;
                if (!bossHealth.IsDead) Place(player, retreat);
            }
            Check(armorPierced, "equipped staff pierces boss armor");
            Check(bossHealth.IsDead && key.CanCollect && key.transform.parent != boss.transform, "defeated boss releases its key");
            Place(player, key.transform.position);
            await Wait(.27f);
            Check(manager.HasKey && inventory.HasTempleKey && !key.gameObject.activeSelf,
                "real key trigger puts the boss reward in the inventory");
            await Tap(Key.Tab);
            var keySlot = SelectItem(canvas, FieldItem.TempleKey);
            Check(keySlot && !Child<CanvasButton>(canvas, "detail-action").gameObject.activeSelf &&
                !inventory.Use(FieldItem.TempleKey) && inventory.Count(FieldItem.TempleKey) == 1,
                "quest key has no action, stays in the bag and cannot be consumed");
            await Tap(Key.Escape);
            await Until(() => !bossHealth, 5f);
            Check(!bossHealth, "boss disappears after the defeat sprite sequence");

            var gate = Object.FindAnyObjectByType<LockedGate>();
            Place(player, gate.transform.position);
            Send(Key.E);
            await Wait(.17f);
            Send();
            Check(manager.GateOpen, "E opens the original purple-room gate with the key");
            var fragment = Object.FindAnyObjectByType<DrumFragment>();
            Place(player, fragment.transform.position);
            await Until(() => manager.State == LevelState.Won, 1f);
            Check(manager.State == LevelState.Won && manager.FragmentCollected, "fragment trigger wins Level 1");
            Submit(hud.Q<Button>("restart"));
            await Until(() => SceneManager.GetActiveScene().name == "Level2_GiengLang", 8f);
            Check(SceneManager.GetActiveScene().name == "Level2_GiengLang", "continue button loads the real Level 2 scene");
        }

        private static async Task CollectDrop(PlayerHealth player, FieldInventory inventory, EnemyHealth enemy, int expectedGold)
        {
            if (inventory.Gold >= expectedGold) return;
            Vector2 deathPoint = enemy.GetComponent<Rigidbody2D>().position;
            var drop = Object.FindObjectsByType<FieldLoot>()
                .OrderBy(loot => Vector2.Distance(deathPoint, loot.transform.position)).FirstOrDefault();
            if (drop) Place(player, drop.transform.position);
            await Until(() => inventory.Gold >= expectedGold, 1.2f);
        }

        private static async Task ExerciseInventory(Transform canvas, VisualElement hud, PlayerHealth player, FieldInventory inventory,
            FieldForager[] rats)
        {
            await Tap(Key.B);
            Check(Time.timeScale == 0 && !player.GetComponent<PlayerController>().CanControl,
                "B opens Shop and freezes movement and combat input");
            Check(Child<CanvasText>(canvas, "field-title").text == "Cửa hàng" &&
                Child<CanvasText>(canvas, "field-wallet").text == "24 vàng", "Shop displays current wallet");
            var small = Child<CanvasButton>(canvas, "buy-SmallElixir");
            var large = Child<CanvasButton>(canvas, "buy-LargeElixir");
            var ward = Child<CanvasButton>(canvas, "buy-Ward");
            var tea = Child<CanvasButton>(canvas, "buy-HerbalTea");
            Check(small.interactable && !large.interactable && !ward.interactable && !tea.interactable,
                "Shop shows all four items and disables unaffordable buttons");
            Click(large);
            Check(inventory.Gold == 24 && inventory.Count(FieldItem.LargeElixir) == 0, "unaffordable click spends nothing");
            Click(small);
            Check(inventory.Gold == 4 && inventory.Count(FieldItem.SmallElixir) == 1, "20 gold purchase adds one small elixir");

            const int fixtureGold = 140;
            inventory.ReceiveLoot(fixtureGold, null); // Budget fixture isolates transactions beyond the first real purchase.
            Click(small); Click(large); Click(ward); Click(tea);
            Check(inventory.Gold == 4 && inventory.Count(FieldItem.SmallElixir) == 2 &&
                inventory.Count(FieldItem.LargeElixir) == 1 && inventory.Count(FieldItem.Ward) == 1 &&
                inventory.Count(FieldItem.HerbalTea) == 1, "all listed prices debit exact gold and stock the respective items");
            await Tap(Key.Tab);
            Check(Child<CanvasText>(canvas, "field-title").text == "Túi đồ" &&
                canvas.GetComponentsInChildren<CanvasButton>(true).Count(b => b.name.StartsWith("bag-slot-")) == 16 &&
                canvas.GetComponentsInChildren<CanvasButton>(true).Count(b => b.name.StartsWith("equip-slot-")) == 6,
                "Tab opens weapon, armor, 4 accessory slots and the 4 by 4 bag");
            SelectItem(canvas, FieldItem.BronzeShard);
            var action = Child<CanvasButton>(canvas, "detail-action");
            Click(action);
            Check(!inventory.IsEquipped(FieldItem.BronzeShard) && Near(inventory.StaffDamage, 15f), "Tháo removes the bonus");
            Click(action);
            Check(inventory.IsEquipped(FieldItem.BronzeShard) && Near(inventory.StaffDamage, 17.25f),
                "inventory click equips one bronze shard for exactly 15 percent damage");
            Click(Child<CanvasButton>(canvas, "field-close"));
            Check(Time.timeScale > 0f, "X closes the inventory and resumes gameplay");

            Place(player, new Vector2(40.5f, -7.5f));
            await WaitGame(.85f);
            player.TakeDamage(45);
            float wounded = player.HealthRemaining;
            await Tap(Key.Digit1);
            float healed = player.HealthRemaining;
            float healedRatio = healed / player.MaxHealth;
            Check(Near(healed - wounded, .3f * player.MaxHealth) && inventory.Count(FieldItem.SmallElixir) == 1 &&
                inventory.CooldownRemaining(FieldItem.SmallElixir) > 2.7f, "1 heals exactly 30 percent and starts 3 second cooldown");
            await Tap(Key.Digit1);
            Check(inventory.Count(FieldItem.SmallElixir) == 1 && Near(player.HealthRemaining, healed),
                "cooldown blocks repeat consumption");
            Check(canvas.Find("field-belt/quick-1/slot-cooldown").GetComponent<CanvasImage>().enabled,
                "quick slot shows a radial cooldown overlay");

            foreach (var rat in rats.Where(rat => rat && !rat.GetComponent<EnemyHealth>().IsDead))
            {
                if (inventory.Count(FieldItem.VitalStone) > 0) break;
                var health = rat.GetComponent<EnemyHealth>();
                health.TakeDamage(health.MaxHealth, Vector2.zero);
                Place(player, rat.transform.position);
                await Wait(.19f);
            }
            Check(inventory.IsEquipped(FieldItem.VitalStone) && player.MaxHealth == 130 &&
                Near(player.HealthRemaining / player.MaxHealth, healedRatio) &&
                Near(inventory.DamageTakenMultiplier, .9f), "farm pickup auto-equips the ring, preserving HP ratio and adding protection");
            float ratio = player.HealthRemaining / player.MaxHealth;
            bool preservesRatio = true;
            for (int i = 0; i < 8; i++)
            {
                preservesRatio &= inventory.Use(FieldItem.VitalStone) && player.MaxHealth == 100 &&
                    Near(player.HealthRemaining / player.MaxHealth, ratio);
                preservesRatio &= inventory.Use(FieldItem.VitalStone) && player.MaxHealth == 130 &&
                    Near(player.HealthRemaining / player.MaxHealth, ratio);
            }
            Check(preservesRatio && Near(player.HealthRemaining, ratio * 130f),
                "repeatedly swapping the ring preserves wounded HP at both limits");

            player.TryHeal(player.MaxHealth);
            Check(inventory.Use(FieldItem.VitalStone) && player.MaxHealth == 100 && player.CurrentHealth == 100,
                "removing the ring preserves full HP at 100");
            Check(inventory.Use(FieldItem.VitalStone) && player.MaxHealth == 130 && player.CurrentHealth == 130 &&
                Object.FindAnyObjectByType<FieldInventoryView>().GetComponent<UIDocument>().rootVisualElement
                    .Q<ProgressBar>("field-hp").title == "HP  130 / 130",
                "equipping the ring preserves full HP at 130 and immediately updates the HUD");

            // Controlled equipment fixtures cover every effect independently of random drops.
            for (int i = 0; i < 6; i++) inventory.ReceiveLoot(0, FieldItem.BronzeShard);
            Check(inventory.Count(FieldItem.BronzeShard) == 5 && Near(inventory.StaffDamage, 26.25f), "bronze damage stacks at most five times");
            foreach (FieldItem id in new[] { FieldItem.WindFeather, FieldItem.BloodSeal, FieldItem.ResonanceGem })
                inventory.ReceiveLoot(0, id);
            Check(inventory.IsEquipped(FieldItem.WindFeather) && inventory.IsEquipped(FieldItem.BloodSeal) &&
                inventory.Count(FieldItem.ResonanceGem) == 1 && !inventory.Use(FieldItem.ResonanceGem) &&
                inventory.Equipped.Count == 4 && Level1Manager.Instance.VisibleMessage.Contains("Bấm I"),
                "the fifth gear type stays in the bag with a notice and does not replace gear");
            Check(Near(inventory.MoveMultiplier, 1.15f) && Near(inventory.AttackRate, 1.15f),
                "wind feather gives both 15 percent speed bonuses");

            Place(player, new Vector2(40.5f, -7.5f));
            player.TryHeal(player.MaxHealth);
            await WaitGame(.85f);
            player.TakeDamage(104);
            wounded = player.HealthRemaining;
            await Tap(Key.Digit2);
            Check(Near(player.HealthRemaining - wounded, .7f * player.MaxHealth) &&
                inventory.CooldownRemaining(FieldItem.LargeElixir) > 4.7f && inventory.Count(FieldItem.LargeElixir) == 0,
                "2 heals exactly 70 percent and starts 5 second cooldown");
            await Tap(Key.Digit3);
            float activatedWardAt = Time.time;
            Check(Near(inventory.DamageTakenMultiplier, .9f * .65f) &&
                inventory.CooldownRemaining(FieldItem.Ward) > 14.7f, "3 applies 35 percent multiplicative protection and a 15 second cooldown");
            float teaPressedAt = Time.time;
            await Tap(Key.Digit4);
            float activatedTeaAt = Time.time;
            float teaCooldown = inventory.CooldownRemaining(FieldItem.HerbalTea);
            Check(Near(inventory.MoveMultiplier, 1.35f) && inventory.Count(FieldItem.HerbalTea) == 0 &&
                teaCooldown > 0f && teaCooldown <= 10f && teaCooldown + activatedTeaAt - teaPressedAt >= 9.98f,
                "4 adds 20 percent movement and starts 10 second cooldown");
            var wardBuff = hud.Q("ward-buff");
            var teaBuff = hud.Q("tea-buff");
            Check(BuffVisible(wardBuff, inventory.WardRemaining) && BuffVisible(teaBuff, inventory.TeaRemaining),
                "both live buff badges show icons and remaining duration");
            await WaitGame(.85f);
            Check(inventory.WardRemaining < 9.2f && inventory.TeaRemaining < 7.2f &&
                BuffVisible(wardBuff, inventory.WardRemaining) && BuffVisible(teaBuff, inventory.TeaRemaining),
                "the two HUD buff timers count down with gameplay time");
            float before = player.HealthRemaining;
            player.TakeDamage(28);
            Check(Near(before - player.HealthRemaining, 16f), "stacked protection rounds 28 incoming damage to 16");
            await Until(() => !player.GetComponent<PlayerController>().IsStunned, .55f);

            var victim = rats.First(rat => rat && !rat.GetComponent<EnemyHealth>().IsDead);
            var victimHealth = victim.GetComponent<EnemyHealth>();
            Place(victim, new Vector2(4.5f, -30.5f));
            await Face(Key.W, player, (Vector2)victim.transform.position + Vector2.down * .92f);
            before = player.HealthRemaining;
            float victimBefore = victimHealth.HealthRemaining;
            Send(Key.J);
            await Wait(.07f);
            Send();
            Check(Near(player.GetComponent<Animator>().speed, 1.15f), "feather speeds the actual staff animation");
            await Until(() => victimHealth.HealthRemaining < victimBefore, .7f);
            float dealt = victimBefore - victimHealth.HealthRemaining;
            Check(Near(dealt, 26.25f) && Near(player.HealthRemaining - before, dealt * .05f),
                "blood seal heals exactly 5 percent of actual staff damage");
            await WaitGame(.66f);
            victimHealth.TakeStaffDamage(victimHealth.HealthRemaining - 2f, Vector2.zero);
            await Face(Key.W, player, (Vector2)victim.transform.position + Vector2.down * .92f);
            before = player.HealthRemaining;
            Send(Key.J);
            await Until(() => victimHealth.IsDead, .8f);
            Send();
            Check(victimHealth.IsDead && Near(player.HealthRemaining - before, 1f),
                "a killing hit uses remaining enemy HP and heals at least 1 HP");
            Check(inventory.Use(FieldItem.BloodSeal) && inventory.Use(FieldItem.ResonanceGem), "replacing an equipped item frees its slot");
            float critical = inventory.StaffStrike(.199f, out float stun);
            float ordinary = inventory.StaffStrike(.2f, out float noStun);
            Check(Near(critical, ordinary * 1.75f) && Near(stun, .5f) && Near(noStun, 0),
                "gem critical threshold is 20 percent with 1.75 damage and half-second stun");
            var stunTarget = rats.First(rat => rat && !rat.GetComponent<EnemyHealth>().IsDead).GetComponent<EnemyHealth>();
            stunTarget.TakeStaffDamage(.5f, Vector2.zero, stun);
            Check(stunTarget.IsStaggered, "stun state is set on a living enemy");
            await Until(() => !stunTarget.IsStaggered, 1f);
            Check(!stunTarget.IsStaggered, "stun state expires");
            Place(player, new Vector2(40.5f, -7.5f));
            await Until(() => Time.time > activatedTeaAt + 8f, 10f);
            Check(Near(inventory.MoveMultiplier, 1.15f) && inventory.TeaRemaining == 0f &&
                teaBuff.resolvedStyle.display == DisplayStyle.None, "tea effect and badge expire after 8 seconds");
            await Until(() => Time.time > activatedWardAt + 10f, 4f);
            Check(Near(inventory.DamageTakenMultiplier, .9f) && inventory.WardRemaining == 0f &&
                wardBuff.resolvedStyle.display == DisplayStyle.None, "ward effect and badge expire after 10 seconds");
            player.TryHeal(player.MaxHealth);
            player.TakeDamage(143); // With the ring, 143 raw damage rounds to 129.
            bool nearDeathRatioPreserved = Near(player.HealthRemaining, 1f) &&
                inventory.Use(FieldItem.VitalStone) && Near(player.HealthRemaining, 100f / 130f) &&
                inventory.Use(FieldItem.VitalStone) && Near(player.HealthRemaining, 1f);
            Check(nearDeathRatioPreserved, "swapping the ring at 1 HP cannot grant an extra fraction of health");
            player.TryHeal(player.MaxHealth);
        }

        private static bool Near(float a, float b) => Mathf.Abs(a - b) < .015f;

        private static bool BuffVisible(VisualElement row, float remaining) =>
            row.resolvedStyle.display == DisplayStyle.Flex && remaining > 0f &&
            row.Q(className: "field-buff-icon").resolvedStyle.backgroundImage.sprite &&
            int.TryParse(row.Q<Label>().text.TrimEnd('s'), out int seconds) &&
            Mathf.Abs(seconds - Mathf.CeilToInt(remaining)) <= 1;

        private static T Child<T>(Transform parent, string name) where T : Component =>
            parent.GetComponentsInChildren<T>(true).First(component => component.name == name);

        private static CanvasButton SelectItem(Transform canvas, FieldItem item)
        {
            var slot = canvas.GetComponentsInChildren<CanvasButton>(true).FirstOrDefault(button =>
                button.name.StartsWith("bag-slot-") &&
                button.transform.Find("slot-icon").GetComponent<CanvasImage>().sprite == FieldItemCatalog.Icon(item));
            if (slot) Click(slot);
            return slot;
        }

        private static void Click(CanvasButton button) =>
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current)
                { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);

        private static async Task Tap(Key key)
        {
            int frame = Time.frameCount;
            Send(key);
            await Until(() => Time.frameCount >= frame + 2, 1.5f);
            frame = Time.frameCount;
            Send();
            await Until(() => Time.frameCount >= frame + 2, 1.5f);
        }

        private static void Submit(Button button)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }

        private static void Send(params Key[] keys)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        }

        private static async Task Face(Key direction, PlayerHealth player, Vector2 position)
        {
            Place(player, position);
            Send(direction);
            await WaitGame(.07f);
            Send();
            await WaitGame(.07f);
            Place(player, position);
            await WaitGame(.03f);
        }

        private static void Place(Component actor, Vector2 point)
        {
            var body = actor.GetComponent<Rigidbody2D>();
            body.position = point;
            body.linearVelocity = Vector2.zero;
            actor.transform.position = point;
            Physics2D.SyncTransforms();
        }

        private static Task WaitGame(float seconds)
        {
            float end = Time.time + seconds;
            return Until(() => Time.time >= end, seconds + 3f);
        }

        private static async Task Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            await Until(() => Time.realtimeSinceStartup >= end, seconds + .1f);
        }

        private static async Task Until(Func<bool> condition, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < end)
            {
                if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play Mode stopped during the check.");
                await Task.Delay(8);
            }
        }
    }
}
