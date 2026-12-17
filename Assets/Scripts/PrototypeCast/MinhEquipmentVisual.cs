using System.Collections.Generic;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    // Keep the Animator's timing, foot pivot, tint and left/right mirroring.
    [DefaultExecutionOrder(300)]
    public sealed class MinhEquipmentVisual : MonoBehaviour
    {
        private const int Cell = 224;
        private readonly Dictionary<(FieldItem, Sprite), Sprite> frames = new();
        private readonly Dictionary<FieldItem, Texture2D> sheets = new();
        private FieldInventory inventory;
        private SpriteRenderer body, coat, weapon, airborne;
        private Sprite original, dressed;

        private void Awake()
        {
            inventory = GetComponent<FieldInventory>();
            body = GetComponent<SpriteRenderer>();
            weapon = new GameObject("Minh weapon").AddComponent<SpriteRenderer>();
            weapon.transform.SetParent(transform, false);
            weapon.sharedMaterial = body.sharedMaterial;
            weapon.enabled = false;
            coat = new GameObject("Minh armor").AddComponent<SpriteRenderer>();
            coat.transform.SetParent(transform, false);
            coat.sharedMaterial = body.sharedMaterial;
            coat.enabled = false;
        }

        private void LateUpdate()
        {
            if (body.sprite != dressed) original = body.sprite;
            if (!original) { coat.enabled = weapon.enabled = false; return; }
            dressed = inventory.Weapon == FieldItem.WoodStaff ? original : Frame(FieldItem.WoodStaff, original);
            body.sprite = dressed ? dressed : original;
            if (body.forceRenderingOff && !airborne)
                airborne = transform.Find("Minh airborne")?.GetComponent<SpriteRenderer>();
            var visible = airborne && airborne.enabled ? airborne : body;
            if (visible != body) airborne.sprite = body.sprite;
            bool show = visible.enabled && !visible.forceRenderingOff;
            coat.enabled = show && inventory.Armor.HasValue;
            weapon.enabled = show && inventory.Weapon != FieldItem.WoodStaff && dressed;
            if (coat.enabled) Draw(visible, coat, inventory.Armor.Value, 1);
            if (weapon.enabled) Draw(visible, weapon, inventory.Weapon, 2);
        }

        private void Draw(SpriteRenderer visible, SpriteRenderer layer, FieldItem item, int order)
        {
            layer.sprite = Frame(item, original);
            layer.transform.SetPositionAndRotation(visible.transform.position, visible.transform.rotation);
            layer.flipX = visible.flipX;
            layer.color = visible.color;
            layer.sortingLayerID = visible.sortingLayerID;
            layer.sortingOrder = visible.sortingOrder + order;
        }

        private Sprite Frame(FieldItem item, Sprite pose)
        {
            if (frames.TryGetValue((item, pose), out var cached)) return cached;
            int split = pose.name.LastIndexOf('_');
            if (split < 0 || !int.TryParse(pose.name.Substring(split + 1), out int index)) return null;
            int start = pose.name.Substring(0, split) switch
            {
                "Idle" => 0, "Side" => 8, "Up" => 24, "Run" => 40,
                "Crouch" => 48, "Jump" => 56, "StaffAttack" => 64, _ => -1
            };
            if (start < 0) return null;
            bool basePose = item == FieldItem.WoodStaff;
            if (!sheets.TryGetValue(item, out var texture))
                sheets[item] = texture = Resources.Load<Texture2D>(basePose ? "FieldItems/MinhUnarmed" : "FieldItems/Minh" + item);
            if (!texture) return null;
            index += start;
            // The cleaned body is packed at its original pixel resolution. Only gear uses a normalized cell.
            float scale = basePose ? 1 : 156f / pose.rect.height;
            var rect = basePose
                ? new Rect(index % 8 * 384, texture.height - index / 8 * 448 - pose.rect.height, pose.rect.width, pose.rect.height)
                : new Rect(index % 9 * Cell, texture.height - (index / 9 + 1) * Cell, Cell, Cell);
            var pivot = basePose ? pose.pivot / pose.rect.size :
                new Vector2(Mathf.Round((Cell - pose.rect.width * scale) * .5f) + pose.pivot.x * scale,
                    34 + pose.pivot.y * scale) / Cell;
            var sprite = Sprite.Create(texture, rect, pivot, pose.pixelsPerUnit * scale, 0, SpriteMeshType.FullRect);
            sprite.name = (basePose ? "Minh" : item.ToString()) + "_" + pose.name;
            frames.Add((item, pose), sprite);
            return sprite;
        }

        private void OnDestroy()
        {
            foreach (var frame in frames.Values) Destroy(frame);
        }
    }
}
