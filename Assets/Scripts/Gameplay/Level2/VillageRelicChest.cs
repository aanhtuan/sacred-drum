using UnityEngine;
using UnityEngine.InputSystem;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class VillageRelicChest : MonoBehaviour
    {
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private int goldReward = 25;
        [SerializeField] private FieldItem bonusRecovery = FieldItem.SmallElixir;
        [SerializeField] private float interactRadius = 1.65f;

        private SpriteRenderer sr;
        private Transform player;
        private FieldInventory inventory;
        private bool opened;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (closedSprite) sr.sprite = closedSprite;
        }

        private void Start()
        {
            var p = FindAnyObjectByType<PlayerController>();
            if (p)
            {
                player = p.transform;
                inventory = p.GetComponent<FieldInventory>();
            }
        }

        private void Update()
        {
            if (opened || !player || GameplayFlow.IsFrozen || FieldInventoryView.IsOpen) return;
            if (Vector2.Distance(player.position, transform.position) > interactRadius) return;
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                OpenChest();
        }

        private void OpenChest()
        {
            opened = true;
            if (openSprite) sr.sprite = openSprite;
            HitEffect.Create(transform.position + Vector3.up * .35f, new Color(1f, .86f, .38f), false);

            if (!inventory) inventory = FindAnyObjectByType<FieldInventory>();
            if (inventory)
            {
                FieldItem? gear = inventory.RollGearDrop(.55f);
                FieldItem rewardItem = gear ?? bonusRecovery;
                inventory.ReceiveLoot(goldReward, rewardItem);
                var data = FieldItemCatalog.Get(rewardItem);
                FindAnyObjectByType<GiengLangAdventure>()?.ShowExternalNotice(
                    $"Mở rương cổ: +{goldReward} vàng · Nhận {data.Name}!", 4f);
            }
        }

        private void OnGUI()
        {
            if (opened || Event.current.type != EventType.Repaint || !player || FieldInventoryView.IsOpen || GameplayFlow.IsFrozen) return;
            if (Vector2.Distance(player.position, transform.position) > interactRadius) return;
            Vector3 screen = Camera.main ? Camera.main.WorldToScreenPoint(transform.position + Vector3.up * .95f) : Vector3.zero;
            if (screen.z <= 0f) return;
            var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
            style.normal.textColor = new Color(1f, .92f, .62f);
            GUI.Box(new Rect(screen.x - 58f, Screen.height - screen.y - 22f, 116f, 24f), "E · Mở rương", style);
        }
    }
}
