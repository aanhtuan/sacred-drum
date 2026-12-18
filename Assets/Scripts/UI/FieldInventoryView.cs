using UnityEngine;
using UnityEngine.InputSystem;

namespace SacredDrum.Gameplay
{
    [DefaultExecutionOrder(-50)]
    public sealed class FieldInventoryView : MonoBehaviour
    {
        private enum Panel { Closed, Inventory, Shop }
        private static FieldInventoryView modalOwner;
        public static bool IsOpen => modalOwner;
        private FieldInventory inventory;
        private GiengLangAdventure well;
        private DinhLangEncounter courtyard;
        private AshRatKeykeeper boss;
        private EnemyHealth bossHealth;
        private FieldInventoryCanvas canvas;
        private DrumGuardianBoss crab;
        private EnemyHealth crabHealth;
        private Level2ExitPortal portal;
        private Panel panel;
        private FieldItem? selected;

        private void Start()
        {
            inventory = FindAnyObjectByType<FieldInventory>();
            if (!inventory) { enabled = false; return; }
            boss = FindAnyObjectByType<AshRatKeykeeper>();
            if (boss) bossHealth = boss.GetComponent<EnemyHealth>();
            well = FindAnyObjectByType<GiengLangAdventure>();
            courtyard = FindAnyObjectByType<DinhLangEncounter>();
            canvas = new FieldInventoryCanvas(transform, inventory, Close, Select, UseSelected);
            inventory.Changed += Render;
            if (well)
            {
                crab = FindAnyObjectByType<DrumGuardianBoss>(FindObjectsInactive.Include);
                if (crab) crabHealth = crab.GetComponent<EnemyHealth>();
                portal = FindAnyObjectByType<Level2ExitPortal>(FindObjectsInactive.Include);
            }
            if (FieldInventory.NeedsTitle) canvas.ShowTitle(this);
            Render();
        }

        private void Update()
        {
            if (canvas == null || !inventory) return;
            if (inventory.IsShopBlocked && panel != Panel.Closed) Close();
            if (inventory.InFinale) return;
            canvas.RefreshSouls();
            if (!Level1Manager.CanPlay || inventory.IsPlayerDead)
            {
                if (panel != Panel.Closed) Close();
                return;
            }
            if (panel == Panel.Inventory) inventory.TickBagCooldowns();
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
                else if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame) UseQuick(FieldItem.FireCharm);
                else if (keyboard.digit6Key.wasPressedThisFrame || keyboard.numpad6Key.wasPressedThisFrame) UseQuick(FieldItem.BindingCharm);
            }
        }

        // Damage, healing and equipment changes run in Update, after this view handles input.
        private void LateUpdate()
        {
            if (canvas != null && inventory) UpdateSceneHud();
        }

        private void UpdateSceneHud()
        {
            var manager = Level1Manager.Instance;
            string message = inventory.Feedback;
            if (inventory.InFinale) message = courtyard.Prompt;
            else if (courtyard && courtyard.IsBossActive) message = courtyard.Prompt ?? message;
            else if (message == null)
                message = manager ? manager.VisibleMessage : well ? well.Notice : courtyard ? courtyard.Prompt : null;
            if (well && well.IsExploring && string.IsNullOrEmpty(message) && portal && portal.isActiveAndEnabled)
                message = portal.Hint;
            canvas.RefreshCampaignHud(message);
            if (boss && boss.IsInCombat)
                canvas.Boss("Chuột Tro", boss.MoveLabel, bossHealth.CurrentHealth, bossHealth.MaxHealth);
            else if (crab && crab.IsInCombat)
                canvas.Boss("Cua Đá Hắc Thủy", crab.MoveLabel, crabHealth.CurrentHealth, crabHealth.MaxHealth);
            else if (courtyard && courtyard.IsBossActive)
                canvas.Boss("Quỷ Trống Đồng", courtyard.BossAction,
                    courtyard.BossHealthRemaining, DinhLangEncounter.BossHealthMax);
            else canvas.Boss(null, null, 0, 0);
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
            if (inventory.IsShopBlocked)
            {
                inventory.Notify(requested == Panel.Shop ? FieldInventory.ShopBlockedMessage :
                    "Túi đồ bị khóa trong trận boss.");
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
        }
    }
}
