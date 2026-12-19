using UnityEngine;
using UnityEngine.UI;

namespace SacredDrum.Gameplay
{
    internal sealed partial class FieldInventoryCanvas
    {
        private static Image Art(RectTransform rect, string sprite, bool fit = true)
        {
            var image = Fill(rect, Color.white);
            image.sprite = Resources.Load<Sprite>("FieldArt/" + sprite);
            image.preserveAspect = fit;
            return image;
        }

        private static void Decorate(RectTransform rect)
        {
            Art(rect, "LacPanel", false).type = Image.Type.Sliced;
        }

        private static void LakeBackground(RectTransform parent)
        {
            var lake = Art(Stretch(parent, "AnMocLake"), "AnMocLake", false);
            lake.raycastTarget = true;
            var fit = lake.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;
        }

        private static RectTransform Center(Transform parent, string name, int w, int h, int x = 0, int y = 0)
        {
            var rect = Box(parent, name, 0, 0, w, h);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private Text Heading(Transform parent, string value, int y, int width, int size)
        {
            var text = Label(parent, "Heading", value, 0, y, width, size + 18, size, Gold, TextAnchor.MiddleCenter);
            text.fontStyle = FontStyle.Bold;
            text.supportRichText = false;
            return text;
        }

        private static System.Collections.IEnumerator FadeInTheme(AudioSource source)
        {
            // The title holds gameplay at timeScale = 0.
            while (source && source.volume < .42f)
            {
                source.volume = Mathf.MoveTowards(source.volume, .42f, Time.unscaledDeltaTime * .36f);
                yield return null;
            }
        }

        private void ShowSync(Transform root, MonoBehaviour owner, string journey = null)
        {
            var status = Badge(root, "CloudStatus", 18, 14, 470, TextAnchor.MiddleLeft);
            float confirmUntil = 0;
            var reconnect = MakeButton(root, "Reconnect", "Kết nối lại", 18, 38, 320, 38, () =>
            {
                if (confirmUntil > Time.realtimeSinceStartup)
                {
                    confirmUntil = 0;
                    CloudScores.Reconnect();
                }
                else confirmUntil = Time.realtimeSinceStartup + 10;
            }, false);
            var retry = MakeButton(root, "RetryCloud", "Thử lại", 18, 38, 126, 38, CloudScores.RetryNow, false);
            var caption = reconnect.GetComponentInChildren<Text>();
            System.Collections.IEnumerator Refresh()
            {
                var delay = new WaitForSecondsRealtime(.4f);
                while (status)
                {
                    bool available = CloudScores.CanReconnect;
                    bool confirm = available && confirmUntil > Time.realtimeSinceStartup;
                    status.text = confirm ? "Điểm chờ sẽ gửi sang ID mới. Lịch sử cũ không chuyển." :
                        string.IsNullOrEmpty(journey) ? CloudScores.Status : CloudScores.JourneyStatus(journey);
                    retry.gameObject.SetActive(CloudScores.CanRetry && (string.IsNullOrEmpty(journey) || CloudScores.WaitingFor(journey)));
                    reconnect.gameObject.SetActive(available);
                    caption.text = confirm ? "Xác nhận tạo ID ẩn danh mới" : "Kết nối lại";
                    yield return delay;
                }
            }
            owner.StartCoroutine(Refresh());
        }

        internal void ShowTitle(FieldInventoryView owner)
        {
            int map = FieldInventory.ResumeMap();
            GameplayFlow.Read(owner, true);
            var veil = Stretch(overlay.parent, "TitleScreen");
            LakeBackground(veil);
            ShowSync(veil, owner);
            var music = veil.gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.clip = Resources.Load<AudioClip>("FieldArt/TiengTrongAnMoc");
            music.loop = true;
            music.spatialBlend = 0;
            music.volume = 0f;
            music.mute = PlayerPrefs.GetInt("HonTrong.LobbyMuted", 0) != 0;
            if (music.clip)
            {
                music.Play();
                owner.StartCoroutine(FadeInTheme(music));
            }
            var sound = Box(veil, "Sound", 0, 0, 168, 40);
            sound.anchorMin = sound.anchorMax = sound.pivot = Vector2.one;
            sound.anchoredPosition = new Vector2(-22, -16);
            string Caption() => music.mute ? "Nhạc nền: Tắt" : "Nhạc nền: Bật";
            var toggle = MakeButton(sound, "Music", Caption(), 0, 0, 168, 40, () =>
            {
                music.mute = !music.mute;
                PlayerPrefs.SetInt("HonTrong.LobbyMuted", music.mute ? 1 : 0);
            }, false);
            var caption = toggle.GetComponentInChildren<Text>();
            toggle.onClick.AddListener(() => caption.text = Caption());

            var hero = Center(veil, "An Moc", 550, 600, -262);
            Art(Box(hero, "Wordmark", 0, 0, 550, 250), "HonTrong");
            Label(hero, "Subtitle", "H À N H   T R Ì N H   A N   M Ộ C", 0, 210, 550, 36, 16, Paper, TextAnchor.MiddleCenter);
            var card = Box(hero, "Journey", 72, map < 0 ? 274 : 249, 406, 340);
            if (map >= 0)
            {
                var save = Label(card, "Save", $"{FieldInventory.SavedName}   ·   {(map == 0 ? "Cánh Đồng" : map == 1 ? "Giếng Làng" : "Đình Làng")}",
                    15, 0, 376, 32, 17, Gold, TextAnchor.MiddleCenter);
                save.supportRichText = false;
                save.resizeTextForBestFit = true;
                save.resizeTextMaxSize = 17;
                save.resizeTextMinSize = 12;
            }
            var form = Center(veil, "NameForm", 406, 382, -262);
            Decorate(form);
            Heading(form, "Tên người chơi", 30, 406, 29);
            var field = Box(form, "PlayerName", 36, 109, 334, 54);
            var background = Fill(field, Recess, true);
            Fill(Box(field, "Underline", 0, 52, 334, 2), Gold);
            var input = field.gameObject.AddComponent<InputField>();
            input.targetGraphic = background;
            input.textComponent = Label(field, "Value", "", 14, 0, 306, 54, 20, Paper);
            input.textComponent.supportRichText = false;
            input.placeholder = Label(field, "Hint", "Nhập tên của bạn", 14, 0, 306, 54, 18, Muted);
            input.characterLimit = 16;
            input.onValidateInput = (text, index, c) => char.IsControl(c) || c == '<' || c == '>' ? '\0' : c;
            string notice = (map >= 0 ? "Bắt đầu sẽ thay thế bản lưu trước.\n" : "") + "Tên và thành tích sẽ hiện trên bảng online.";
            var note = Label(form, "Note", notice,
                18, 166, 370, 42, 15, Muted, TextAnchor.MiddleCenter);
            input.onValueChanged.AddListener(_ => note.text = notice);
            void Begin()
            {
                string name = input.text.Trim();
                if (name.Length == 0) { note.text = "Hãy nhập tên để bắt đầu."; input.ActivateInputField(); return; }
                music.Stop();
                FieldInventory.NewJourney();
                CampaignRun.Current.playerName = name;
                CampaignRun.Current.journeyId = System.Guid.NewGuid().ToString();
                CampaignRun.BeginMap();
                veil.gameObject.SetActive(false);
                GameplayFlow.Read(owner, false);
                Object.Destroy(veil.gameObject);
            }
            MakeButton(form, "Start", "Bắt đầu hành trình", 36, 224, 334, 50, Begin);
            MakeButton(form, "Back", "Quay lại", 36, 288, 334, 46, () =>
            {
                form.gameObject.SetActive(false);
                hero.gameObject.SetActive(true);
            }, false);
            form.gameObject.SetActive(false);
            if (map >= 0)
                MakeButton(card, "Continue", "Tiếp tục", 36, 43, 334, 54, () =>
                {
                    hero.gameObject.SetActive(false);
                    music.Stop();
                    FieldInventory.Resume();
                });
            MakeButton(card, "New", map >= 0 ? "Chơi mới" : "Bắt đầu", 36, map >= 0 ? 109 : 6, 334, 54, () =>
            {
                hero.gameObject.SetActive(false);
                form.gameObject.SetActive(true);
                input.ActivateInputField();
            }, map < 0);
            MakeButton(card, "Ranks", "Bảng xếp hạng", 36, map >= 0 ? 241 : 138, 334, 54, () =>
            {
                hero.gameObject.SetActive(false);
                var board = Center(veil, "Board", 492, 452, -262);
                DrawBoard(board, CampaignBoard.Read());
                MakeButton(board, "Back", "Quay lại", 130, 372, 232, 46, () =>
                {
                    Object.Destroy(board.gameObject);
                    hero.gameObject.SetActive(true);
                }, false);
            }, false);
            MakeButton(card, "Guide", "Hướng dẫn", 36, map >= 0 ? 175 : 72, 334, 54, () =>
            {
                hero.gameObject.SetActive(false);
                sound.gameObject.SetActive(false);
                ShowGuide(veil, sound, hero);
            }, false);
        }

        private void DrawBoard(RectTransform card, CampaignBoard board)
        {
            Decorate(card);
            Heading(card, "Bảng xếp hạng", 20, 492, 28);
            string[] tabs = { "Máy", "Tổng", "Màn 1", "Màn 2", "Màn 3", "Của tôi" };
            var mode = Label(card, "Mode", "", 0, 93, 492, 24, 13, Muted, TextAnchor.MiddleCenter);
            var buttons = new Button[tabs.Length];
            RectTransform table = null;
            int selected = -1;
            void Show(int index)
            {
                selected = index;
                for (int i = 0; i < buttons.Length; i++) buttons[i].interactable = i != index;
                if (table) Object.Destroy(table.gameObject);
                table = Box(card, "Scores", 0, 117, 492, 250);
                if (index == 0)
                {
                    mode.text = "KỶ LỤC TRÊN MÁY   ·   TOP 5";
                    DrawRows(table, board, 5);
                    return;
                }
                mode.text = "Đang tải thành tích…";
                var requestTable = table;
                CloudScores.Read(index == 5 ? -1 : index - 1, online =>
                {
                    if (!card || selected != index || table != requestTable) return;
                    if (online?.rows == null)
                    {
                        mode.text = "Chưa kết nối được. Chọn Máy để xem điểm đã lưu.";
                        buttons[index].interactable = true;
                        return;
                    }
                    mode.text = online.rows.Count == 0 ? "Chưa có thành tích." :
                        index == 5 ? "10 HÀNH TRÌNH GẦN NHẤT" : "TOP 10 ONLINE   ·   " + tabs[index].ToUpperInvariant();
                    DrawRows(table, online, 10);
                });
            }
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                buttons[i] = MakeButton(card, "Tab" + i, tabs[i], 18 + 76 * i, 58, 74, 34, () => Show(index), false);
            }
            Show(0);
        }

        private void DrawRows(RectTransform table, CampaignBoard board, int count)
        {
            string[] headers = { "#", "Người chơi", "Điểm", "Thời gian", "Vàng", count == 5 ? "Hạng" : "Chết" };
            int[] x = { 22, 57, 207, 278, 365, 424, 470 };
            for (int i = 0; i < headers.Length; i++)
                Label(table, "Column", headers[i], x[i], 0, x[i+1]-x[i], 24, 14, Gold,
                    i == 1 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            int height = count == 5 ? 43 : 22;
            for (int i = 0; i < count; i++)
            {
                var row = Box(table, "Rank" + i, 20, 25 + i * height, 452, height - 1);
                Fill(row, i == 0 && board.rows.Count > 0 ? new Color(.31f,.17f,.13f) : i % 2 == 0 ? Recess : Panel);
                var run = i < board.rows.Count ? board.rows[i] : null;
                string[] cells = { (i+1).ToString("00"), run?.Name ?? "—", run?.score.ToString(),
                    run?.Duration, run?.gold.ToString(), count == 5 ? run?.Rank : run?.deaths.ToString() };
                for (int j = 0; j < cells.Length; j++)
                {
                    var label = Label(row, "Cell", cells[j], x[j]-20, 0, x[j+1]-x[j]-3, height-1, 15,
                        j == 2 || i == 0 ? Gold : Paper, j == 1 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
                    label.supportRichText = false;
                    label.resizeTextForBestFit = true;
                    label.resizeTextMaxSize = 15;
                    label.resizeTextMinSize = 9;
                }
            }
        }

        internal FieldInventoryCanvas(Transform host, UnityEngine.Events.UnityAction replay)
        {
            var canvas = new GameObject("Results Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.transform.SetParent(host, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1152, 648);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            EnsureEventSystem(host);
            var root = (RectTransform)canvas.transform;
            LakeBackground(root);
            Fill(Stretch(root, "Shade"), new Color(.015f,.055f,.07f,.72f));
            Art(Center(root, "Wordmark", 172, 78, 0, 282), "HonTrong");
            ShowSync(root, host.GetComponent<DinhLangEnding>(), CampaignRun.Current.journeyId);
            var run = CampaignRun.Current;
            var board = CampaignBoard.Read();
            var card = Center(root, "Results", 492, 466, -260, 0);
            Decorate(card);
            Heading(card, "Người Giữ Hồn Trống", 16, 492, 29);
            Label(card, "Story", "Tà khí tan theo tiếng trống. Người An Mộc nhớ lại tên nhau, và sân đình lại rộn tiếng cười.",
                28, 67, 436, 56, 17, Paper, TextAnchor.MiddleCenter, true);
            Art(Box(card, "Medal", 167, 131, 158, 158), "BronzeSun");
            Fill(Box(card, "RankBacking", 209, 175, 74, 70), Panel);
            Heading(card, run.Rank, 175, 492, 50);
            var total = Heading(card, $"{run.Name}   ·   {run.score} điểm", 294, 492, 22);
            total.resizeTextForBestFit = true;
            total.resizeTextMinSize = 14;
            total.resizeTextMaxSize = 22;
            Label(card, "Statistics", $"{run.Duration}     /     {run.gold} vàng   /   {run.kills} quái   /   {run.bosses} boss   /   {run.deaths} lần chết",
                0, 344, 492, 32, 17, Paper, TextAnchor.MiddleCenter);
            Label(card, "Thresholds", "S: 900 điểm, tối đa 2 lần chết   ·   A: 750, tối đa 5\nB: từ 600 điểm   ·   C: dưới 600 điểm",
                12, 386, 468, 58, 15, Muted, TextAnchor.MiddleCenter, true);
            var ranks = Center(root, "Board", 492, 466, 260, 0);
            DrawBoard(ranks, board);
            Label(ranks, "Rules", "Bằng điểm ưu tiên ít lần chết hơn, sau đó xét thời gian. Vàng là số còn lại khi vượt màn.",
                28, 368, 436, 72, 16, Muted, TextAnchor.MiddleCenter, true);
            MakeButton(Center(root, "Actions", 320, 50, 0, -275), "Replay", "R   ·   Về màn hình bắt đầu", 0, 0, 320, 50, replay);
        }
    }
}
