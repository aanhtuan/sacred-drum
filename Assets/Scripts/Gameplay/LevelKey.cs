using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class LevelKey : MonoBehaviour
    {
        private void Awake() => GetComponent<Collider2D>().isTrigger = true;
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController>() == null) return;
            if (Level1Manager.Instance == null || !Level1Manager.Instance.CollectKey()) return;
            HitEffect.Create(transform.position, new Color(1f, .85f, .35f), false);
            gameObject.SetActive(false);
        }
    }
}
