using System;
using System.Collections.Generic;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    public enum FieldItem
    {
        SmallElixir, LargeElixir, Ward, HerbalTea, BronzeShard,
        VitalStone, WindFeather, ResonanceGem, BloodSeal, TempleKey,
        WoodStaff, BronzeStaff, IronSword, TwinBlades, BronzeSpear, SealHammer,
        WaterSword, SpiritSword, Cloth, Leather, Bamboo, BronzeArmor,
        WaterArmor, SpiritArmor, Antidote, WaterWard, Fury, Revive,
        Incense, Belt, ThunderRing, SilverBell, ShieldStone, DemonFang,
        FishScale, DiamondSeal, AncientCoin, Pierce, RatFang, CrabShell,
        WaterCore, FireCharm, BindingCharm, WaterJade
    }

    public enum FieldItemKind { Recovery, Equipment, Quest, Weapon, Armor }
    public enum FieldItemRarity { Common, Uncommon, Rare, Legendary }

    public static class FieldItemCatalog
    {
        public sealed class Entry
        {
            public FieldItem Id { get; }
            public string Name { get; }
            public string Stats { get; }
            public string Description { get; }
            public FieldItemKind Kind { get; }
            public FieldItemRarity Rarity { get; }
            public int Price { get; }
            public float Cooldown { get; }
            public float Amount { get; }
            public float Secondary { get; }
            public float Duration { get; }
            public float MoveSpeed { get; }
            public float Stun { get; }
            public int MaxStacks { get; }
            public int DropWeight { get; }

            internal Entry(FieldItem id, string name, string stats, string description, FieldItemKind kind,
                float amount = 0, float secondary = 0, float duration = 0, float stun = 0, int price = 0,
                float cooldown = 0, FieldItemRarity rarity = FieldItemRarity.Common, int stacks = 1, int weight = 0, float speed = 1f)
            {
                Id = id; Name = name; Stats = stats; Description = description; Kind = kind; Rarity = rarity;
                Price = price; Cooldown = cooldown; Amount = amount; Secondary = secondary; Duration = duration; MoveSpeed = speed;
                Stun = stun; MaxStacks = stacks; DropWeight = weight;
            }
        }

        public const int RecoveryCount = 4;
        public const int EquipmentSlots = 4;
        public const string IconResource = "FieldItems/InventoryIcons";

        public static IReadOnlyList<Entry> Items { get; } = Array.AsReadOnly(new[]
        {
            new Entry(FieldItem.SmallElixir, "Bình Linh Dược Nhỏ", "Hồi 30% máu tối đa",
                "Linh dược đỏ đựng trong lọ thủy tinh. Hồi ngay khi uống.", FieldItemKind.Recovery,
                amount: .3f, price: 20, cooldown: 3),
            new Entry(FieldItem.LargeElixir, "Bình Linh Dược Lớn", "Hồi 70% máu tối đa",
                "Bình hồ lô bọc đồng, dùng khi bị thương nặng.", FieldItemKind.Recovery,
                amount: .7f, price: 55, cooldown: 5),
            new Entry(FieldItem.Ward, "Bùa Hộ Thân Tạm Thời", "Giảm 35% sát thương · 10 giây",
                "Khiên lam làm dịu các đòn đánh nhận vào trong thời gian ngắn.", FieldItemKind.Recovery,
                amount: .35f, duration: 10, price: 40, cooldown: 15),
            new Entry(FieldItem.HerbalTea, "Trà Thảo Mộc", "+20% tốc độ di chuyển · 8 giây",
                "Chén trà thơm giúp bước chân nhẹ hơn. Màn này chưa có thanh thể lực.", FieldItemKind.Recovery,
                amount: .2f, duration: 8, price: 25, cooldown: 10),
            new Entry(FieldItem.BronzeShard, "Mảnh Đồng Cổ", "+15% sát thương đánh thường mỗi mảnh",
                "Trang bị một ô để cộng sức mạnh của tối đa 5 mảnh đang có trong túi.", FieldItemKind.Equipment,
                amount: .15f, stacks: 5, weight: 40),
            new Entry(FieldItem.VitalStone, "Vòng Đá Hộ Mệnh", "+30 máu tối đa · Giảm 10% sát thương",
                "Vòng đá ánh xanh ngọc. Tỉ lệ máu hiện tại không đổi khi đeo hoặc tháo.", FieldItemKind.Equipment,
                amount: 30, secondary: .1f, weight: 24),
            new Entry(FieldItem.WindFeather, "Lông Vũ Gió", "+15% tốc độ chạy · +15% tốc độ đánh",
                "Lông chim xanh bạc làm nhẹ bước chân và nhịp vung gậy.", FieldItemKind.Equipment,
                amount: .15f, secondary: .15f, rarity: FieldItemRarity.Uncommon, weight: 18),
            new Entry(FieldItem.ResonanceGem, "Ngọc Cộng Hưởng", "20% chí mạng ×1,75 · Choáng 0,5 giây",
                "Đòn chí mạng từ viên ngọc tím làm đối thủ khựng lại.", FieldItemKind.Equipment,
                amount: .2f, secondary: 1.75f, stun: .5f, rarity: FieldItemRarity.Rare, weight: 9),
            new Entry(FieldItem.BloodSeal, "Huyết Ấn", "Hút máu bằng 5% sát thương thực gây ra",
                "Ấn đỏ chuyển sát thương sau giáp thành máu, tối thiểu 1 HP mỗi mục tiêu trúng đòn.", FieldItemKind.Equipment,
                amount: .05f, rarity: FieldItemRarity.Rare, weight: 9),
            new Entry(FieldItem.TempleKey, "Chìa Khóa Đền Cổ", "Mở cổng phòng tím ở Map 1",
                "Hạ Chuột Tro trong hang hoặc khi nó tuần tra để lấy chìa đồng. Không thể bán hoặc vứt.", FieldItemKind.Quest),
            new Entry(FieldItem.WoodStaff, "Gậy Gỗ", "Sát thương 100% • Tốc độ đánh 100%",
                "Đánh thường tầm gần.", FieldItemKind.Weapon, amount: 1.0f, secondary: 1.0f, price: 0),
            new Entry(FieldItem.BronzeStaff, "Gậy Đồng Cổ", "Sát thương 135% • Tốc độ đánh 100%",
                "Đòn trúng đẩy lùi nhẹ quái thường.", FieldItemKind.Weapon, amount: 1.35f, secondary: 1.0f, price: 120),
            new Entry(FieldItem.IronSword, "Kiếm Sắt", "Sát thương 150% • Tốc độ đánh 110%",
                "Chém nhiều quái trong vùng hình cung.", FieldItemKind.Weapon, amount: 1.5f, secondary: 1.1f, price: 180, rarity: FieldItemRarity.Uncommon),
            new Entry(FieldItem.TwinBlades, "Song Đao", "Sát thương 115% • Tốc độ đánh 160%",
                "Đánh liên tục, ưu tiên tốc độ và hiệu ứng trên đòn đánh.", FieldItemKind.Weapon, amount: 1.15f, secondary: 1.6f, price: 250, rarity: FieldItemRarity.Uncommon),
            new Entry(FieldItem.BronzeSpear, "Giáo Đồng", "Sát thương 175% • Tốc độ đánh 85%",
                "Đâm thẳng, xuyên tối đa 3 mục tiêu.", FieldItemKind.Weapon, amount: 1.75f, secondary: 0.85f, price: 300, rarity: FieldItemRarity.Uncommon),
            new Entry(FieldItem.SealHammer, "Búa Trấn Yểm", "Sát thương 220% • Tốc độ đánh 65%",
                "Đập diện rộng; quái thường bị choáng trong 0,5 giây.", FieldItemKind.Weapon, amount: 2.2f, secondary: 0.65f, price: 450, rarity: FieldItemRarity.Rare),
            new Entry(FieldItem.WaterSword, "Kiếm Hắc Thủy", "Sát thương 200% • Tốc độ đánh 115%",
                "Mỗi đòn thứ 5 tạo sóng nước gây thêm 75% sát thương vũ khí.", FieldItemKind.Weapon, amount: 2.0f, secondary: 1.15f, price: 600, rarity: FieldItemRarity.Rare),
            new Entry(FieldItem.SpiritSword, "Kiếm Linh Đồng", "Sát thương 260% • Tốc độ đánh 120%",
                "Mỗi đòn thứ 5 tạo sóng năng lượng gây thêm 100% sát thương vũ khí.", FieldItemKind.Weapon, amount: 2.6f, secondary: 1.2f, price: 950, rarity: FieldItemRarity.Legendary),
            new Entry(FieldItem.Cloth, "Áo Vải", "+10 HP tối đa • Giảm 5% sát thương • Tốc độ di chuyển 100%",
                "Áo vải nhẹ, không giảm tốc độ.", FieldItemKind.Armor, amount: 10, secondary: 0.05f, speed: 1.0f, price: 40),
            new Entry(FieldItem.Leather, "Giáp Da", "+25 HP tối đa • Giảm 12% sát thương • Tốc độ di chuyển 100%",
                "Giáp nhẹ, ưu tiên linh hoạt.", FieldItemKind.Armor, amount: 25, secondary: 0.12f, speed: 1.0f, price: 100),
            new Entry(FieldItem.Bamboo, "Giáp Tre", "+40 HP tối đa • Giảm 18% sát thương • Tốc độ di chuyển 97%",
                "Tăng chống chịu, giảm nhẹ tốc độ.", FieldItemKind.Armor, amount: 40, secondary: 0.18f, speed: 0.97f, price: 160, rarity: FieldItemRarity.Uncommon),
            new Entry(FieldItem.BronzeArmor, "Giáp Đồng", "+70 HP tối đa • Giảm 25% sát thương • Tốc độ di chuyển 92%",
                "Giáp nặng, phù hợp cận chiến.", FieldItemKind.Armor, amount: 70, secondary: 0.25f, speed: 0.92f, price: 300, rarity: FieldItemRarity.Rare),
            new Entry(FieldItem.WaterArmor, "Giáp Hắc Thủy", "+90 HP tối đa • Giảm 30% sát thương • Tốc độ di chuyển 95%",
                "Phòng thủ cao ở giai đoạn sau Boss Cua.", FieldItemKind.Armor, amount: 90, secondary: 0.3f, speed: 0.95f, price: 500, rarity: FieldItemRarity.Rare),
            new Entry(FieldItem.SpiritArmor, "Giáp Linh Đồng", "+120 HP tối đa • Giảm 35% sát thương • Tốc độ di chuyển 95%",
                "Giáp cao cấp cuối game.", FieldItemKind.Armor, amount: 120, secondary: 0.35f, speed: 0.95f, price: 800, rarity: FieldItemRarity.Legendary),
            new Entry(FieldItem.Antidote, "Thuốc Giải Độc", "Xóa độc • CD 8s",
                "Xóa trạng thái độc ngay lập tức; tiêu hao 1 khi dùng thành công.", FieldItemKind.Recovery, price: 30, cooldown: 8),
            new Entry(FieldItem.WaterWard, "Bùa Kháng Thủy", "Kháng nước 40% • 12s • CD 20s",
                "Giảm sát thương hệ nước trong 12 giây; tiêu hao 1.", FieldItemKind.Recovery, price: 45, cooldown: 20, duration: 12),
            new Entry(FieldItem.Fury, "Linh Dược Cuồng Chiến", "+25% sát thương • 8s • CD 20s",
                "Tăng sát thương gây ra trong 8 giây; tiêu hao 1.", FieldItemKind.Recovery, price: 65, cooldown: 20, duration: 8),
            new Entry(FieldItem.Revive, "Bùa Hồi Sinh", "Hồi sinh 30% HP • 1 lần/màn",
                "Tự động kích hoạt khi chết một lần mỗi màn; hồi 30% HP tối đa.", FieldItemKind.Recovery, price: 150),
            new Entry(FieldItem.Incense, "Hương An Thần", "5% HP/giây • 6s • CD 15s",
                "Hồi tổng tối đa 30% HP tối đa trong 6 giây, không vượt HP tối đa.", FieldItemKind.Recovery, price: 45, cooldown: 15, duration: 6),
            new Entry(FieldItem.Belt, "Đai Đồng Cổ", "+50 máu tối đa",
                "Cộng chỉ số khi trang bị.", FieldItemKind.Equipment, weight: 15),
            new Entry(FieldItem.ThunderRing, "Nhẫn Lôi Quang", "+10% tốc độ đánh",
                "Đòn đánh thứ 5 gây thêm 50% sát thương đánh thường.", FieldItemKind.Equipment, weight: 9, rarity: FieldItemRarity.Uncommon),
            new Entry(FieldItem.SilverBell, "Dây Chuông Bạc", "-10% hồi chiêu kỹ năng",
                "Giảm hồi chiêu sóng nước của Lõi Hắc Thủy và độc của Nanh Chuột. Không giảm hồi vật phẩm.", FieldItemKind.Equipment, weight: 10, rarity: FieldItemRarity.Uncommon),
            new Entry(FieldItem.ShieldStone, "Thạch Hộ Thân", "Lá chắn 15% HP tối đa • mỗi 20s",
                "Tạo lá chắn khi đang chiến đấu, tái tạo sau 20 giây.", FieldItemKind.Equipment, weight: 6, rarity: FieldItemRarity.Rare),
            new Entry(FieldItem.DemonFang, "Nanh Quỷ", "+25% sát thương khi HP <30%",
                "Nội tại hoạt động khi máu thấp; mất hiệu lực khi HP trở lại từ 30%.", FieldItemKind.Equipment, weight: 5, rarity: FieldItemRarity.Rare),
            new Entry(FieldItem.FishScale, "Vảy Linh Ngư", "Kháng nước 25%",
                "Giảm sát thương nhận từ đòn hệ nước.", FieldItemKind.Equipment, weight: 11, rarity: FieldItemRarity.Uncommon),
            new Entry(FieldItem.DiamondSeal, "Phù Ấn Kim Cương", "Giảm sát thương 15%",
                "Giảm sát thương nhận vào khi trang bị.", FieldItemKind.Equipment, weight: 5, rarity: FieldItemRarity.Rare),
            new Entry(FieldItem.AncientCoin, "Đồng Tiền Cổ", "+25% vàng",
                "Tăng vàng từ tiêu diệt quái.", FieldItemKind.Equipment, weight: 10, rarity: FieldItemRarity.Uncommon),
            new Entry(FieldItem.Pierce, "Bùa Phá Giáp", "Bỏ qua 15% giáp",
                "Áp dụng cho đòn vật lý.", FieldItemKind.Equipment, weight: 8, rarity: FieldItemRarity.Rare),
            new Entry(FieldItem.RatFang, "Nanh Chuột Hắc Ám", "+20% ST thường • Độc 20% ST/giây × 3s",
                "Đòn chí mạng gây độc; CD nội tại 8s.", FieldItemKind.Equipment, rarity: FieldItemRarity.Legendary),
            new Entry(FieldItem.CrabShell, "Mai Cua Hắc Thủy", "+60 HP • Giảm ST 20% • Lá chắn 25% HP",
                "Khi HP xuống dưới 25%, tạo lá chắn bằng 25% HP tối đa; CD 45s.", FieldItemKind.Equipment, rarity: FieldItemRarity.Legendary),
            new Entry(FieldItem.WaterCore, "Lõi Hắc Thủy", "+15% ST kỹ năng • Sóng nước 80% ST thường",
                "Mỗi đòn thứ 5 kích hoạt sóng nước diện rộng nếu nội tại sẵn sàng; CD 10s.", FieldItemKind.Equipment, rarity: FieldItemRarity.Legendary),
            new Entry(FieldItem.FireCharm, "Bùa Hỏa Linh", "200% sát thương đánh thường • CD 12s",
                "Đánh quanh người trong 2,6 ô. Quỷ Trống Đồng chỉ nhận sát thương khi lộ điểm yếu.", FieldItemKind.Recovery, price: 60, cooldown: 12),
            new Entry(FieldItem.BindingCharm, "Bùa Trấn Yểm", "Choáng quái 2s • boss 0,5s • CD 20s",
                "Khống chế trong 2,6 ô. Với Quỷ Trống Đồng, kéo dài thời gian lộ điểm yếu thêm 0,5 giây.", FieldItemKind.Recovery, price: 50, cooldown: 20),
            new Entry(FieldItem.WaterJade, "Ngọc Linh Thủy", "Mở lối về Đình Làng",
                "Nhận khi hạ Cua Đá. Mang cùng hai mảnh trống để mở lối về đình.", FieldItemKind.Quest),
        });

        private static Dictionary<string, Sprite> icons;
        public static Entry Get(FieldItem item) => Items[(int)item];

        // Enter Play Mode may preserve static fields while Unity unloads the previous sprites.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetIcons() => icons = null;

        public static Sprite Icon(FieldItem item)
        {
            string key = item.ToString();
            if (icons != null && icons.TryGetValue(key, out var cached) && cached) return cached;

            icons = new Dictionary<string, Sprite>();
            foreach (var icon in Resources.LoadAll<Sprite>(IconResource)) icons[icon.name] = icon;
            foreach (var icon in Resources.LoadAll<Sprite>("FieldItems/Equipment")) icons[icon.name] = icon;
            var shard = Resources.Load<Sprite>("FieldArt/BronzeShard");
            if (shard) icons[nameof(FieldItem.BronzeShard)] = shard;
            return icons.TryGetValue(key, out var sprite) ? sprite : null;
        }
    }
}
