using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed class DinhLangEnding : MonoBehaviour
    {
        private static readonly Color Gold = new(1f, 0.78f, 0.47f);
        private static readonly Color Cream = new(0.98f, 0.94f, 0.85f);
        private GUIStyle heading;
        private GUIStyle body;
        private GUIStyle message;

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;

            heading ??= CreateStyle(38, Gold);
            body ??= CreateStyle(20, Cream);
            message ??= CreateStyle(17, Gold);

            float scale = Mathf.Min(Screen.width / 900f, Screen.height / 670f);
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            float x = (width - 680f) / 2f;
            float y = height - 312f;

            var originalMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            DinhLangDisplay.Fill(new Rect(x, y, 680f, 273f), new Color(0.055f, 0.043f, 0.07f, 0.96f));
            DinhLangDisplay.Fill(new Rect(x, y, 680f, 2f), Gold);
            GUI.Label(new Rect(x + 24f, y + 16f, 632f, 53f), "Người Giữ Hồn Trống", heading);
            GUI.Label(new Rect(x + 34f, y + 71f, 612f, 112f),
                "Tiếng trống vang khắp An Mộc. Dân làng tìm lại ký ức, cùng sửa con mương cũ và dẫn nước về cánh đồng.", body);
            GUI.Label(new Rect(x + 36f, y + 176f, 608f, 77f),
                "Chiếc trống lưu giữ những bài học được truyền lại từ thế hệ trước.", message);
            GUI.matrix = originalMatrix;
        }

        private static GUIStyle CreateStyle(int size, Color tint)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = size,
                wordWrap = true
            };
            style.normal.textColor = tint;
            return style;
        }
    }
}
