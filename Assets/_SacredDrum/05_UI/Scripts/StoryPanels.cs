using UnityEngine;
using UnityEngine.UI;

namespace SacredDrum.Gameplay
{
    internal sealed partial class FieldInventoryCanvas
    {
        private PedestalQuizUI quiz;
        private RectTransform story;
        private Text storyTitle, passage, hint;
        private readonly Button[] options = new Button[3];

        private void CreateStoryPanels(RectTransform root)
        {
            quiz = Object.FindAnyObjectByType<PedestalQuizUI>();
            if (!quiz && !Level1Manager.Instance) return;
            story = Stretch(root, "Story");
            Fill(story, new Color(.01f, .045f, .06f, .8f), true);
            var card = Center(story, "StoryCard", 724, 502);
            Decorate(card);
            Art(Box(card, "Drum", 326, 22, 72, 72), "BronzeSun");
            storyTitle = Heading(card, "Mảnh ký ức", 97, 724, 28);
            passage = Label(card, "StoryText", "", 42, 150, 640, 178, 19, Paper, TextAnchor.MiddleCenter, true);
            passage.resizeTextForBestFit = true;
            passage.resizeTextMinSize = 14;
            passage.resizeTextMaxSize = 19;
            hint = Label(card, "Hint", "", 44, 328, 636, 56, 16, Muted, TextAnchor.MiddleCenter, true);
            story.gameObject.SetActive(false);
            if (!quiz)
            {
                storyTitle.text = "Cánh Đồng   ·   Mảnh trống thứ nhất";
                passage.text = "Mỗi mùa gặt, tiếng trống gọi mọi người về sân đình. Trong ký ức này, có người cố gắng nói tên mình… nhưng không ai nhớ.";
                hint.text = "Bạn đã thu hồi mảnh trống thứ nhất.";
                MakeButton(card, "Next", "Đến Giếng Làng", 220, 404, 284, 52, Level1Manager.Instance.ContinueJourney);
                return;
            }

            // Keep the scene's quiz state and callbacks; only the shared canvas receives clicks.
            var legacy = quiz.quizPanel.AddComponent<CanvasGroup>();
            legacy.alpha = 0;
            legacy.blocksRaycasts = legacy.interactable = false;
            MakeButton(card, "Close", "Đóng", 616, 24, 82, 36, quiz.CloseQuiz, false);
            var source = new[] { quiz.buttonA, quiz.buttonB, quiz.buttonC };
            for (int i = 0; i < options.Length; i++)
            {
                var button = source[i];
                options[i] = MakeButton(card, "Choice" + i, "", 30 + i * 224, 400, 216, 64,
                    () => button.onClick.Invoke(), false);
                var label = options[i].GetComponentInChildren<Text>();
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 12;
                label.resizeTextMaxSize = 17;
            }
        }

        private void UpdateStoryPanels()
        {
            if (!story) return;
            bool open = quiz ? quiz.IsOpen : Level1Manager.Instance && Level1Manager.Instance.State == LevelState.Won;
            story.gameObject.SetActive(open);
            if (!open || !quiz) return;
            storyTitle.text = quiz.titleText.text;
            passage.text = quiz.questionText.text;
            hint.text = quiz.feedbackText.text;
            bool choices = quiz.buttonB.gameObject.activeSelf;
            options[0].GetComponent<RectTransform>().anchoredPosition = new Vector2(choices ? 30 : 254, -400);
            options[1].gameObject.SetActive(choices);
            options[2].gameObject.SetActive(choices);
            options[0].GetComponentInChildren<Text>().text = quiz.textA.text;
            if (!choices) return;
            options[1].GetComponentInChildren<Text>().text = quiz.textB.text;
            options[2].GetComponentInChildren<Text>().text = quiz.textC.text;
        }
    }
}
