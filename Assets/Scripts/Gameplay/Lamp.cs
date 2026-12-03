using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(Collider2D), typeof(SafeZone))]
    public sealed class Lamp : MonoBehaviour
    {
        [SerializeField] private Sprite litSprite;
        private PlayerController nearbyPlayer;
        private SpriteRenderer sprite;
        public bool IsLit { get; private set; }
        public bool IsActive => Level1Manager.Instance != null && Level1Manager.Instance.ActiveLamp == this;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            sprite = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            if (nearbyPlayer != null && nearbyPlayer.InteractPressed) Activate();
            if (sprite == null) return;
            sprite.color = IsActive ? new Color(1f, .9f, .55f) : IsLit ? new Color(.75f, .85f, .65f) : new Color(.6f, .6f, .65f);
        }

        public void Activate()
        {
            Level1Manager.Instance?.ActivateLamp(this);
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
            if (Level1Manager.CanPlay) Level1Manager.Instance?.ShowMessage("E — Lưu điểm hồi sinh tại đèn", 3f);
        }
        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController>() == nearbyPlayer) nearbyPlayer = null;
        }
    }
}
