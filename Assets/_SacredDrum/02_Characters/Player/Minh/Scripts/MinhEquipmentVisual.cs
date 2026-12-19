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
            animationView = GetComponent<MinhSpriteAnimation>();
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

        private Sprite upPose, downPose;
        private MinhSpriteAnimation animationView;
        private Texture2D staffTexture;
        private readonly Dictionary<FieldItem, Sprite> grips = new();

        private Sprite upStep, upReach, downReach, sidePose, sideReach;
        private Vector2? swingContact;

        private SpriteRenderer forearm, fist;

        private SpriteRenderer ArmLayer(string label, Texture2D atlas, Rect rect, float ppu)
        {
            var part = new GameObject(label).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.sharedMaterial = body.sharedMaterial;
            part.sprite = Sprite.Create(atlas, rect, Vector2.one * .5f, ppu, 0, SpriteMeshType.FullRect);
            part.enabled = false;
            return part;
        }

        private Vector2 Sleeve()
        {
            // Cuff centres in the original pose's top-left pixel coordinates.
            Vector2 pixel = original == upPose ? new(113, 178) :
                original == upStep ? new(108, 172) : original == upReach ? new(118, 164) :
                original == sidePose || original == sideReach ? new(108, 167) : new(162, 239);
            pixel.y = original.rect.height - pixel.y;
            Vector2 local = (pixel - original.pivot) / original.pixelsPerUnit;
            if (body.flipX) local.x = -local.x;
            return local;
        }

        private void Hold(Vector2 sleeve, Vector2 hand)
        {
            Vector2 delta = hand - sleeve;
            forearm.transform.localPosition = (sleeve + hand) * .5f;
            forearm.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            forearm.transform.localScale = new Vector3((delta.magnitude + .062f) / forearm.sprite.bounds.size.x, 1, 1);
            fist.transform.localPosition = hand;
            fist.flipX = body.flipX;
            fist.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(delta.y * 120, -32, 32) * (body.flipX ? -1 : 1));
            forearm.enabled = fist.enabled = weapon.enabled;
            forearm.color = fist.color = body.color;
            forearm.sortingLayerID = fist.sortingLayerID = body.sortingLayerID;
            bool north = original == upPose || original == upStep || original == upReach;
            bool side = original == sidePose || original == sideReach;
            forearm.sortingOrder = body.sortingOrder + (north ? -3 : side ? -1 : 2);
            weapon.sortingOrder = body.sortingOrder + (north ? -2 : 3);
            fist.sortingOrder = body.sortingOrder + (north ? -1 : 4);
            weapon.transform.localPosition = hand;
        }

        private void Start()
        {
            // Same cells, foot pivots and pixels/unit as the imported Up and Idle poses.
            var atlas = Resources.Load<Texture2D>("FieldItems/MinhUnarmed");
            if (!atlas) return;
            sheets[FieldItem.WoodStaff] = atlas;
            atlas = Resources.Load<Texture2D>("FieldItems/MinhGrip");
            if (!atlas) return;
            forearm = ArmLayer("Minh forearm", atlas, new Rect(768, 920, 128, 40), 410);
            fist = ArmLayer("Minh fist", atlas, new Rect(768, 984, 44, 40), 306);
            Sprite Pose(string label, int index, int width, int height, float x, float y, float ppu)
            {
                var rect = new Rect(index % 3 * 256, atlas.height - index / 3 * 448 - height, width, height);
                var pose = Sprite.Create(atlas, rect, new Vector2(x / width, y / height), ppu, 0, SpriteMeshType.FullRect);
                pose.name = label;
                return pose;
            }
            sidePose = Pose("Side_8", 0, 158, 313, 79, 13, 198.62f);
            sideReach = Pose("Side_8", 0, 158, 313, 64, 13, 198.62f);
            upPose = Pose("Up_8", 1, 147, 313, 61, 15, 197.93f);
            upStep = Pose("Up_9", 2, 142, 313, 55.5f, 15, 197.93f);
            upReach = Pose("Up_10", 3, 153, 313, 69.5f, 15, 197.93f);
            downPose = Pose("Idle_0", 4, 202, 443, 107, 23, 282.76f);
            downReach = Pose("Idle_1", 5, 201, 443, 106.5f, 23, 282.76f);
        }

        private void LateUpdate()
        {
            if (fist) fist.enabled = forearm.enabled = false;
            if (body.sprite != dressed) original = body.sprite;
            if (!original) { coat.enabled = weapon.enabled = false; return; }
            bool side = Mathf.Abs(swingDirection.x) > Mathf.Abs(swingDirection.y);
            bool aimed = swingDuration > 0 && Time.time < swingStart + swingDuration &&
                (!side || swingContact.HasValue || UsesCombatSheet) &&
                animationView.CurrentState == "StaffAttack" && !body.forceRenderingOff && upPose && downPose;
            if (aimed && UsesCombatSheet && DrawCombat()) return;
            if (aimed)
            {
                float t = (Time.time - swingStart) / swingDuration;
                bool extended = t >= .34f && t < .65f;
                original = side ? (extended ? sideReach : sidePose) : swingDirection.y > 0
                    ? extended ? upReach : t < .18f || t > .8f ? upPose : upStep
                    : extended ? downReach : downPose;
            }
            dressed = aimed || inventory.Weapon == FieldItem.WoodStaff ? original : Frame(FieldItem.WoodStaff, original);
            body.sprite = dressed ? dressed : original;
            if (body.forceRenderingOff && !airborne)
                airborne = transform.Find("Minh airborne")?.GetComponent<SpriteRenderer>();
            var visible = airborne && airborne.enabled ? airborne : body;
            if (visible != body) airborne.sprite = body.sprite;
            bool show = visible.enabled && !visible.forceRenderingOff;
            coat.enabled = show && inventory.Armor.HasValue;
            weapon.enabled = show && inventory.Weapon != FieldItem.WoodStaff && dressed;
            if (coat.enabled) Draw(visible, coat, inventory.Armor.Value, 1);
            if (aimed && show && dressed)
            {
                DrawThrust(side);
                return;
            }
            if (weapon.enabled)
            {
                Draw(visible, weapon, inventory.Weapon, 2);
                if (visible == body) AnimateWeapon();
            }
        }

        private enum Strike { Chop, Sweep, Thrust, Rising, Spin }
        private Strike strikeStyle;
        private float nextChainUntil;
        private bool IsStaff => inventory.Weapon is FieldItem.WoodStaff or FieldItem.BronzeStaff;

        private readonly Dictionary<(string, int), Sprite> combatCells = new();
        private readonly Dictionary<(string, int), Texture2D> combatPages = new();
        private bool IsSword => inventory.Weapon is FieldItem.IronSword or FieldItem.WaterSword or FieldItem.SpiritSword;
        private bool UsesCombatSheet => IsStaff || IsSword || inventory.Weapon is FieldItem.BronzeSpear or FieldItem.SealHammer;
        internal bool IsSpin => strikeStyle == Strike.Spin && (IsStaff || IsSword);

        private Sprite CombatCell(string layer, int cell, Strike action)
        {
            int page = (int)action;
            int index = page * 60 + cell;
            if (combatCells.TryGetValue((layer, index), out var cached)) return cached;
            if (!combatPages.TryGetValue((layer, page), out var sheet))
                combatPages[(layer, page)] = sheet = Resources.Load<Texture2D>("FieldItems/MinhCombat" + layer + page);
            if (!sheet) return null;
            var rect = new Rect(cell % 8 * 256, sheet.height - (cell / 8 + 1) * 256, 256, 256);
            // Pole weapons include 128px of padding on each side of the 512px source.
            bool padded = layer is "Spear" or "Hammer";
            var pivot = new Vector2(.5f, padded ? (128 + 512 * .22f) / 768 : .22f);
            var sprite = Sprite.Create(sheet, rect, pivot, padded ? 101f * 2 / 3 : 101, 0, SpriteMeshType.FullRect);
            sprite.name = layer + "_" + index;
            return combatCells[(layer, index)] = sprite;
        }

        private void Overlay(SpriteRenderer part, Sprite sprite, Color tint, int order)
        {
            part.enabled = sprite && body.enabled;
            part.sprite = sprite;
            part.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            part.transform.localScale = Vector3.one;
            part.flipX = body.flipX;
            part.color = body.color * tint;
            part.sortingLayerID = body.sortingLayerID;
            part.sortingOrder = body.sortingOrder + order;
        }

        private bool DrawCombat()
        {
            // Each page stores E, NE, N, SE, S. The clockwise turn is never mirrored.
            float degrees = Mathf.Atan2(swingDirection.y, Mathf.Abs(swingDirection.x)) * Mathf.Rad2Deg;
            int sector = Mathf.RoundToInt(degrees / 45);
            int row = sector >= 0 ? sector : 2 - sector;
            float t = Mathf.Clamp01((Time.time - swingStart) / swingDuration);
            int cell = IsSpin ? Mathf.Min(23, (int)(24 * t)) : row * 12 + Mathf.Min(11, (int)(12 * t));
            string layer = inventory.Weapon switch
            {
                FieldItem.BronzeSpear => "Spear",
                FieldItem.SealHammer => "Hammer",
                _ => IsSword ? "Sword" : "Staff"
            };
            // The original north chop swings sideways at impact. Match the forward grip instead.
            var poseAction = layer == "Hammer" && sector > 0 && cell % 12 is >= 5 and <= 8
                ? Strike.Thrust : strikeStyle;
            var pose = CombatCell("Body", cell, poseAction);
            var gear = CombatCell(layer, cell, strikeStyle);
            if (!pose || !gear) return false;
            body.flipX = !IsSpin && swingDirection.x < 0 && Mathf.Abs(sector) != 2;
            body.sprite = dressed = pose;
            var metal = inventory.Weapon switch
            {
                FieldItem.BronzeStaff => new Color(1.45f, 1.38f, .84f),
                FieldItem.WaterSword => new Color(.4f, .92f, 1.2f),
                FieldItem.SpiritSword => new Color(1.12f, .63f, 1.3f),
                _ => Color.white
            };
            Overlay(weapon, gear, metal, 2);
            var fabric = inventory.Armor switch
            {
                FieldItem.Leather => new Color(.68f, .37f, .19f),
                FieldItem.Bamboo => new Color(.55f, .68f, .32f),
                FieldItem.BronzeArmor => new Color(.96f, .61f, .24f),
                FieldItem.WaterArmor => new Color(.15f, .72f, .92f),
                FieldItem.SpiritArmor => new Color(.74f, .48f, 1f),
                _ => new Color(.78f, .72f, .64f)
            };
            Overlay(coat, inventory.Armor.HasValue ? CombatCell("Tunic", cell, poseAction) : null, fabric, 1);
            return true;
        }

        private void DrawThrust(bool side)
        {
            float t = Mathf.Clamp01((Time.time - swingStart) / swingDuration);
            float strike = Mathf.SmoothStep(0f, 1f, t / .439f);
            float release = Mathf.SmoothStep(0f, 1f, (t - .439f) / .561f);
            float reach = strike * (1f - release);
            bool up = swingDirection.y > 0;
            Vector2 sleeve = Sleeve();
            float windup = Mathf.Sin(strike * Mathf.PI);
            float sign = side ? Mathf.Sign(swingDirection.x) : up ? -1f : 1f;
            float lift = strikeStyle switch
            {
                Strike.Chop => .18f * (1 - strike) - .09f * Mathf.Sin(release * Mathf.PI),
                Strike.Sweep => -.105f * (1 - strike) + .145f * Mathf.Sin(release * Mathf.PI),
                _ => .035f * (1 - reach)
            };
            float extension = strikeStyle == Strike.Thrust ? .19f : .115f;
            Vector2 hand = sleeve + Vector2.right * (body.flipX ? -.078f : .078f)
                + swingDirection * (.045f + extension * reach - .04f * windup)
                + new Vector2(-swingDirection.y, swingDirection.x) * (lift * sign);
            if (!side && up) hand.x = Mathf.Max(hand.x, sleeve.x + .1f);
            Vector2 contact = swingContact ?? (swingDirection * 1.5f + Vector2.up * .3f);
            Vector2 aim = (contact - hand).normalized;
            if (Vector2.Dot(aim, swingDirection) < .35f) aim = swingDirection;
            // All paths cross the same aim line on the StaffImpact event (0.36 / 0.82).
            float arc = strikeStyle switch
            {
                Strike.Chop => 78f * (1 - strike) + 15f * windup - 22f * Mathf.Sin(release * Mathf.PI),
                Strike.Sweep => -66f * (1 - strike) + 67f * Mathf.Sin(release * Mathf.PI),
                _ => 15f * (1 - reach)
            };
            float angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg + sign * arc;
            weapon.transform.localScale = Vector3.one;
            weapon.sprite = Grip(inventory.Weapon);
            weapon.enabled = weapon.sprite;
            weapon.flipX = false;
            weapon.color = body.color;
            weapon.sortingLayerID = body.sortingLayerID;
            Hold(sleeve, hand);
            weapon.transform.localRotation = Quaternion.Euler(0, 0, angle);
        }

        private Sprite Grip(FieldItem item)
        {
            if (grips.TryGetValue(item, out var cached)) return cached;
            if (item == FieldItem.WoodStaff)
            {
                // A single uninterrupted shaft, pivoted at Minh's grip.
                staffTexture = new Texture2D(96, 10, TextureFormat.RGBA32, false);
                for (int x = 0; x < 96; x++)
                for (int y = 0; y < 10; y++)
                {
                    int edge = Mathf.Min(y, 9-y);
                    int inset = x > 85 || x < 5 ? 0 : 2;
                    Color32 color = edge < inset ? new Color32(0,0,0,0) :
                        edge == inset || x == 0 || x == 95 ? new Color32(61,32,18,255) :
                        y > 4 ? new Color32(225,163,90,255) : new Color32(151,84,42,255);
                    staffTexture.SetPixel(x,y,color);
                }
                staffTexture.Apply(false, true);
                var staff = Sprite.Create(staffTexture, new Rect(0,0,96,10), new Vector2(.18f,.5f), 101);
                return grips[item] = staff;
            }
            // Cell 68 is the fully extended grip shared by the equipment atlases.
            if (!sheets.TryGetValue(item, out var sheet))
                sheets[item] = sheet = Resources.Load<Texture2D>("FieldItems/Minh" + item);
            if (!sheet) return null;
            return grips[item] = Sprite.Create(sheet, new Rect(5 * Cell, sheet.height - 8 * Cell, Cell, Cell),
                new Vector2(140, 105) / Cell, 58, 0, SpriteMeshType.FullRect);
        }

        private Vector2 swingDirection;
        private float swingStart, swingDuration;

        internal void BeginSwing(Vector2 direction, float duration, Vector2? contact)
        {
            if (IsStaff || IsSword)
            {
                strikeStyle = Time.time < nextChainUntil ? (Strike)(((int)strikeStyle + 1) % 5) : Strike.Chop;
                nextChainUntil = Time.time + duration + .85f;
            }
            else strikeStyle = inventory.Weapon switch
            {
                FieldItem.SealHammer => Strike.Chop,
                FieldItem.BronzeSpear => Strike.Thrust,
                _ => Strike.Sweep
            };
            swingContact = contact;
            swingDirection = direction;
            swingStart = Time.time;
            swingDuration = duration;
        }

        // Offset the gear around the grip, keeping the clip's single StaffImpact event.
        private void AnimateWeapon()
        {
            if (swingDuration <= 0 || Time.time >= swingStart + swingDuration ||
                !original.name.StartsWith("StaffAttack_")) return;
            float t = (Time.time - swingStart) / swingDuration;
            float strike = Mathf.Clamp01(t / .434f);
            float recover = Mathf.Clamp01((t - .434f) / .566f);
            float reach = Mathf.Sin(strike * 1.57f) * (1 - recover);
            float angle = 0;
            Vector3 offset = Vector3.zero;
            switch (inventory.Weapon)
            {
                case FieldItem.BronzeSpear:
                    offset = swingDirection * (.34f * reach - .15f * Mathf.Sin(strike * Mathf.PI));
                    break;
                case FieldItem.SealHammer:
                    angle = (32 * Mathf.Sin(strike * Mathf.PI) - 18 * strike) * (1 - recover);
                    offset = Vector3.up * (.16f * Mathf.Sin(strike * Mathf.PI) - .10f * reach);
                    break;
                case FieldItem.TwinBlades:
                    angle = 28 * Mathf.Sin(4 * Mathf.PI * t);
                    break;
                case FieldItem.IronSword:
                case FieldItem.WaterSword:
                case FieldItem.SpiritSword:
                    angle = 34 * Mathf.Sin(2 * Mathf.PI * t);
                    offset = swingDirection * (.12f * reach);
                    break;
                default: return;
            }
            var pivot = body.bounds.center + Vector3.right * (body.flipX ? -.14f : .14f);
            weapon.transform.RotateAround(pivot, Vector3.forward, body.flipX ? -angle : angle);
            weapon.transform.position += offset;
        }

        private void Draw(SpriteRenderer visible, SpriteRenderer layer, FieldItem item, int order)
        {
            layer.sprite = Frame(item, original);
            layer.transform.SetPositionAndRotation(visible.transform.position, visible.transform.rotation);
            layer.transform.localScale = visible == body ? Vector3.one : visible.transform.localScale;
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
            foreach (var cell in combatCells.Values) Destroy(cell);
            foreach (var frame in frames.Values) Destroy(frame);
            foreach (var grip in grips.Values) Destroy(grip);
            if (fist) Destroy(fist.sprite);
            if (forearm) Destroy(forearm.sprite);
            Destroy(sidePose);
            Destroy(sideReach);
            Destroy(upPose);
            Destroy(upStep);
            Destroy(upReach);
            Destroy(downPose);
            Destroy(downReach);
            if (staffTexture) Destroy(staffTexture);
        }
    }
}
