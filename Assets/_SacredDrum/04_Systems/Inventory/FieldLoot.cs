using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed class FieldLoot : MonoBehaviour
    {
        private FieldInventory inventory;
        private SpriteRenderer marker;
        private FieldItem? item;
        private int gold;
        private bool soul, whole;
        private Vector3 origin;

        private static Sprite fallbackOrb;
        private string label;

        private static Sprite FallbackSprite()
        {
            if (fallbackOrb) return fallbackOrb;
            var tex = new Texture2D(12, 12, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < 12; y++)
                for (int x = 0; x < 12; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(5.5f, 5.5f));
                    tex.SetPixel(x, y, d <= 4.2f ? Color.white : d <= 5.2f ? new Color(1f, 1f, 1f, .4f) : Color.clear);
                }
            tex.Apply();
            fallbackOrb = Sprite.Create(tex, new Rect(0, 0, 12, 12), new Vector2(.5f, .5f), 24f);
            return fallbackOrb;
        }

        public static void Drop(FieldInventory inventory, Vector3 point, int gold, FieldItem? item, Sprite sprite)
        {
            var icon = item.HasValue ? FieldItemCatalog.Icon(item.Value) : Resources.Load<Sprite>("FieldArt/Coin");
            var loot = Create(inventory, point, icon ? icon : sprite, item.HasValue ? .8f : .53f);
            loot.gold = gold;
            loot.item = item;
            loot.label = item.HasValue ? FieldItemCatalog.Get(item.Value).Name : "";
            if (gold > 0) loot.label += (item.HasValue ? " · " : "") + gold + " vàng";
        }

        internal static void RollShard(FieldInventory inventory, Vector3 point, float chance = .55f)
        {
            if (Random.value < chance) DropSoul(inventory, point);
        }

        internal static void DropSoul(FieldInventory inventory, Vector3 point, bool whole = false)
        {
            if (!inventory) return;
            var icon = Resources.Load<Sprite>(whole ? "FieldArt/SoulHeart" : "FieldArt/SoulShard");
            var loot = Create(inventory, point, icon, whole ? .85f : .66f);
            loot.soul = true;
            loot.whole = whole;
            loot.marker.sortingOrder = 153;
            loot.label = whole ? "+1 Mệnh Hồn" : "Mảnh Mệnh Hồn";
        }

        internal static void DropPair(FieldInventory inventory, Vector3 point)
        {
            DropSoul(inventory, point + Vector3.left * .45f);
            DropSoul(inventory, point + Vector3.right * .45f);
        }

        private static FieldLoot Create(FieldInventory inventory, Vector3 point, Sprite sprite, float scale)
        {
            var root = new GameObject("FieldLoot");
            root.transform.position = point;
            var loot = root.AddComponent<FieldLoot>();
            loot.inventory = inventory;
            loot.origin = point;
            var visual = new GameObject("Loot marker");
            visual.transform.SetParent(root.transform, false);
            loot.marker = visual.AddComponent<SpriteRenderer>();
            loot.marker.sprite = sprite ? sprite : FallbackSprite();
            var size = loot.marker.sprite.bounds.size;
            visual.transform.localScale = Vector3.one * (scale / Mathf.Max(size.x, size.y));
            loot.marker.sortingOrder = 151;
            return loot;
        }

        private void OnGUI()
        {
            if (!inventory || !marker || !marker.isVisible || GameplayFlow.IsFrozen ||
                (inventory.transform.position - origin).sqrMagnitude > 16f) return;
            var cam = Camera.main;
            if (!cam) return;
            Vector3 screen = cam.WorldToScreenPoint(marker.transform.position + Vector3.up * .52f);
            string caption = soul && SoulLives.Lives >= SoulLives.Maximum ? "Đã đầy Mệnh Hồn" : label;
            var style = GUI.skin.label;
            float width = style.CalcSize(new GUIContent(caption)).x + 16;
            var box = new Rect(screen.x - width / 2, Screen.height - screen.y - 24, width, 24);
            GUI.Box(box, GUIContent.none);
            GUI.Label(new Rect(box.x + 8, box.y + 2, width, 22), caption);
        }

        private void Update()
        {
            marker.transform.localPosition = Vector3.up * ((soul ? 1.05f : .3f) + Mathf.Sin(Time.time * 5f) * .08f);
            if (!inventory || inventory.IsPlayerDead || GameplayFlow.IsFrozen || !Level1Manager.CanPlay) return;
            Vector2 player = inventory.transform.position;
            if ((player - (Vector2)origin).sqrMagnitude > .75f * .75f ||
                !CombatSight.IsClear(origin, player, gameObject, inventory.gameObject)) return;
            if (soul)
            {
                int before = SoulLives.Lives;
                if (!SoulLives.Collect(whole)) return;
                inventory.Notify(SoulLives.Lives > before ? "+1 Mệnh Hồn" :
                    $"Mảnh Mệnh Hồn · {SoulLives.Shards}/{SoulLives.ShardsPerLife}");
            }
            else inventory.ReceiveLoot(gold, item);
            HitEffect.Create(marker.transform.position, Color.yellow, false);
            Destroy(gameObject);
        }
    }
}
