using UnityEngine;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class WaterTrapPlate : MonoBehaviour
    {
        [SerializeField] private ZoneHazardTrap trap;
        [SerializeField] private SpriteRenderer plate;
        [SerializeField] private AudioSource sound;
        [SerializeField] private AudioClip stoneContact;
        private const float ReboundTime = .22f;
        private float struckAt = -10f;

        public bool CanTrigger => trap && trap.CanTriggerRemotely;

        public void Strike()
        {
            if (sound && stoneContact) sound.PlayOneShot(stoneContact, .5f);
            struckAt = Time.time;
            trap.TriggerRemotely();
        }

        private void Update()
        {
            float impact = 1f - Mathf.Clamp01((Time.time - struckAt) / ReboundTime);
            plate.color = Color.Lerp(CanTrigger ? Color.white : new Color(.63f, .64f, .58f), new Color(1f, .86f, .57f), impact);
        }
    }
}
