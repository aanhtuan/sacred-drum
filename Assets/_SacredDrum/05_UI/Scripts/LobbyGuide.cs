using UnityEngine;

namespace SacredDrum.Gameplay
{
    internal sealed partial class FieldInventoryCanvas
    {
        private void ShowGuide(RectTransform veil, RectTransform sound, RectTransform hero)
        {
            var guide = Center(veil, "GuideBook", 918, 552);
            Decorate(guide);
            Heading(guide, "Hướng dẫn", 16, 918, 32);
            var controls = Box(guide, "Controls", 28, 86, 862, 378);
            var journey = Box(guide, "Chapters", 28, 86, 862, 378);
            journey.gameObject.SetActive(false);

            void Row(int column, int line, string key, string action)
            {
                int x = column * 438;
                int y = line * 46;
                var row = Box(controls, "Control", x, y, 424, 41);
                Fill(row, line % 2 == 0 ? Recess : Panel);
                Fill(Box(row, "Rule", 132, 9, 1, 23), Frame);
                Label(row, "Key", key, 0, 0, 136, 41, 16, Gold, TextAnchor.MiddleCenter).fontStyle = FontStyle.Bold;
                Label(row, "Action", action, 144, 0, 276, 41, 16, Paper);
            }
            Row(0, 0, "WASD / Mũi tên", "Di chuyển");
            Row(0, 1, "Shift / C", "Chạy nhanh / Cúi người");
            Row(0, 2, "J / Enter", "Tấn công, hoặc nhấp chuột trái");
            Row(0, 3, "K", "Lướt né · Hồi sau 1,6 giây");
            Row(0, 4, "Space", "Nhảy qua gai và hố thấp");
            Row(0, 5, "Q", "Ném đá · Hồi sau 0,8 giây");
            Row(0, 6, "E", "Tương tác, mở cổng, nghỉ tại đèn");
            Row(0, 7, "F / H", "Đèn tay ở Cánh Đồng / Gọi Cò");
            Row(1, 0, "I / Tab", "Mở hoặc đóng túi đồ");
            Row(1, 1, "B", "Mở hoặc đóng cửa hàng");
            Row(1, 2, "Esc", "Đóng túi, cửa hàng hoặc bia đá");
            Row(1, 3, "1 / 2", "Linh dược nhỏ / lớn");
            Row(1, 4, "3 / 4", "Bùa Hộ Thân / Trà Thảo Mộc");
            Row(1, 5, "5 / 6", "Bùa Hỏa Linh / Bùa Trấn Yểm");
            Row(1, 6, "R", "Gọi lính tại đèn ở Đình Làng");
            Label(controls, "BossRule", "Khi đấu boss, túi và cửa hàng bị khóa. Vẫn dùng được phím 1–6.",
                443, 319, 416, 56, 15, Muted, TextAnchor.MiddleCenter, true);

            void Chapter(int index, string name, string body)
            {
                var row = Box(journey, "Chapter", 0, index * 94, 862, 86);
                Art(row, "LacTile", false).type = UnityEngine.UI.Image.Type.Sliced;
                Label(row, "Name", name, 16, 0, 173, 86, 18, Gold, TextAnchor.MiddleCenter).fontStyle = FontStyle.Bold;
                Label(row, "Body", body, 204, 0, 637, 86, 17, Paper, TextAnchor.MiddleLeft, true);
            }
            Chapter(0, "I   Cánh Đồng", "Hạ Chuột Tro ở hang tây bắc hoặc trên đường tuần tra. Nhặt chìa khóa, dùng E mở cổng phòng tím và thu mảnh trống đầu tiên.");
            Chapter(1, "II   Giếng Làng", "Săn Ma Nước ở Rừng Tre, Sân Đình và Vườn Sen. Dùng E đặt ba ấn vào đúng bệ. Khi nước rút, hạ Cua Đá, lấy ngọc và mảnh trống rồi qua cổng đông.");
            Chapter(2, "III   Đình Làng", "Cầu tan: hạ Bóng Rơm, E ở hiên nhà và bia gốc đa. E tại đèn cổng làng, cầu hoặc sân đình để lưu và hồi máu. R ở cầu để luyện lại. E tại bệ gọi Quỷ Trống Đồng, né 3 đòn rồi đánh lõi.");
            Chapter(3, "Mệnh Hồn", "Bắt đầu với 3 mạng, tối đa 10. Nhặt 5 mảnh để thêm 1 mạng. Đèn hồi máu và lưu hành trình. Hố sâu và gai nặng gây 50% máu tối đa trước giảm sát thương.");
            var toggle = MakeButton(guide, "Page", "Hành trình", 244, 476, 206, 48, () =>
            {
                bool showJourney = controls.gameObject.activeSelf;
                controls.gameObject.SetActive(!showJourney);
                journey.gameObject.SetActive(showJourney);
            });
            var caption = toggle.GetComponentInChildren<UnityEngine.UI.Text>();
            toggle.onClick.AddListener(() => caption.text = controls.gameObject.activeSelf ? "Hành trình" : "Điều khiển");
            MakeButton(guide, "Back", "Quay lại", 468, 476, 206, 48, () =>
            {
                Object.Destroy(guide.gameObject);
                hero.gameObject.SetActive(true);
                sound.gameObject.SetActive(true);
            }, false);
        }
    }
}
