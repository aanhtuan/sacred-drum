using UnityEngine;
using UnityEngine.UIElements;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class Level1Hud : MonoBehaviour
    {
        // The campaign canvas owns the clock, boss, inventory and chapter result.
        private void Start()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root != null) root.style.display = DisplayStyle.None;
        }
    }
}
