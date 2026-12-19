using UnityEngine;
using UnityEngine.UI;

namespace SacredDrum.Gameplay
{
    internal sealed partial class FieldInventoryCanvas
    {
        private RectTransform vitals, banner;
        private Text hpLabel, notification;
        private readonly Text[] statuses = new Text[9];
        private readonly int[] previous = new int[9];
        private PlayerController movement;
        private Image shieldFill;
        private Image hpFill;
        private Text scoreLabel;
        private int lastScore = -1, lastGold = -1;
        private int lastHp = -1, lastMax;
        private int DisplayedHp => inventory.DisplayedHealth;

        private void CreateCampaignHud(RectTransform root)
        {
            CreateMapStatus(root);
            vitals = Box(root, "CampaignVitals", 16, 14, 246, 90);
            Decorate(vitals);
            Art(Box(vitals, "Emblem", 16, 7, 23, 23), "BronzeSun");
            identity = Label(vitals, "Player", "", 45, 7, 180, 25, 16, Gold, TextAnchor.MiddleLeft);
            identity.fontStyle = FontStyle.Bold;
            identity.resizeTextForBestFit = true;
            identity.resizeTextMinSize = 10;
            identity.resizeTextMaxSize = 16;
            identity.supportRichText = false;
            scoreLabel = Label(vitals, "Score", "", 14, 58, 218, 22, 15, Gold, TextAnchor.MiddleCenter);
            var track = Box(vitals, "Health", 16, 34, 214, 22);
            Fill(track, new Color(.24f, .10f, .09f));
            hpFill = Fill(Stretch(track, "Current"), new Color(.69f, .17f, .135f));
            hpLabel = Label(track, "HP", "", 0, 0, 214, 22, 14, Color.white, TextAnchor.MiddleCenter);
            hpLabel.fontStyle = FontStyle.Bold;
            hpLabel.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .88f);
            Fill(Box(track, "Glint", 0, 0, 214, 2), new Color(1f,.82f,.48f,.45f));
            movement = inventory.GetComponent<PlayerController>();
            shieldFill = Fill(Stretch(track, "Shield"), new Color(.35f, .87f, 1f));
            shieldFill.rectTransform.anchorMin = new Vector2(0, .86f);
            FieldItem[] icons = { FieldItem.Ward, FieldItem.HerbalTea, FieldItem.Antidote, FieldItem.WaterWard,
                FieldItem.Fury, FieldItem.Incense, FieldItem.ShieldStone, FieldItem.WindFeather, FieldItem.Revive };
            for (int i = 0; i < icons.Length; i++)
            {
                statuses[i] = Buff(icons[i].ToString(), 0, icons[i]);
                statuses[i].transform.parent.gameObject.SetActive(false);
            }
            banner = Box(root, "CampaignNotice", 0, 0, 536, 68);
            banner.anchorMin = banner.anchorMax = banner.pivot = new Vector2(.5f, 0);
            banner.anchoredPosition = new Vector2(0, 24);
            Decorate(banner);
            notification = Label(banner, "Notice", "", 12, 4, 512, 60, 16, Paper, TextAnchor.MiddleCenter, true);
        }

        private Text Buff(string name, int x, FieldItem item)
        {
            var row = Box(vitals, name, x, 0, 66, 34);
            Fill(row, Recess);
            var icon = Fill(Box(row, "Icon", 4, 4, 26, 26), Color.white);
            icon.sprite = FieldItemCatalog.Icon(item);
            icon.preserveAspect = true;
            return Label(row, "Seconds", "", 31, 0, 34, 34, 14, Gold, TextAnchor.MiddleCenter);
        }

        private void Status(int index, float value, ref int slot)
        {
            int seconds = Mathf.CeilToInt(value);
            var text = statuses[index];
            var row = (RectTransform)text.transform.parent;
            if (seconds != previous[index])
            {
                previous[index] = seconds;
                row.gameObject.SetActive(seconds > 0);
                text.text = index == 8 ? "×" : index == 6 ? seconds.ToString() : seconds + "s";
                text.color = index is 2 or 8 ? new Color(1, .5f, .42f) : Gold;
            }
            if (seconds <= 0) return;
            row.anchoredPosition = new Vector2(slot % 3 * 72, -94 - slot / 3 * 36);
            slot++;
        }

        internal void RefreshCampaignHud(string message)
        {
            bool visible = !GameplayFlow.IsReading && !SoulLives.GameOver;
            if (inventory.InFinale)
            {
                vitals.gameObject.SetActive(false);
                soulHud.gameObject.SetActive(false);
                UpdateMapStatus(false);
                notification.text = message;
                banner.gameObject.SetActive(!string.IsNullOrEmpty(message));
                return;
            }
            UpdateMapStatus(visible);
            UpdateStoryPanels();
            identity.text = CampaignRun.Current.Name;
            vitals.gameObject.SetActive(visible);
            banner.gameObject.SetActive(visible && !string.IsNullOrEmpty(message));
            if (!visible) return;
            notification.text = message;
            if (lastScore != CampaignRun.Current.score || lastGold != inventory.Gold)
            {
                lastScore = CampaignRun.Current.score;
                lastGold = inventory.Gold;
                scoreLabel.text = $"{lastScore} điểm   ·   {lastGold} vàng";
            }
            int hp = DisplayedHp, max = inventory.PlayerMaxHealth;
            if (hp != lastHp || max != lastMax)
            {
                hpLabel.text = $"HP  {hp} / {max}";
                hpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)hp / max), 1);
                lastHp = hp;
                lastMax = max;
            }
            shieldFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(inventory.Shield / max), 1);
            int slot = 0;
            Status(0, inventory.WardRemaining, ref slot);
            Status(1, inventory.TeaRemaining, ref slot);
            Status(2, inventory.PoisonRemaining, ref slot);
            Status(3, inventory.WaterRemaining, ref slot);
            Status(4, inventory.FuryRemaining, ref slot);
            Status(5, inventory.RegenRemaining, ref slot);
            Status(6, inventory.Shield, ref slot);
            Status(7, movement ? movement.DashCooldown : 0, ref slot);
            Status(8, inventory.Revived ? 1 : 0, ref slot);
        }
    }
}
