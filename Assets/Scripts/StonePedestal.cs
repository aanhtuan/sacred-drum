using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace SacredDrum.Gameplay
{
    public class StonePedestal : MonoBehaviour
    {
        [Header("Định danh bệ đá")]
        [Min(1)] public int pedestalIndex = 1;
        public string pedestalTitle = "Bệ Đá Mạch Nước";
        public WellSealId requiredSeal = WellSealId.None;
        [TextArea(1, 2)] public string lockedHint = "";

        [Header("Nội dung câu đố")]
        [TextArea(2, 4)] public string questionText = "Không chân mà chạy quanh làng, nuôi cây tươi tốt, giữ làn nước trong. Đố là gì?";
        public string optionA = "A. Ngọn lửa";
        public string optionB = "B. Dòng nước";
        public string optionC = "C. Cơn gió";
        [Range(0, 2)] public int correctOptionIndex = 1; // 0 = A, 1 = B, 2 = C

        [Header("Tương tác & thưởng điểm")]
        [Min(0.2f)] public float interactRadius = 2.2f;
        public Key interactKey = Key.E;
        [Min(0)] public int correctScoreBonus = 15;
        [Min(0)] public int wrongScorePenalty = 0;

        [Header("Hiển thị ánh sáng bệ đá (tùy chọn)")]
        public SpriteRenderer pedestalSprite;
        public Light2D pedestalLight;
        public Color inactiveColor = Color.white;
        public Color activeColor = new Color(1f, 0.88f, 0.45f, 1f);
        public float activeLightIntensity = 1.3f;

        [Header("Âm thanh (tùy chọn)")]
        public AudioSource sfxSource;
        public AudioClip correctClip;
        public AudioClip wrongClip;

        public bool IsSolved { get; private set; }
        public bool NeedsReview { get; private set; }
        private int failedReviewRevision;
        public void MarkReviewed()
        {
            var clues = FindAnyObjectByType<WellClues>();
            if (clues && clues.InscriptionRevision > failedReviewRevision && clues.LampRevision > failedReviewRevision) NeedsReview = false;
        }
        public event Action<StonePedestal> OnPedestalSolved;

        private Transform playerTransform;
        private PedestalQuizUI quizUI;

        private void Awake()
        {
            if (pedestalSprite == null) pedestalSprite = GetComponent<SpriteRenderer>();
            if (pedestalLight == null) pedestalLight = GetComponentInChildren<Light2D>();
            ApplyVisual(false);
        }

        private void Start()
        {
            var player = FindAnyObjectByType<PlayerController>();
            if (player != null) playerTransform = player.transform;
            quizUI = FindAnyObjectByType<PedestalQuizUI>(FindObjectsInactive.Include);
        }

        private void Update()
        {
            if (IsSolved || playerTransform == null || GameplayFlow.IsFrozen || !playerTransform.GetComponent<PlayerController>().CanControl) return;
            if (quizUI != null && quizUI.IsOpen) return;

            if (requiredSeal == WellSealId.None)
            {
                var clues = FindAnyObjectByType<WellClues>();
                if (clues && Vector2.Distance(playerTransform.position, clues.transform.position) <= 1.65f) return;
            }
            bool pressedE = Keyboard.current != null && Keyboard.current[interactKey].wasPressedThisFrame;
            if (pressedE && Vector2.Distance(playerTransform.position, transform.position) <= interactRadius)
                Interact();
        }

        private void Interact()
        {
            if (requiredSeal != WellSealId.None)
            {
                var registry = VillageSealRegistry.Instance ?? FindAnyObjectByType<VillageSealRegistry>();
                if (registry && registry.HasSeal(requiredSeal))
                {
                    CompletePedestal(registry);
                }
                else
                {
                    string hint = $"Còn thiếu {VillageSealRegistry.SealDisplayName(requiredSeal)}.";
                    FindAnyObjectByType<GiengLangAdventure>()?.ShowExternalNotice(hint, 4.5f);
                    HitEffect.Create(transform.position + Vector3.up * .4f, new Color(.5f, .75f, .95f), false);
                }
                return;
            }

            if (quizUI != null) quizUI.OpenQuiz(this);
            else Debug.LogError("PedestalQuizUI is missing; cannot open puzzle.", this);
        }

        public bool SubmitAnswer(int chosenIndex)
        {
            if (IsSolved) return true;
            if (requiredSeal != WellSealId.None || NeedsReview || chosenIndex < 0 || chosenIndex > 2) return false;

            if (chosenIndex == correctOptionIndex)
            {
                SolvePedestal();
                return true;
            }

            NeedsReview = true;
            var clues = FindAnyObjectByType<WellClues>();
            failedReviewRevision = clues ? clues.Revision : 0;
            if (sfxSource != null && wrongClip != null)
            {
                sfxSource.PlayOneShot(wrongClip);
            }

            if (wrongScorePenalty > 0 && playerTransform != null)
            {
                var stats = playerTransform.GetComponentInParent<PlayerHealthAndScore>();
                if (stats != null) stats.AddScore(-wrongScorePenalty);
            }

            return false;
        }

        internal void RestorePlaced()
        {
            IsSolved = true;
            ApplyVisual(true);
        }

        public void SolvePedestal()
        {
            if (requiredSeal == WellSealId.None) CompletePedestal(null);
        }

        private void CompletePedestal(VillageSealRegistry registry)
        {
            if (IsSolved) return;
            IsSolved = true;
            ApplyVisual(true);
            if (registry) registry.MarkPlaced(requiredSeal);

            if (sfxSource != null && correctClip != null)
            {
                sfxSource.PlayOneShot(correctClip);
            }

            if (correctScoreBonus > 0 && playerTransform != null)
            {
                var stats = playerTransform.GetComponentInParent<PlayerHealthAndScore>();
                if (stats != null) stats.AddScore(correctScoreBonus);
            }

            OnPedestalSolved?.Invoke(this);
        }

        private void ApplyVisual(bool solved)
        {
            if (pedestalSprite != null)
            {
                pedestalSprite.color = solved ? activeColor : inactiveColor;
            }

            if (pedestalLight != null)
            {
                pedestalLight.enabled = solved;
                pedestalLight.intensity = solved ? activeLightIntensity : 0f;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = IsSolved ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(transform.position, interactRadius);
        }
    }
}
