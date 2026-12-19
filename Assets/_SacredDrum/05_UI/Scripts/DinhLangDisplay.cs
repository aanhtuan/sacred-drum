using UnityEngine;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class DinhLangDisplay : MonoBehaviour
    {
        private static readonly Color Panel = new(0.028f, 0.054f, 0.077f, 0.91f);
        private static readonly Color Gold = new(0.91f, 0.72f, 0.43f);
        private static readonly Color Text = new(0.96f, 0.94f, 0.88f);

        private DinhLangEncounter encounter;
        private GUIStyle label;

        private void Start()
        {
            encounter = GetComponent<DinhLangEncounter>();
            // Keep the legacy prompt only for scenes without the campaign HUD.
            if (FindAnyObjectByType<FieldInventory>()) enabled = false;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || GameplayFlow.IsReading) return;
            var prompt = encounter.Prompt;
            if (string.IsNullOrEmpty(prompt)) return;

            label ??= new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            float scale = Mathf.Clamp(Screen.height / 720f, 0.62f, Screen.width / 520f);
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            var originalMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            if (!string.IsNullOrEmpty(prompt))
            {
                float panelWidth = Mathf.Min(590f, width - 24f);
                var box = new Rect((width - panelWidth) / 2f, height - 70f, panelWidth, 51f);
                Fill(box, Panel);
                Fill(new Rect(box.x, box.y, box.width, 2f), Gold);
                Label(box, prompt, Text, TextAnchor.MiddleCenter);
            }
            GUI.matrix = originalMatrix;
        }

        private void Label(Rect area, string text, Color color, TextAnchor anchor)
        {
            label.alignment = anchor;
            label.normal.textColor = color;
            GUI.Label(area, text, label);
        }

        internal static void Fill(Rect area, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
