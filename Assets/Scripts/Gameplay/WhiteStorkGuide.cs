using UnityEngine;
using UnityEngine.InputSystem;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class WhiteStorkGuide : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private GiengLangAdventure adventure;
        [SerializeField] private DinhLangEncounter encounter;
        [SerializeField] private Sprite[] flightFrames;
        [SerializeField] private Sprite fragmentIcon;

        private SpriteRenderer bird;
        private Camera view;
        private Transform firstFragment;
        private Vector3 velocity;
        private string objective;
        private float hintUntil;
        private float checkObjectiveAt;
        private GUIStyle titleStyle;
        private GUIStyle messageStyle;
        private readonly GUIContent speech = new();
        private static readonly Color BubbleOutline = new(.36f, .24f, .14f, .99f);
        private static readonly Color BubblePaper = new(.98f, .91f, .76f, .98f);

        private void Start()
        {
            bird = GetComponent<SpriteRenderer>();
            view = Camera.main;
            var fragment = FindFirstObjectByType<DrumFragment>();
            if (fragment) firstFragment = fragment.transform;
            transform.position = player.transform.position + new Vector3(.95f, 1.15f, 0f);
        }

        private void LateUpdate()
        {
            Vector3 desired = player.transform.position + new Vector3(.95f, 1.15f + Mathf.Sin(Time.unscaledTime * 4f) * .12f, 0f);
            if ((desired - transform.position).sqrMagnitude > 36f)
            {
                velocity = Vector3.zero;
                transform.position = desired;
            }
            else transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, .18f, 12f, Time.unscaledDeltaTime);
            bird.sprite = flightFrames[Mathf.FloorToInt(Time.unscaledTime * 7f) % flightFrames.Length];
            Transform fragment = adventure && adventure.PuzzleSolved && !adventure.HasFragment ? adventure.Fragment : firstFragment;
            bool nearFragment = fragment && fragment.gameObject.activeInHierarchy &&
                Vector2.Distance(player.transform.position, fragment.position) < 4f;
            bird.color = nearFragment ? new Color(1f, .95f, .62f) : Color.white;

            bool asked = Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame;
            if (!asked && Time.unscaledTime < checkObjectiveAt) return;
            checkObjectiveAt = Time.unscaledTime + .15f;
            string latestObjective = GetObjective();
            if (latestObjective == objective && !asked) return;
            objective = latestObjective;
            hintUntil = Time.unscaledTime + 5f;
        }

        private string GetObjective()
        {
            if (encounter && encounter.IsInCourtyard)
            {
                if (encounter.IsDefeated) return "Thủy Ảnh đã tan. Đến bệ trống và nhấn E để ghép lại.";
                if (encounter.GuardsCanAttack)
                    return encounter.HasCourtyardGuards
                        ? "Hạ Bóng Rơm và Ma Nước ở hai bên sân. Thấy quái lấy đà thì né sang một bên."
                        : "Đến bậc đá giữa sân và nhấn E để gọi Thủy Ảnh.";
                if (encounter.IsWeakPointExposed) return "Đánh vào mảnh trống đang sáng trên ngực Thủy Ảnh!";
                return "Né vòng đỏ và dải sóng. Sau ba đòn, Thủy Ảnh sẽ lộ điểm yếu.";
            }
            if (adventure)
            {
                if (adventure.IsGameOver) return "Đã hết lượt thử. Nhấn R để chơi lại Giếng Làng.";
                if (adventure.IsDraining) return "Nước đang rút. Chờ dòng chảy lắng xuống rồi qua bờ.";
                if (!adventure.PuzzleSolved) return $"Giải ba câu đố để nước rút ({adventure.SolvedPedestals}/3). Nhấn E tại bệ đá hoặc đèn lưu.";
                if (!adventure.HasFragment) return "Nước đã rút. Mảnh trống phát sáng ở phía đông nam giếng. Nhấn E để nhặt.";
                if (!DrumFragments.HasBoth) return "Mảnh thứ nhất còn ở Cánh Đồng. Bắt đầu từ Level 1 để mang đủ hai mảnh.";
                if (Vector2.Distance(player.transform.position, adventure.PathToCourtyard.position) < 2f)
                    return "Đến lối về đình rồi. Nhấn E để đi tiếp.";
                return "Đủ hai mảnh trống rồi. Theo lối phía đông về đình làng.";
            }
            var level = Level1Manager.Instance;
            if (level == null) return null;
            if (level.FragmentCollected) return "Mang mảnh trống tới Giếng Làng. Chọn Đến Giếng Làng trên màn thắng.";
            if (!level.HasKey) return "Tìm chìa khóa. Nhấn E ở đèn để lưu điểm hồi sinh.";
            if (!level.GateOpen) return "Đã có chìa khóa. Tìm cổng phòng tím rồi nhấn E.";
            return "Cổng đã mở. Tiến vào phòng tím để thu hồi mảnh trống.";
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !view || (adventure && adventure.QuizOpen)) return;
            string notice = adventure && !encounter.IsInCourtyard ? adventure.InteractionHint ?? adventure.Notice : null;
            bool showHint = Time.unscaledTime < hintUntil;
            string message = notice ?? (showHint ? objective : null);
            PrepareStyles();
            float scale = Mathf.Clamp(Screen.height / 700f, .72f, 1.6f);
            float screenWidth = Screen.width / scale;
            float screenHeight = Screen.height / scale;
            var oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            if (adventure) DrawInventory(screenWidth);
            DrawSpeech(message, scale, screenWidth, screenHeight);
            GUI.matrix = oldMatrix;
        }

        private void PrepareStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 14 };
            SetTextColor(titleStyle, new Color(.39f, .22f, .12f));
            messageStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            SetTextColor(messageStyle, new Color(.22f, .17f, .12f));
        }

        private static void SetTextColor(GUIStyle style, Color color)
        {
            style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = color;
            style.onNormal.textColor = style.onHover.textColor = style.onActive.textColor = style.onFocused.textColor = color;
        }

        private void DrawSpeech(string message, float scale, float screenWidth, float screenHeight)
        {
            var bounds = bird.bounds;
            Vector3 point = view.WorldToScreenPoint(bounds.center + Vector3.up * bounds.extents.y);
            if (point.z <= 0f || point.x < 0f || point.x > Screen.width || point.y < 0f || point.y > Screen.height) return;
            var anchor = new Vector2(point.x / scale, (Screen.height - point.y) / scale);
            if (string.IsNullOrEmpty(message))
            {
                var key = new Rect(Mathf.Clamp(anchor.x + 13f, 5f, screenWidth - 29f),
                    Mathf.Clamp(anchor.y - 8f, 5f, screenHeight - 26f), 23f, 21f);
                DrawPaper(key);
                GUI.Label(new Rect(key.x + 5f, key.y, 16f, 21f), "H", titleStyle);
                return;
            }

            speech.text = message;
            float width = Mathf.Min(310f, screenWidth - 18f);
            float textHeight = messageStyle.CalcHeight(speech, width - 22f);
            float height = 30f + textHeight;
            bool right = anchor.x + width + 20f < screenWidth;
            float x = Mathf.Clamp(right ? anchor.x + 13f : anchor.x - width - 13f, 8f, screenWidth - width - 8f);
            bool above = anchor.y >= height + 22f;
            float y = Mathf.Clamp(above ? anchor.y - height - 13f : anchor.y + 18f,
                8f, Mathf.Max(8f, screenHeight - height - 12f));
            var box = new Rect(x, y, width, height);
            DrawTail(box, anchor, above, right);
            DrawPaper(box);
            GUI.Label(new Rect(box.x + 10f, box.y + 4f, width - 20f, 22f), "Cò Trắng  ·  H để hỏi", titleStyle);
            GUI.Label(new Rect(box.x + 10f, box.y + 25f, width - 20f, textHeight), speech, messageStyle);
        }

        private static void DrawTail(Rect box, Vector2 anchor, bool above, bool right)
        {
            float edgeY = above ? box.yMax - 2f : box.y + 2f;
            float baseX = Mathf.Clamp(anchor.x + (right ? 21f : -21f), box.x + 9f, box.xMax - 9f);
            float tipX = Mathf.Lerp(baseX, anchor.x, .65f);
            for (int row = 0; row < 6; row++)
            {
                float progress = row / 6f;
                float x = Mathf.Lerp(baseX, tipX, progress);
                float y = edgeY + row * (above ? 2f : -2f);
                float span = Mathf.Lerp(14f, 2f, progress);
                DinhLangDisplay.Fill(new Rect(x - span / 2f, y, span, 2f), BubbleOutline);
                if (span > 4f) DinhLangDisplay.Fill(new Rect(x - span / 2f + 2f, y, span - 4f, 2f), BubblePaper);
            }
        }

        private void DrawInventory(float width)
        {
            var badge = new Rect(width - 163f, 18f, 151f, encounter.IsInCourtyard ? 29f : 53f);
            DrawPaper(badge);
            int fragments = (DrumFragments.Collected & DrumFragmentId.CanhDong) != 0 ? 1 : 0;
            if (adventure.HasFragment) fragments++;
            if (fragmentIcon)
            {
                Texture2D texture = fragmentIcon.texture;
                Rect pixels = fragmentIcon.rect;
                var uv = new Rect(pixels.x / texture.width, pixels.y / texture.height,
                    pixels.width / texture.width, pixels.height / texture.height);
                GUI.DrawTextureWithTexCoords(new Rect(badge.x + 7f, badge.y + 4f, 22f, 22f), texture, uv, true);
            }
            GUI.Label(new Rect(badge.x + 34f, badge.y + 4f, 111f, 22f), $"Mảnh trống {fragments}/2", titleStyle);
            if (!encounter.IsInCourtyard)
                GUI.Label(new Rect(badge.x + 10f, badge.y + 27f, 131f, 22f), $"Lượt thử {adventure.Lives}", titleStyle);
        }

        private static void DrawPaper(Rect area)
        {
            DinhLangDisplay.Fill(area, BubbleOutline);
            DinhLangDisplay.Fill(new Rect(area.x + 2f, area.y + 2f, area.width - 4f, area.height - 4f), BubblePaper);
        }
    }
}
