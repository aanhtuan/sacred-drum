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
        private PlayerController player;

        private void Awake()
        {
            player = FindFirstObjectByType<PlayerController>();
            if (buttonA != null) buttonA.onClick.AddListener(() => OnChooseOption(0));
            if (buttonB != null) buttonB.onClick.AddListener(() => OnChooseOption(1));
            if (buttonC != null) buttonC.onClick.AddListener(() => OnChooseOption(2));
            if (closeButton != null) closeButton.onClick.AddListener(CloseQuiz);

            if (quizPanel != null) quizPanel.SetActive(false);
        }

        private void Update()
        {
            if (IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) CloseQuiz();
        }

        private void OnDisable()
        {
            if (currentPedestal != null) CloseQuiz();
        }

        public void OpenQuiz(StonePedestal pedestal)
        {
            if (pedestal == null || quizPanel == null) return;
            currentPedestal = pedestal;
            player?.SetInputBlocked(true);

            if (titleText != null) titleText.text = pedestal.pedestalTitle;
            if (questionText != null) questionText.text = pedestal.questionText;
            if (textA != null) textA.text = pedestal.optionA;
            if (textB != null) textB.text = pedestal.optionB;
            if (textC != null) textC.text = pedestal.optionC;
            if (feedbackText != null) feedbackText.text = "Chọn đáp án đúng để khai mở bệ đá:";

            quizPanel.SetActive(true);
        }

        public void CloseQuiz()
        {
            currentPedestal = null;
            player?.SetInputBlocked(false);
            if (quizPanel != null) quizPanel.SetActive(false);
        }

        private void OnChooseOption(int index)
        {
            if (currentPedestal == null) return;

            bool isRight = currentPedestal.SubmitAnswer(index);
            if (isRight)
            {
                CloseQuiz();
            }
            else if (feedbackText != null)
            {
                feedbackText.text = "<color=#FF8A80>Chưa đúng rồi, thử suy nghĩ lại nhé!</color>";
            }
        }
    }
}
