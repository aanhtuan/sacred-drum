using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class DrumFragment : MonoBehaviour
    {
        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            if (TryGetComponent<SpriteRenderer>(out var visual))
                visual.sprite = Resources.Load<Sprite>("FieldArt/DrumPiece");
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController>() == null || Level1Manager.Instance == null) return;
            Level1Manager.Instance.CollectFragment();
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
