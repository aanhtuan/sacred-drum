using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class HidingGrass : MonoBehaviour
    {
        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerStealth stealth = other.GetComponent<PlayerStealth>();
            if (stealth != null) stealth.SetHidden(true);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            PlayerStealth stealth = other.GetComponent<PlayerStealth>();
            if (stealth != null) stealth.SetHidden(false);
        }
    }
}
