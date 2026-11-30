using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(PlayerController))]
    public sealed class HandLantern : MonoBehaviour
    {
        [SerializeField] private float brightIntensity = 1.2f;
        [SerializeField] private float dimIntensity = 0f;
        private Light2D lightSource;

        public bool IsOn { get; private set; }

        private void Awake()
        {
            lightSource = GetComponent<Light2D>();
            SetState(false);
        }

        private void Update()
        {
            if (Level1Manager.CanPlay && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) SetState(!IsOn);
        }

        private void SetState(bool enabled)
        {
            IsOn = enabled;
            if (lightSource != null) lightSource.intensity = enabled ? brightIntensity : dimIntensity;
        }
    }
}
