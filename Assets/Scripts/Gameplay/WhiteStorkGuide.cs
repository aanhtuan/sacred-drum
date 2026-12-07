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
        [SerializeField, Min(1f)] private float appearanceDuration = 4f;
        [SerializeField, Range(.1f, 1f)] private float sizeMultiplier = .6f;

        private SpriteRenderer bird;
        private Camera view;
        private Transform firstFragment;
        private Vector3 velocity;
        private Vector2 followDirection;
        private string objective;
        private float appearedAt;
        private float visibleUntil;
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
            transform.localScale *= sizeMultiplier;
            if (!player) { bird.enabled = false; enabled = false; return; }
            followDirection = player.LastFacingDirection;
            ShowGuide();
        }

        private void LateUpdate()
        {
            bool asked = Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame;
            if (asked && Time.timeScale > 0f && !(adventure && adventure.QuizOpen)) ShowGuide();
            if (Time.time >= visibleUntil) { bird.enabled = false; return; }

            FollowPlayer();
            UpdateAppearance();
            if (Time.time < checkObjectiveAt) return;
            checkObjectiveAt = Time.time + .15f;
            objective = GetObjective();
        }

        private void ShowGuide()
        {
            bool wasHidden = !bird.enabled || Time.time >= visibleUntil;
            appearedAt = Time.time;
            visibleUntil = appearedAt + appearanceDuration;
            objective = GetObjective();
            if (wasHidden)
            {
                followDirection = player.LastFacingDirection;
                transform.position = GetFollowPosition();
                transform.rotation = Quaternion.identity;
                velocity = Vector3.zero;
            }
            bird.color = new Color(1f, 1f, 1f, 0f);
            bird.enabled = true;
        }

        private Vector3 GetFollowPosition()
        {
            float flightTime = Time.time - appearedAt;
            Vector2 side = new(-followDirection.y, followDirection.x);
            Vector2 offset = -followDirection * .9f + side * .22f;
            offset.x += Mathf.Sin(flightTime * 1.8f) * .06f;
            offset.y += .85f + Mathf.Sin(flightTime * 3f) * .08f;
            offset.y += (1f - Mathf.Clamp01((visibleUntil - Time.time) / .4f)) * .3f;
            return player.transform.position + (Vector3)offset;
        }

        private void FollowPlayer()
        {
            if (player.MoveInput.sqrMagnitude > .01f)
                followDirection = Vector2.Lerp(followDirection, player.MoveInput.normalized,
                    1f - Mathf.Exp(-4f * Time.deltaTime));
            Vector3 desired = GetFollowPosition();
            if ((desired - transform.position).sqrMagnitude > 36f)
            {
                velocity = Vector3.zero;
                transform.position = desired;
            }
            else transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, .32f, 9f, Time.deltaTime);
            if (Mathf.Abs(velocity.x) > .15f) bird.flipX = velocity.x < 0f;
            float bank = Mathf.Clamp(velocity.y * (bird.flipX ? -3f : 3f), -8f, 8f);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, 0f, bank),
                1f - Mathf.Exp(-5f * Time.deltaTime));
        }

        private void UpdateAppearance()
        {
            if (flightFrames != null && flightFrames.Length > 0)
            {
                int cycleLength = Mathf.Max(1, flightFrames.Length * 2 - 2);
                int frame = Mathf.FloorToInt((Time.time - appearedAt) * 7f) % cycleLength;
                bird.sprite = flightFrames[frame < flightFrames.Length ? frame : cycleLength - frame];
            }
            Transform fragment = adventure && adventure.PuzzleSolved && !adventure.HasFragment ? adventure.Fragment : firstFragment;
            bool nearFragment = fragment && fragment.gameObject.activeInHierarchy &&
                Vector2.Distance(player.transform.position, fragment.position) < 4f;
            Color tint = nearFragment ? new Color(1f, .95f, .62f) : Color.white;
            tint.a = Mathf.SmoothStep(0f, 1f, Mathf.Min((Time.time - appearedAt) / .2f,
                (visibleUntil - Time.time) / .4f));
            bird.color = tint;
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
                if (adventure.IsDraining) return "Nước đang rút. Chờ dòng chảy lắng xuống rồi qua bờ.";
                if (!adventure.PuzzleSolved) return $"Giải bệ đá ({adventure.SolvedPedestals}/3). Xem bia và quan sát đèn cạnh giếng; có thể xem lại bằng E.";
                if (!adventure.HasFragment) return "Nước đã rút. Mảnh trống phát sáng ở phía đông nam giếng. Nhấn E để nhặt.";
                if (!DrumFragments.HasBoth) return "Mảnh thứ nhất còn ở Cánh Đồng. Bắt đầu từ Level 1 để mang đủ hai mảnh.";
                if (Vector2.Distance(player.transform.position, adventure.PathToCourtyard.position) < 2f)
                    return "Đến lối về đình rồi. Nhấn E để đi tiếp.";
                return "Đủ hai mảnh trống rồi. Theo lối phía đông về đình làng.";
            }
            var level = Level1Manager.Instance;
            if (level == null) return null;
            if (level.FragmentCollected) return "Mang mảnh trống tới Giếng Làng. Chọn Đến Giếng Làng trên màn thắng.";
            if (!level.HasKey) return "Bóng Rơm đã lấy đà vẫn sẽ ra đòn. Bước lệch hướng, đợi đòn hụt rồi phản công; dùng đá để tách lính giữ khóa.";
            if (!level.GateOpen) return "Đã có chìa khóa. Tìm cổng phòng tím rồi nhấn E.";
            return "Cổng đã mở. Tiến vào phòng tím để thu hồi mảnh trống.";
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !view || (adventure && adventure.QuizOpen)) return;
            string notice = adventure && !(encounter && encounter.IsInCourtyard) ? adventure.InteractionHint ?? adventure.Notice : null;
            string message = notice ?? objective;
            PrepareStyles();
            float scale = Mathf.Clamp(Screen.height / 700f, .72f, 1.6f);
            float screenWidth = Screen.width / scale;
            float screenHeight = Screen.height / scale;
            var oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            if (adventure) DrawInventory(screenWidth);
            if (bird.enabled && Time.time < visibleUntil) DrawSpeech(message, scale, screenWidth, screenHeight);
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
                GUI.Label(new Rect(badge.x + 10f, badge.y + 27f, 131f, 22f), "Thử lại không giới hạn", titleStyle);
        }

        private static void DrawPaper(Rect area)
        {
            DinhLangDisplay.Fill(area, BubbleOutline);
            DinhLangDisplay.Fill(new Rect(area.x + 2f, area.y + 2f, area.width - 4f, area.height - 4f), BubblePaper);
        }
    }
}
