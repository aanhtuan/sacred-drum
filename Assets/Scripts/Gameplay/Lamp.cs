using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(Collider2D), typeof(SafeZone))]
    public sealed class Lamp : MonoBehaviour
    {
        [SerializeField] private Sprite litSprite;
        internal readonly CheckpointRest Rest = new();
        private PlayerController nearbyPlayer;
        private SpriteRenderer sprite;
        private Collider2D checkpointZone;
        public bool IsLit { get; private set; }
        public bool IsActive => Level1Manager.Instance != null && Level1Manager.Instance.ActiveLamp == this;

        private void Awake()
        {
            checkpointZone = GetComponent<Collider2D>();
            checkpointZone.isTrigger = true;
            sprite = GetComponent<SpriteRenderer>();
            if (sprite)
            {
                sprite.sortingOrder = 41;
                sprite.sprite = Resources.Load<Sprite>("FieldArt/Lantern");
                litSprite = Resources.Load<Sprite>("FieldArt/LanternLit");
            }
        }

        private void Update()
        {
            if (nearbyPlayer && nearbyPlayer.CanControl && nearbyPlayer.InteractPressed) Activate();
            if (sprite == null) return;
            sprite.color = Tint(IsActive, IsLit);
        }

        internal static Color Tint(bool active, bool lit) => active ? new Color(1f, .9f, .55f) : lit ? new Color(.75f, .85f, .65f) : new Color(.6f, .6f, .65f);

        public void Activate()
        {
            Level1Manager.Instance?.ActivateLamp(this);
        }

        internal bool ContainsPlayer(PlayerHealth player)
        {
            return checkpointZone && checkpointZone.enabled &&
                player.TryGetComponent<Collider2D>(out var body) && body.enabled &&
                checkpointZone.Distance(body).isOverlapped;
        }

        public void Light()
        {
            if (IsLit) return;
            IsLit = true;
            if (sprite && litSprite) sprite.sprite = litSprite;
            HitEffect.Create(transform.position + Vector3.up * .4f, new Color(1f, .85f, .4f), false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null) return;
            nearbyPlayer = player;
        }
        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController>() == nearbyPlayer) nearbyPlayer = null;
        }
    }
}
