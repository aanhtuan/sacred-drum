using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace SacredDrum.Gameplay
{
    [DefaultExecutionOrder(-50)]
    public sealed class FieldInventoryView : MonoBehaviour
    {
        private enum Panel { Closed, Inventory, Shop }
        private static FieldInventoryView modalOwner;
        public static bool IsOpen => modalOwner;
        private FieldInventory inventory;
        private PlayerHealth health;
        private AshRatKeykeeper boss;
        private EnemyHealth bossHealth;
        private FieldInventoryCanvas canvas;
        private VisualElement bossStatus;
        private Label notice, bossText;
        private Label wardTime, teaTime;
        private VisualElement wardBuff, teaBuff;
        private ProgressBar playerBar, bossBar;
        private Panel panel;
        private FieldItem? selected;

        private void Start()
        {
            inventory = FindAnyObjectByType<FieldInventory>();
            if (!inventory) { enabled = false; return; }
            boss = FindAnyObjectByType<AshRatKeykeeper>();
            if (boss) bossHealth = boss.GetComponent<EnemyHealth>();
            health = inventory.GetComponent<PlayerHealth>();
            var doc = GetComponent<UIDocument>();
            var root = doc ? doc.rootVisualElement : null;
            if (root != null)
            {
                bossStatus = root.Q("keykeeper-status");
                bossText = root.Q<Label>("keykeeper-move");
                bossBar = root.Q<ProgressBar>("keykeeper-hp");
                playerBar = root.Q<ProgressBar>("field-hp");
                notice = root.Q<Label>("field-notice");
                wardBuff = root.Q("ward-buff");
                teaBuff = root.Q("tea-buff");
                if (wardBuff != null) wardTime = ConfigureBuff(wardBuff, FieldItem.Ward);
                if (teaBuff != null) teaTime = ConfigureBuff(teaBuff, FieldItem.HerbalTea);
            }
            canvas = new FieldInventoryCanvas(transform, inventory, Close, Select, UseQuick, UseSelected);
            inventory.Changed += Render;
            if (health && playerBar != null)
            {
                health.HealthChanged += RenderHealth;
                RenderHealth(health.HealthRemaining, health.MaxHealth);
            }
            Render();
        }

        private void Update()
        {
            if (canvas == null || !inventory) return;
            UpdateSceneHud();
            if (!Level1Manager.CanPlay || inventory.IsPlayerDead)
            {
                if (panel != Panel.Closed) Close();
                return;
            }
            canvas.RefreshCooldowns(panel == Panel.Inventory, selected);
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.bKey.wasPressedThisFrame) Toggle(Panel.Shop);
            else if (keyboard.iKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame) Toggle(Panel.Inventory);
            else if (keyboard.escapeKey.wasPressedThisFrame && panel != Panel.Closed) Close();
            else if (panel == Panel.Closed)
            {
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) UseQuick(FieldItem.SmallElixir);
                else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) UseQuick(FieldItem.LargeElixir);
                else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) UseQuick(FieldItem.Ward);
                else if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) UseQuick(FieldItem.HerbalTea);
            }
        }

        private void UpdateSceneHud()
        {
            var manager = Level1Manager.Instance;
            if (notice != null) notice.text = manager ? manager.VisibleMessage : "";
            if (wardBuff != null && wardTime != null) UpdateBuff(wardBuff, wardTime, inventory.WardRemaining);
            if (teaBuff != null && teaTime != null) UpdateBuff(teaBuff, teaTime, inventory.TeaRemaining);
            if (bossStatus == null) return;
            bool showBoss = boss && boss.IsInCombat;
            bossStatus.style.display = showBoss ? DisplayStyle.Flex : DisplayStyle.None;
            if (!showBoss) return;
            bossBar.highValue = bossHealth.MaxHealth;
            bossBar.value = bossHealth.HealthRemaining;
            bossBar.title = $"{bossHealth.CurrentHealth} / {bossHealth.MaxHealth}";
            bossText.text = boss.MoveLabel;
        }

        private static Label ConfigureBuff(VisualElement row, FieldItem item)
        {
            row.tooltip = FieldItemCatalog.Get(item).Name;
            row.Q(className: "field-buff-icon").style.backgroundImage = new StyleBackground(FieldItemCatalog.Icon(item));
            return row.Q<Label>();
        }

        private static void UpdateBuff(VisualElement row, Label label, float remaining)
        {
            row.style.display = remaining > 0f ? DisplayStyle.Flex : DisplayStyle.None;
            int seconds = Mathf.CeilToInt(remaining);
            if (seconds > 0 && (label.userData is not int last || last != seconds))
            {
                label.text = $"{seconds}s";
                label.userData = seconds;
            }
        }

        private void UseQuick(FieldItem id)
        {
            if (panel == Panel.Closed && !GameplayFlow.IsFrozen) inventory.Use(id);
        }

        private void Select(FieldItem id)
        {
            selected = id;
            Render();
        }

        private void UseSelected()
        {
            if (panel == Panel.Inventory && selected is FieldItem id) inventory.Use(id);
        }

        private void Toggle(Panel requested)
        {
            if (panel == requested) { Close(); return; }
            if (requested == Panel.Shop && inventory.IsShopBlocked)
            {
                if (Level1Manager.Instance) Level1Manager.Instance.ShowMessage(FieldInventory.ShopBlockedMessage, 2.5f);
                else FindAnyObjectByType<GiengLangAdventure>()?.ShowExternalNotice(FieldInventory.ShopBlockedMessage, 2.5f);
                return;
            }
            if (panel == Panel.Closed && GameplayFlow.IsReading) return;
            panel = requested;
            modalOwner = this;
            GameplayFlow.Read(this, true);
            inventory.GetComponent<PlayerCombat>()?.ResetAttack();
            Render();
        }

        private void Close()
        {
            panel = Panel.Closed;
            if (modalOwner == this) modalOwner = null;
            GameplayFlow.Read(this, false);
            if (canvas != null) Render();
        }

        private void RenderHealth(float current, int max)
        {
            if (playerBar == null || !health) return;
            playerBar.highValue = max;
            playerBar.value = current;
            playerBar.title = $"HP  {health.CurrentHealth} / {max}";
        }

        private void Render()
        {
            if (!inventory) return;
            if (!selected.HasValue || inventory.Count(selected.Value) == 0)
            {
                selected = null;
                foreach (var item in FieldItemCatalog.Items)
                {
                    if (inventory.Count(item.Id) == 0) continue;
                    selected = item.Id;
                    break;
                }
            }
            canvas.Render(panel != Panel.Closed, panel == Panel.Shop, selected);
        }

        private void OnDisable() => Close();
        private void OnDestroy()
        {
            if (inventory) inventory.Changed -= Render;
            if (health) health.HealthChanged -= RenderHealth;
        }
    }
}
