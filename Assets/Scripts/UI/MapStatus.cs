using UnityEngine;
using UnityEngine.UI;

namespace SacredDrum.Gameplay
{
    internal sealed partial class FieldInventoryCanvas
    {
        private RectTransform chapter, enemy;
        private Text identity, objective, enemyTitle, enemyMove;
        private Image enemyFill;
        private readonly Image[] seals = new Image[3];
        private readonly Text[] sealNames = new Text[3];
        private MapCycle cycle;
        private VillageSealRegistry registry;
        private int previousSecond = -1, previousFragments = -1;
        private string previousAction;
        private int previousHealth;

        private void CreateMapStatus(RectTransform root)
        {
            cycle = Object.FindAnyObjectByType<MapCycle>();
            registry = VillageSealRegistry.Instance;
            chapter = Box(root, "Chapter", 0, 0, 246, registry ? 132 : 80);
            chapter.anchorMin = chapter.anchorMax = chapter.pivot = Vector2.one;
            chapter.anchoredPosition = new Vector2(-16, -14);
            Decorate(chapter);
            string name = Level1Manager.Instance ? "I   /   Cánh Đồng" : registry ? "II   /   Giếng Làng" : "III   /   Đình Làng";
            Heading(chapter, name, 5, 246, 18);
            objective = Label(chapter, "Objective", "", 10, 36, 226, 32, 15, Paper, TextAnchor.MiddleCenter);
            if (registry)
            {
                for (int i = 0; i < 3; i++)
                {
                    var id = (WellSealId)(i + 1);
                    seals[i] = Fill(Box(chapter, "Seal" + i, 32 + i * 74, 65, 34, 34), Color.white);
                    seals[i].sprite = registry.GetIcon(id);
                    seals[i].preserveAspect = true;
                    sealNames[i] = Label(chapter, "SealName", VillageSealRegistry.SealDisplayName(id).Replace("Ấn ", ""),
                        12 + i * 74, 98, 74, 23, 13, Muted, TextAnchor.MiddleCenter);
                }
            }
            enemy = Box(root, "Boss", 0, 0, 462, 80);
            enemy.anchorMin = enemy.anchorMax = enemy.pivot = new Vector2(.5f, 1);
            enemy.anchoredPosition = new Vector2(0, -14);
            Decorate(enemy);
            enemyTitle = Label(enemy, "Name", "", 16, 6, 430, 26, 17, Gold, TextAnchor.MiddleCenter);
            enemyTitle.fontStyle = FontStyle.Bold;
            var hp = Box(enemy, "Track", 20, 34, 422, 9);
            Fill(hp, Recess);
            enemyFill = Fill(Stretch(hp, "HP"), new Color(.93f, .38f, .24f));
            enemyMove = Label(enemy, "Attack", "", 10, 44, 442, 26, 15, Paper, TextAnchor.MiddleCenter);
            enemy.gameObject.SetActive(false);
        }

        internal void Boss(string name, string action, int hp, int max)
        {
            enemy.gameObject.SetActive(name != null && !GameplayFlow.IsReading && !SoulLives.GameOver);
            if (!enemy.gameObject.activeSelf) { previousHealth = -1; return; }
            if (hp == previousHealth && action == previousAction) return;
            previousHealth = hp;
            previousAction = action;
            enemyTitle.text = $"{name}     ·     {hp} / {max}";
            enemyMove.text = action;
            enemyFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)hp / max), 1);
        }

        private void UpdateMapStatus(bool visible)
        {
            chapter.gameObject.SetActive(visible);
            if (!visible) return;
            int fragments = DrumFragments.HasBoth ? 2 : DrumFragments.Collected == DrumFragmentId.None ? 0 : 1;
            if (cycle)
            {
                int seconds = Mathf.CeilToInt(cycle.Remaining);
                if (seconds != previousSecond || cycle.IsChanging || cycle.WaitingForPlayer)
                {
                    previousSecond = seconds;
                    objective.color = seconds <= 10 ? Gold : Paper;
                    objective.text = cycle.IsChanging ? "Địa hình đang đổi" : cycle.WaitingForPlayer ? "Địa hình chưa ổn định" :
                        $"Đổi địa hình sau   {seconds / 60:00}:{seconds % 60:00}";
                }
            }
            else if (previousFragments != fragments)
            {
                objective.text = $"Mảnh trống   {fragments} / 2";
                previousFragments = fragments;
            }
            if (!registry) return;
            for (int i = 0; i < seals.Length; i++)
            {
                var id = (WellSealId)(i + 1);
                bool done = registry.IsPlaced(id), owned = registry.HasSeal(id);
                seals[i].color = done ? Gold : owned ? Color.white : new Color(.6f,.7f,.7f,.45f);
                sealNames[i].color = done ? Gold : owned ? new Color(.45f,1f,.83f) : Muted;
                if (done) sealNames[i].text = "Đã đặt";
            }
        }
    }
}
