using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

namespace SacredDrum.Gameplay
{
    public class PedestalQuizUI : MonoBehaviour
    {
        [Header("Thành phần UI trên Panel")]
        public GameObject quizPanel;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI questionText;
        public TextMeshProUGUI feedbackText;

        [Header("3 nút đáp án A, B, C")]
        public Button buttonA;
        public Button buttonB;
        public Button buttonC;
        public TextMeshProUGUI textA;
        public TextMeshProUGUI textB;
        public TextMeshProUGUI textC;
        public Button closeButton;

        public bool IsOpen => quizPanel != null && quizPanel.activeSelf;

        private StonePedestal currentPedestal;
        private WellClues clues;
        private bool showingClues;
        private bool showingLamps;
        private bool readingMemory;
        public string LastFeedback { get; private set; }
        private int closedFrame = -1;
        private void Awake()
        {
            clues = FindAnyObjectByType<WellClues>();
            buttonA.onClick.AddListener(() => OnChooseOption(0));
            buttonB.onClick.AddListener(() => OnChooseOption(1));
            buttonC.onClick.AddListener(() => OnChooseOption(2));
            closeButton.onClick.AddListener(CloseQuiz);
            quizPanel.SetActive(false);
        }
        private void Update()
        {
            if (!IsOpen) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { CloseQuiz(); return; }
            if (showingLamps && clues)
            {
                string[] positions = { "TRÁI", "GIỮA", "PHẢI" };
                questionText.text = "QUAN SÁT ĐÈN\n\n";
                for (int i = 0; i < 3; i++) questionText.text += (clues.LitPosition == i ? "<color=#FFE36A>● " : "<color=#71808A>○ ") + positions[i] + "</color>     ";
                feedbackText.text = clues.IsReplaying ? "Ghi nhớ thứ tự sáng. Bạn có thể xem lại bao nhiêu lần tùy ý." : "Chuỗi đã kết thúc. Đối chiếu vị trí trên bia để suy luận.";
            }
        }
        private void OnDisable() => CloseQuiz();
        public void OpenQuiz(StonePedestal pedestal)
        {
            if (!pedestal || !quizPanel || IsOpen || closedFrame == Time.frameCount) return;
            if (pedestal.NeedsReview) { OpenClues(clues); return; }
            currentPedestal = pedestal;
            showingClues = showingLamps = readingMemory = false;
            titleText.text = pedestal.pedestalTitle;
            questionText.text = pedestal.questionText;
            textA.text = pedestal.optionA; textB.text = pedestal.optionB; textC.text = pedestal.optionC;
            feedbackText.text = "Manh mối ở bia và ba đèn bên giếng. Esc để quay lại quan sát.";
            Show();
        }
        public void OpenClues(WellClues source)
        {
            if (!source || IsOpen || closedFrame == Time.frameCount) return;
            clues = source; currentPedestal = null;
            showingClues = true; showingLamps = readingMemory = false;
            titleText.text = "Dấu tích An Mộc";
            questionText.text = "Ba biểu tượng và ba ngọn đèn cạnh giếng có liên quan với nhau.\n\nChọn phần bạn muốn quan sát.";
            textA.text = "A. Đọc bia khắc"; textB.text = "B. Quan sát đèn"; textC.text = "C. Trở lại";
            feedbackText.text = LastFeedback ?? "Mọi chuyển động và sát thương đều dừng khi bạn đọc.";
            Show();
        }
        public void OpenMemory(string text)
        {
            if (IsOpen) CloseQuiz();
            currentPedestal = null; showingClues = showingLamps = false; readingMemory = true;
            titleText.text = "Mảnh ký ức · An Mộc"; questionText.text = text;
            feedbackText.text = "Tiếng trống đã từng gắn kết ngôi làng này. Ai đã làm nó im tiếng?";
            textA.text = "Tiếp tục"; textB.text = "Tiếp tục"; textC.text = "Tiếp tục";
            Show();
        }
        private void Show() { buttonB.gameObject.SetActive(!readingMemory); buttonC.gameObject.SetActive(!readingMemory); quizPanel.SetActive(true); GameplayFlow.Read(this, true); FindAnyObjectByType<PlayerController>()?.ClearMotion(); }
        public void CloseQuiz()
        {
            if (!IsOpen) { GameplayFlow.Read(this, false); return; }
            if (showingClues && clues && clues.InscriptionRead && clues.LampsObserved)
                foreach (var pedestal in FindObjectsByType<StonePedestal>()) pedestal.MarkReviewed();
            clues?.StopReplay();
            currentPedestal = null; showingClues = showingLamps = readingMemory = false;
            quizPanel.SetActive(false); GameplayFlow.Read(this, false); closedFrame = Time.frameCount;
        }
        private void OnChooseOption(int index)
        {
            if (!IsOpen) return;
            if (readingMemory) { CloseQuiz(); return; }
            if (showingClues)
            {
                if (index == 2) { CloseQuiz(); return; }
                showingLamps = index == 1;
                if (index == 0) { clues.StopReplay(); questionText.text = clues.Inscription(); feedbackText.text = "Hãy nhớ cả thứ tự lẫn vị trí của ba biểu tượng."; }
                else clues.Replay();
                return;
            }
            if (!currentPedestal) return;
            bool right = currentPedestal.SubmitAnswer(index);
            LastFeedback = right ? "Bệ đá đã khai mở." : "Chưa đúng. Hãy trở lại bia, đọc và xem lại chuỗi đèn rồi thử tiếp. Không bị trừ máu.";
            CloseQuiz();
            if (!right && clues) OpenClueAfterWrong();
        }
        private void OpenClueAfterWrong()
        {
            // Finish the attempt; the next E at a pedestal opens clue review instead of another guess.
            FindAnyObjectByType<GiengLangAdventure>()?.NotifyClueReview(LastFeedback);
        }
    }
}
