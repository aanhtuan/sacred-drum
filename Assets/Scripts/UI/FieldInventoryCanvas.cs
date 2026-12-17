using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SacredDrum.Gameplay
{
    internal sealed class FieldInventoryCanvas
    {
        private static readonly Color Paper = new(.94f, .88f, .74f);
        private static readonly Color Muted = new(.74f, .68f, .56f);
        private static readonly Color Gold = new(.98f, .77f, .38f);
        private static readonly Color Frame = new(.34f, .26f, .16f);
        private static readonly Color Panel = new(.092f, .080f, .075f);
        private static readonly Color Recess = new(.052f, .048f, .046f, .96f);
        private static readonly Color Empty = new(.29f, .25f, .21f);
        private readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        private readonly Slot[] quick = new Slot[4], worn = new Slot[6], bag = new Slot[16];
        private readonly System.Collections.Generic.List<Button> prices = new();
        private readonly System.Collections.Generic.List<FieldItem> products = new();
        private readonly Text bagLabel, pageLabel, summary;
        private int bagPage, shopPage;
        private FieldItem? selection;
        private readonly RectTransform overlay, shop, pack, belt;
        private readonly Text title, wallet, shortcuts, detailsName, detailsTag, detailsStats, detailsText, actionText;
        private readonly Image detailsIcon;
        private readonly Button action;
        private readonly FieldInventory inventory;

        private sealed class Slot
        {
            public Button button;
            public Image border, art, cooldown;
            public Text equipped, count, timer, key;
            public FieldItem? item;
        }

        public FieldInventoryCanvas(Transform parent, FieldInventory inventory, UnityAction close, Action<FieldItem> select,
            Action<FieldItem> useQuick, UnityAction buyOrUse)
        {
            this.inventory = inventory;
            Canvas canvas = new GameObject("Field UI Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.transform.SetParent(parent, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1152, 648);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            EnsureEventSystem(parent);

            RectTransform root = (RectTransform)canvas.transform;
            belt = Box(root, "field-belt", 0, 0, 322, 92);
            belt.anchorMin = belt.anchorMax = new Vector2(.5f, 0);
            belt.pivot = new Vector2(.5f, 0);
            belt.anchoredPosition = new Vector2(0, 12);
            Fill(belt, Recess);
            shortcuts = Label(belt, "field-shortcuts", "", 0, 0, 322, 22, 14, Gold, TextAnchor.MiddleCenter);
            for (int i = 0; i < quick.Length; i++)
            {
                FieldItem id = (FieldItem)i;
                quick[i] = MakeSlot(belt, $"quick-{i + 1}", 12 + i * 79, 22, 64, () => useQuick(id));
                quick[i].key.text = (i + 1).ToString();
            }
            belt.gameObject.SetActive(false);

            overlay = Stretch(root, "field-modal");
            Fill(overlay, new Color(.015f, .021f, .029f, .73f), true);
            var card = Box(overlay, "field-card", 0, 0, 868, 548);
            card.anchorMin = card.anchorMax = new Vector2(.5f, .5f);
            card.pivot = new Vector2(.5f, .5f);
            card.anchoredPosition = Vector2.zero;
            Fill(card, Frame);
            var surface = Box(card, "surface", 2, 2, 864, 544);
            Fill(surface, Panel);
            Fill(Box(surface, "heading-rule", 24, 73, 816, 1), Frame);
            title = Label(surface, "field-title", "", 26, 13, 540, 52, 34, Paper);
            wallet = Label(surface, "field-wallet", "", 562, 13, 206, 52, 22, Gold, TextAnchor.MiddleRight);
            MakeButton(surface, "field-close", "X", 790, 21, 47, 36, close, false);

            pack = Box(surface, "field-pack", 0, 80, 864, 456);
            Label(pack, "worn-label", "VŨ KHÍ    GIÁP       BỔ TRỢ  ·  4 Ô", 26, 0, 330, 28, 15, Gold);
            summary = Label(pack, "player-stats", "", 26, 83, 342, 26, 15, Paper);
            bagLabel = Label(pack, "bag-label", "", 26, 111, 190, 27, 16, Gold);
            MakeButton(pack, "bag-prev", "‹", 232, 108, 42, 30, () => ChangePage(false, -1));
            MakeButton(pack, "bag-next", "›", 280, 108, 42, 30, () => ChangePage(false, 1));
            for (int i = 0; i < worn.Length; i++)
            {
                int n = i;
                worn[i] = MakeSlot(pack, $"equip-slot-{i}", 26 + i * 52, 31, 47,
                    () => { if (worn[n].item is FieldItem id) select(id); });
            }
            for (int i = 0; i < bag.Length; i++)
            {
                int n = i;
                bag[i] = MakeSlot(pack, $"bag-slot-{i}", 26 + i % 4 * 78, 145 + i / 4 * 76, 64,
                    () => { if (bag[n].item is FieldItem id) select(id); });
            }
            var detail = Box(pack, "field-details", 369, 8, 468, 434);
            Fill(detail, Recess);
            detailsIcon = Fill(Box(detail, "detail-icon", 24, 20, 102, 102), Color.white);
            detailsIcon.preserveAspect = true;
            detailsName = Label(detail, "detail-name", "", 145, 19, 294, 73, 26, Paper, TextAnchor.MiddleLeft, true);
            detailsTag = Label(detail, "detail-tag", "", 145, 93, 294, 32, 15, Muted);
            Fill(Box(detail, "detail-rule", 24, 138, 420, 1), Frame);
            detailsStats = Label(detail, "detail-stats", "", 24, 154, 420, 62, 21, Gold, TextAnchor.UpperLeft, true);
            detailsText = Label(detail, "detail-description", "", 24, 224, 420, 120, 18, Paper, TextAnchor.UpperLeft, true);
            action = MakeButton(detail, "detail-action", "", 24, 366, 420, 44, buyOrUse);
            actionText = action.GetComponentInChildren<Text>();

            shop = Box(surface, "field-shop", 0, 80, 864, 454);
            foreach (var item in FieldItemCatalog.Items)
            {
                if (item.Price <= 0) continue;
                FieldItem id = item.Id;
                int i = products.Count % 4;
                products.Add(id);
                var row = Box(shop, "shop-row-" + id, 26, 10 + i * 98, 812, 86);
                Fill(row, Recess);
                var iconSlot = MakeSlot(row, "shop-icon", 10, 11, 64, null);
                Bind(iconSlot, id, true);
                Label(row, "shop-name", item.Name, 92, 8, 470, 30, 22, Paper);
                Label(row, "shop-effect", item.Stats + (item.Kind == FieldItemKind.Weapon ? "\n" + item.Description : ""),
                    92, 36, 532, 46, 15, Muted, TextAnchor.MiddleLeft, true);
                prices.Add(MakeButton(row, "buy-" + id, $"{item.Price} vàng", 632, 23, 164, 42,
                    () => inventory.Buy(id)));
            }
            MakeButton(shop, "shop-prev", "‹  Trước", 26, 406, 115, 36, () => ChangePage(true, -1));
            MakeButton(shop, "shop-next", "Sau  ›", 722, 406, 115, 36, () => ChangePage(true, 1));
            pageLabel = Label(shop, "shop-footer", "", 149, 405, 566, 36, 16, Muted, TextAnchor.MiddleCenter);
            overlay.gameObject.SetActive(false);
        }

        private static void EnsureEventSystem(Transform parent)
        {
            if (EventSystem.current) return;
            var host = new GameObject("Field UI Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            host.transform.SetParent(parent, false);
        }

        private void ChangePage(bool store, int step)
        {
            if (store) shopPage += step;
            else bagPage += step;
            Render(true, store, selection);
        }

        public void Render(bool visible, bool showShop, FieldItem? selected)
        {
            overlay.gameObject.SetActive(visible);
            belt.gameObject.SetActive(false);
            shortcuts.text = $"{inventory.Gold} VÀNG   ·   B  SHOP   ·   I  TÚI ĐỒ";
            for (int i = 0; i < quick.Length; i++) Bind(quick[i], (FieldItem)i);
            if (!visible) return;
            selection = selected;
            title.text = showShop ? "Cửa hàng" : "Túi đồ";
            wallet.text = $"{inventory.Gold} vàng";
            shop.gameObject.SetActive(showShop);
            pack.gameObject.SetActive(!showShop);
            if (showShop)
            {
                int pages = (products.Count + 3) / 4;
                shopPage = (shopPage + pages) % pages;
                pageLabel.text = $"Trang {shopPage + 1}/{pages}   ·   Mở túi [I] để trang bị";
                for (int i = 0; i < prices.Count; i++)
                {
                    var id = products[i];
                    var button = prices[i];
                    button.transform.parent.gameObject.SetActive(i / 4 == shopPage);
                    button.interactable = inventory.CanBuy(id);
                    button.GetComponentInChildren<Text>(true).text = !inventory.Unlocked(id)
                        ? id is FieldItem.SpiritArmor or FieldItem.SpiritSword ? "Đến Đình Làng" :
                          id is FieldItem.SealHammer or FieldItem.WaterSword or FieldItem.WaterArmor ? "Hạ Cua Đá" : "Hạ Chuột Tro"
                        : inventory.Count(id) > 0 && FieldItemCatalog.Get(id).Kind != FieldItemKind.Recovery
                            ? "Đã sở hữu" : $"{FieldItemCatalog.Get(id).Price} vàng";
                }
                return;
            }

            summary.text = $"HP {Mathf.Max(1, Mathf.RoundToInt(inventory.PlayerHealthRemaining))}/{inventory.PlayerMaxHealth}  ·  ST {inventory.StaffDamage:0.#}  ·  Giảm ST {1 - inventory.DamageTakenMultiplier:0%}";
            Bind(worn[0], inventory.Weapon, selected: selected);
            Bind(worn[1], inventory.Armor, selected: selected);
            for (int i = 0; i < FieldItemCatalog.EquipmentSlots; i++)
                Bind(worn[i + 2], i < inventory.Equipped.Count ? inventory.Equipped[i] : (FieldItem?)null, selected: selected);
            int owned = 0;
            foreach (var item in FieldItemCatalog.Items)
                if (inventory.Count(item.Id) > 0) owned++;
            int bagPages = Mathf.Max(1, (owned + bag.Length - 1) / bag.Length);
            bagPage = (bagPage + bagPages) % bagPages;
            bagLabel.text = $"TÚI ĐỒ   {bagPage + 1}/{bagPages}";
            int slot = 0, index = 0;
            foreach (var item in FieldItemCatalog.Items)
                if (inventory.Count(item.Id) > 0 && index++ / bag.Length == bagPage)
                    Bind(bag[slot++], item.Id, selected: selected);
            while (slot < bag.Length) Bind(bag[slot++], null);
            RenderDetails(selected);
        }

        private void RenderDetails(FieldItem? selected)
        {
            bool hasSelection = selected.HasValue && inventory.Count(selected.Value) > 0;
            var item = hasSelection ? FieldItemCatalog.Get(selected.Value) : null;
            detailsIcon.sprite = hasSelection ? FieldItemCatalog.Icon(item.Id) : null;
            detailsIcon.enabled = detailsIcon.sprite;
            detailsName.text = hasSelection ? item.Name : "Chọn một vật phẩm";
            detailsName.color = hasSelection ? ItemColor(item) : Paper;
            detailsTag.text = hasSelection ? ItemTag(item) : "";
            detailsStats.text = hasSelection ? item.Stats : "";
            detailsText.text = hasSelection ? item.Description : "Nhặt đồ từ chuột đồng hoặc mở Shop bằng phím B.";
            action.gameObject.SetActive(hasSelection && item.Kind != FieldItemKind.Quest);
            if (!action.gameObject.activeSelf) return;
            actionText.text = item.Kind == FieldItemKind.Recovery ? "Dùng" : inventory.IsEquipped(item.Id) ? "Tháo" : "Trang bị";
            if (item.Kind == FieldItemKind.Equipment && !inventory.IsEquipped(item.Id) &&
                inventory.Equipped.Count >= FieldItemCatalog.EquipmentSlots)
                detailsText.text += "\n\nĐã đủ 4 ô trang bị. Hãy tháo một món trước.";
            RefreshAction(selected);
        }

        public void RefreshCooldowns(bool packVisible, FieldItem? selected)
        {
            foreach (var slot in quick) UpdateCooldown(slot);
            if (!packVisible) return;
            foreach (var slot in bag) UpdateCooldown(slot);
            RefreshAction(selected);
        }

        private void RefreshAction(FieldItem? selected)
        {
            if (!selected.HasValue || !action.gameObject.activeSelf) return;
            var item = FieldItemCatalog.Get(selected.Value);
            action.interactable = inventory.CanUse(item.Id);
            if (item.Id == FieldItem.Revive) { actionText.text = inventory.Revived ? "Đã hồi sinh màn này" : "Tự động khi hết máu"; return; }
            if (item.Id == FieldItem.WoodStaff && inventory.IsEquipped(item.Id)) { actionText.text = "Vũ khí mặc định"; return; }
            if (item.Kind != FieldItemKind.Recovery) return;
            float left = inventory.CooldownRemaining(item.Id);
            actionText.text = left > 0f ? $"Hồi chiêu {Mathf.CeilToInt(left)}s" : "Dùng";
        }

        private Slot MakeSlot(Transform parent, string name, float x, float y, float size, UnityAction click)
        {
            var outer = Box(parent, name, x, y, size, size);
            var border = Fill(outer, Empty, click != null);
            var inset = Fill(Box(outer, "slot-background", 2, 2, size - 4, size - 4), Recess);
            Button button = click == null ? null : Click(outer, inset, click, Recess);
            var art = Fill(Box(outer, "slot-icon", 6, 5, size - 12, size - 10), Color.white);
            art.preserveAspect = true;
            var cooldown = Fill(Box(outer, "slot-cooldown", 2, 2, size - 4, size - 4), new Color(.01f, .01f, .02f, .74f));
            cooldown.sprite = CooldownSprite;
            cooldown.type = Image.Type.Filled;
            cooldown.fillMethod = Image.FillMethod.Radial360;
            cooldown.fillOrigin = (int)Image.Origin360.Top;
            cooldown.fillClockwise = true;
            return new Slot
            {
                button = button, border = border, art = art, cooldown = cooldown,
                equipped = Badge(outer, "equipped", 4, 3, 17, TextAnchor.MiddleLeft),
                key = Badge(outer, "shortcut", 5, 3, 18, TextAnchor.MiddleLeft),
                count = Badge(outer, "quantity", 20, size - 21, size - 23, TextAnchor.MiddleRight),
                timer = Badge(outer, "remaining", 0, size / 2 - 10, size, TextAnchor.MiddleCenter),
            };
        }

        private void Bind(Slot slot, FieldItem? id, bool shopDisplay = false, FieldItem? selected = null)
        {
            slot.item = id;
            var item = id.HasValue ? FieldItemCatalog.Get(id.Value) : null;
            slot.border.color = item == null ? Empty : ItemColor(item);
            if (id.HasValue && selected == id) slot.border.color = Color.Lerp(slot.border.color, Color.white, .62f);
            slot.art.sprite = id.HasValue ? FieldItemCatalog.Icon(id.Value) : null;
            slot.art.enabled = slot.art.sprite;
            int count = id.HasValue ? inventory.Count(id.Value) : 0;
            slot.art.color = count == 0 && !shopDisplay ? new Color(1f, 1f, 1f, .43f) : Color.white;
            slot.count.text = item != null && !shopDisplay && (item.Kind == FieldItemKind.Recovery || item.MaxStacks > 1)
                ? $"x{count}" : "";
            slot.equipped.text = id.HasValue && inventory.IsEquipped(id.Value) ? "E" : "";
            if (slot.button) slot.button.interactable = id.HasValue && count > 0;
            UpdateCooldown(slot);
            if (shopDisplay)
            {
                slot.cooldown.enabled = false;
                slot.timer.enabled = false;
            }
        }

        private void UpdateCooldown(Slot slot)
        {
            float left = slot.item.HasValue ? inventory.CooldownRemaining(slot.item.Value) : 0f;
            slot.cooldown.enabled = slot.timer.enabled = left > 0f;
            if (left <= 0f || !slot.item.HasValue) return;
            slot.cooldown.fillAmount = left / FieldItemCatalog.Get(slot.item.Value).Cooldown;
            slot.timer.text = Mathf.CeilToInt(left) + "s";
        }

        private static string ItemTag(FieldItemCatalog.Entry item) => item.Kind switch
        {
            FieldItemKind.Weapon => "VŨ KHÍ",
            FieldItemKind.Armor => "ÁO GIÁP",
            FieldItemKind.Recovery => $"TIÊU HAO  ·  HỒI CHIÊU {item.Cooldown:0}s",
            FieldItemKind.Quest => "NHIỆM VỤ",
            _ => "BỔ TRỢ  ·  " + (item.Rarity switch
            {
                FieldItemRarity.Legendary => "HUYỀN THOẠI", FieldItemRarity.Rare => "HIẾM", FieldItemRarity.Uncommon => "KHÁ HIẾM", _ => "PHỔ BIẾN",
            }),
        };

        private static Color32 ItemColor(FieldItemCatalog.Entry item) => item.Kind switch
        {
            FieldItemKind.Recovery => new Color32(76, 175, 80, 255),
            FieldItemKind.Quest => new Color32(255, 213, 79, 255),
            _ => item.Rarity switch
            {
                FieldItemRarity.Legendary => new Color32(255, 163, 45, 255),
                FieldItemRarity.Rare => new Color32(171, 71, 188, 255),
                FieldItemRarity.Uncommon => new Color32(66, 165, 245, 255),
                _ => new Color32(176, 190, 197, 255),
            },
        };

        private Button MakeButton(Transform parent, string name, string text, int x, int y, int w, int h,
            UnityAction click, bool buy = true)
        {
            var rect = Box(parent, name, x, y, w, h);
            Color color = buy ? Gold : Frame;
            var image = Fill(rect, Color.white, true);
            var button = Click(rect, image, click, Recess);
            var colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = colors.selectedColor = Color.Lerp(color, Color.white, .26f);
            colors.pressedColor = Color.Lerp(color, Color.black, .18f);
            colors.disabledColor = new Color(.51f, .51f, .51f);
            button.colors = colors;
            Label(rect, "label", text, 0, 0, w, h, 17, buy ? Panel : Paper, TextAnchor.MiddleCenter).fontStyle = FontStyle.Bold;
            return button;
        }

        private static Button Click(RectTransform rect, Image graphic, UnityAction click, Color color)
        {
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            button.colors = new ColorBlock
            {
                normalColor = Color.white, highlightedColor = new Color(.89f, .96f, 1f),
                selectedColor = new Color(.92f, .94f, 1f), pressedColor = new Color(.77f, .76f, .73f),
                disabledColor = color == Recess ? Color.white : new Color(.54f, .61f, .72f),
                colorMultiplier = 1f, fadeDuration = .08f,
            };
            button.onClick.AddListener(click);
            return button;
        }

        private Text Badge(Transform parent, string name, float x, float y, float width, TextAnchor align)
        {
            var label = Label(parent, name, "", x, y, width, 18, 14, Paper, align);
            label.fontStyle = FontStyle.Bold;
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(1f, -1f);
            return label;
        }

        private Text Label(Transform parent, string name, string value, float x, float y, float w, float h, int size,
            Color color, TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
        {
            var label = Box(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = align;
            label.color = color;
            label.text = value;
            label.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }

        private static Image Fill(RectTransform rect, Color color, bool raycast = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        private static Sprite cooldownSprite;
        private static Sprite CooldownSprite => cooldownSprite ? cooldownSprite : cooldownSprite =
            Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f));

        private static RectTransform Stretch(Transform parent, string name)
        {
            var rect = Box(parent, name, 0, 0, 0, 0);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static RectTransform Box(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }
    }
}
