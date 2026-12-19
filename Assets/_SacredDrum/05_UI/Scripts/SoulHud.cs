using UnityEngine;
using UnityEngine.UI;

namespace SacredDrum.Gameplay
{
    internal sealed partial class FieldInventoryCanvas
    {
        private readonly Image[] hearts = new Image[SoulLives.Maximum];
        private readonly Image[] shards = new Image[SoulLives.ShardsPerLife];
        private RectTransform soulHud, defeat;
        private Sprite heart, emptyHeart, shard, emptyShard;

        private void CreateSoulHud(RectTransform root)
        {
            heart = Resources.Load<Sprite>("FieldArt/SoulHeart");
            emptyHeart = Resources.Load<Sprite>("FieldArt/SoulHeartEmpty");
            shard = Resources.Load<Sprite>("FieldArt/SoulShard");
            emptyShard = Resources.Load<Sprite>("FieldArt/SoulShardEmpty");
            soulHud = Box(root, "Mệnh Hồn", 0, 0, 188, 116);
            soulHud.anchorMin = soulHud.anchorMax = soulHud.pivot = Vector2.zero;
            soulHud.anchoredPosition = new Vector2(18, 18);
            Decorate(soulHud);
            for (int i = 0; i < hearts.Length; i++)
                hearts[i] = Icon("Mạng", 10 + i % 5 * 34, 8 + i / 5 * 32, 32);
            for (int i = 0; i < shards.Length; i++)
                shards[i] = Icon("Mảnh", 8 + i * 20, 80, 25);
            Label(soulHud, "Shards", "Mảnh hồn", 108, 78, 68, 30, 13, Gold, TextAnchor.MiddleCenter);

            defeat = Stretch(root, "SoulGameOver");
            Fill(defeat, new Color(.015f, .025f, .04f, .84f), true);
            var card = Box(defeat, "Card", 0, 0, 464, 252);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(.5f, .5f);
            Decorate(card);
            var symbol = Fill(Box(card, "Heart", 204, 18, 56, 52), Color.white);
            symbol.sprite = emptyHeart;
            symbol.preserveAspect = true;
            Heading(card, "Đã cạn Mệnh Hồn", 72, 464, 28);
            Label(card, "Details", "Bắt đầu lại màn này với 3 mạng.\nVàng và hành trang trở về lúc vào màn.",
                0, 119, 464, 52, 17, Paper, TextAnchor.MiddleCenter);
            MakeButton(card, "RetryMap", "Chơi lại màn này", 119, 184, 226, 46, SoulLives.Restart);
            RefreshSouls();
        }

        private Image Icon(string name, int x, int y, int size)
        {
            var icon = Fill(Box(soulHud, name, x, y, size, size), Color.white);
            icon.preserveAspect = true;
            return icon;
        }

        internal void RefreshSouls()
        {
            defeat.gameObject.SetActive(SoulLives.GameOver);
            soulHud.gameObject.SetActive(!SoulLives.GameOver && !GameplayFlow.IsReading);
            if (!soulHud.gameObject.activeSelf) return;
            for (int i = 0; i < hearts.Length; i++)
                hearts[i].sprite = i < SoulLives.Lives ? heart : emptyHeart;
            for (int i = 0; i < shards.Length; i++)
                shards[i].sprite = i < SoulLives.Shards ? shard : emptyShard;
            hearts[0].color = SoulLives.Lives == 1
                ? Color.Lerp(Color.white, new Color(1f, .32f, .28f), .5f + .5f * Mathf.Sin(Time.unscaledTime * 4f))
                : Color.white;
        }
    }
}
