using UnityEngine;
using UnityEngine.InputSystem;

namespace SacredDrum.Gameplay
{
    public sealed class StructureSwitch : MonoBehaviour
    {
        [SerializeField] private GameObject openSection;
        [SerializeField] private GameObject closedSection;
        [SerializeField, Min(1f)] private float switchTime = 12f;
        [SerializeField, Min(0f)] private float warningSeconds = 2f;
        private float nextSwitchTime;
        private bool isOpen;

        public bool IsOpen => isOpen;
        public bool IsWarning => nextSwitchTime - Time.time <= warningSeconds;

        private void Start()
        {
            nextSwitchTime = Time.time + switchTime;
            ApplyState();
        }

        private void Update()
        {
            if ((Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) || Time.time >= nextSwitchTime)
                Switch();
        }

        private void Switch()
        {
            isOpen = !isOpen;
            nextSwitchTime = Time.time + switchTime;
            ApplyState();
        }

        private void ApplyState()
        {
            if (openSection != null) openSection.SetActive(isOpen);
            if (closedSection != null) closedSection.SetActive(!isOpen);
        }
    }
}
