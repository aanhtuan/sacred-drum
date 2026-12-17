using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed class FieldLoot : MonoBehaviour
    {
        private FieldInventory inventory;
        private SpriteRenderer marker;
        private FieldItem? item;
        private int gold;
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
            var root = new GameObject("FieldLoot");
            root.transform.position = point;
            var loot = root.AddComponent<FieldLoot>();
            loot.inventory = inventory;
            loot.origin = point;
            loot.gold = gold;
            loot.item = item;
            var visual = new GameObject("Loot marker");
            visual.transform.SetParent(root.transform, false);
            loot.marker = visual.AddComponent<SpriteRenderer>();
            var icon = item.HasValue ? FieldItemCatalog.Icon(item.Value) : Resources.Load<Sprite>("FieldArt/Coin");
            loot.marker.sprite = icon ? icon : sprite ? sprite : FallbackSprite();
            var size = loot.marker.sprite.bounds.size;
            visual.transform.localScale = Vector3.one * ((item.HasValue ? .8f : .53f) / Mathf.Max(size.x, size.y));
            loot.marker.sortingOrder = 151;
            loot.label = item.HasValue ? FieldItemCatalog.Get(item.Value).Name : "";
            if (gold > 0) loot.label += (item.HasValue ? " · " : "") + gold + " vàng";
        }

        private void OnGUI()
        {
            if (!inventory || !marker || !marker.isVisible || GameplayFlow.IsFrozen ||
                (inventory.transform.position - origin).sqrMagnitude > 16f) return;
            var cam = Camera.main;
            if (!cam) return;
            Vector3 screen = cam.WorldToScreenPoint(marker.transform.position + Vector3.up * .52f);
            var style = GUI.skin.label;
            float width = style.CalcSize(new GUIContent(label)).x + 16;
            var box = new Rect(screen.x - width / 2, Screen.height - screen.y - 24, width, 24);
            GUI.Box(box, GUIContent.none);
            GUI.Label(new Rect(box.x + 8, box.y + 2, width, 22), label);
        }

        private void Update()
        {
            marker.transform.localPosition = Vector3.up * (.3f + Mathf.Sin(Time.time * 5f) * .08f);
            if (!inventory || GameplayFlow.IsFrozen || !Level1Manager.CanPlay) return;
            Vector2 player = inventory.transform.position;
            if ((player - (Vector2)origin).sqrMagnitude > .75f * .75f ||
                !CombatSight.IsClear(origin, player, gameObject, inventory.gameObject)) return;
            inventory.ReceiveLoot(gold, item);
            HitEffect.Create(marker.transform.position, Color.yellow, false);
            Destroy(gameObject);
        }
    }
}
