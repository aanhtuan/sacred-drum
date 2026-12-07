using UnityEngine;

namespace SacredDrum.Gameplay
{
    // The inscription maps physical positions to symbols; the lights supply an order.
    public sealed class WellClues : MonoBehaviour
    {
        [SerializeField] private PedestalQuizUI quiz;
        [SerializeField] private SpriteRenderer[] lamps; // left, middle, right
        [SerializeField] private float interactRadius = 1.65f;
        private PlayerController player;
        private int[] order = { 1, 2, 0 };
        private float replayElapsed;
        private bool replaying;
        public bool InscriptionRead { get; private set; }
        public bool LampsObserved { get; private set; }
        public int Revision { get; private set; }
        public int InscriptionRevision { get; private set; }
        public int LampRevision { get; private set; }
        public bool IsReplaying => replaying;
        public int LitPosition { get; private set; } = -1;
        private void Start() => player = FindAnyObjectByType<PlayerController>();
        private void Update()
        {
            if (player && player.CanControl && player.InteractPressed &&
                Vector2.Distance(player.transform.position, transform.position) <= interactRadius && !quiz.IsOpen)
                quiz.OpenClues(this);
            if (!replaying) return;
            // Hold each cue for visible frames even after a long editor or loading stall.
            replayElapsed += Mathf.Min(Time.unscaledDeltaTime, .1f);
            float elapsed = replayElapsed;
            int step = Mathf.FloorToInt(elapsed / .9f);
            LitPosition = step < order.Length && elapsed % .9f < .6f ? order[step] : -1;
            for (int i = 0; i < lamps.Length; i++) if (lamps[i])
                lamps[i].color = i == LitPosition ? new Color(1f, .92f, .35f) : new Color(.28f, .33f, .38f);
            if (step >= order.Length)
            {
                LampsObserved = true;
                LampRevision = ++Revision;
                StopReplay();
            }
        }
        public string Inscription()
        {
            InscriptionRead = true;
            InscriptionRevision = ++Revision;
            return "BIA KHẮC BÊN GIẾNG\n\nVị trí trên bia (từ trái sang phải):\n[NƯỚC]     [SEN]     [TRỐNG]\n\nDòng khắc: Nước nuôi sen, sen đón tiếng trống.\nHãy ghi nhớ vị trí từng biểu tượng, rồi quan sát thứ tự ba đèn.";
        }
        public void Replay()
        {
            replayElapsed = 0f;
            replaying = true;
            LitPosition = -1;
        }
        public void StopReplay()
        {
            replaying = false; LitPosition = -1;
            foreach (var lamp in lamps) if (lamp) lamp.color = Color.white;
        }
        private void OnDisable() => StopReplay();
        private void OnGUI()
        {
            if (!player || quiz.IsOpen || !player.CanControl || Vector2.Distance(player.transform.position, transform.position) > interactRadius) return;
            GUI.Box(new Rect(Screen.width / 2f - 160, Screen.height - 120, 320, 32), "E · Đọc bia / quan sát ba đèn");
        }
    }
}
