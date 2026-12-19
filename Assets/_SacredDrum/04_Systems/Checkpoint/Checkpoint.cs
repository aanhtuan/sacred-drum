using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class Checkpoint : MonoBehaviour
    {
        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerHealth health = other.GetComponent<PlayerHealth>();
            if (health != null) health.SetCheckpoint(transform.position);
        }
    }
}
