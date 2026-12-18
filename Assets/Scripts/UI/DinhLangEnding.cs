using UnityEngine;
using UnityEngine.InputSystem;

namespace SacredDrum.Gameplay
{
    public sealed class DinhLangEnding : MonoBehaviour
    {
        private bool leaving;
        private void Start() => _ = new FieldInventoryCanvas(transform, Replay);
        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Replay();
        }

        private void Replay()
        {
            if (leaving) return;
            leaving = true;
            FieldInventory.ReturnToTitle();
        }
    }
}
