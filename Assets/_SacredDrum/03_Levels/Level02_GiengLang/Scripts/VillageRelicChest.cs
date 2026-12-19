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
        internal bool Opened => opened;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            var saved = FieldInventory.LoadedPoint;
            opened = saved?.chests != null && System.Array.IndexOf(saved.chests, name) >= 0;
            sr.sprite = opened ? openSprite : closedSprite;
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
                if (Random.value < .80f) FieldLoot.DropSoul(inventory, Vector3.MoveTowards(transform.position, player.position, .55f), true);
                FieldItem? gear = inventory.RollGearDrop(.55f);
                FieldItem rewardItem = gear ?? bonusRecovery;
                inventory.ReceiveLoot(goldReward, rewardItem);
                var data = FieldItemCatalog.Get(rewardItem);
                FindAnyObjectByType<GiengLangAdventure>()?.ShowExternalNotice(
                    $"Mở rương cổ: +{goldReward} vàng · Nhận {data.Name}!", 4f);
            }
        }
    }
}
