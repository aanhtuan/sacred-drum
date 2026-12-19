# SacredDrum — nâng thử thách bằng kỹ năng và quan sát

Phạm vi: ba chặng hiện có; Unity 6000.5.10f1; không thay art map hay nâng package.

## Luật triển khai

- Không giới hạn lượt. Chết hồi đầy HP và thử lại nhanh. HP/sát thương cũ được giữ.
- Nhóm có ba trạng thái: chưa bắt đầu, đang diễn ra, hoàn thành. Chết chỉ khôi phục nhóm đang diễn ra; nhóm hoàn thành, chìa khóa, đèn, bệ và mảnh trống được giữ trong scene hiện tại. Không phải hệ thống lưu qua lần đóng game.
- Bóng Rơm khóa hướng khi lấy đà 0,35 giây. Gậy không hủy đòn đã cam kết (trừ khi hạ quái). Sau đòn có 0,65 giây hồi sức; né bằng di chuyển. Giữ đồng hồ A/B 90 giây và báo trước 5 giây.
- Khóa yêu cầu hạ đủ hai lính trong nhóm giữ khóa; đi xuyên trigger khi khóa còn bị giữ không nhặt được. Trigger tiếp tục kiểm tra nếu người chơi đang đứng tại khóa khi hạ lính cuối.
- Bia bên giếng ánh xạ trái = Nước, giữa = Sen, phải = Trống. Đèn sáng giữa → phải → trái, mỗi nhịp 0,9 giây (sáng 0,6 giây). Xem lại bằng E, không giới hạn. Ba bệ giải tùy thứ tự.
- Đáp án của ba bệ: Sen; Giữa → Phải → Trái; Sen → Trống → Nước. Đây là thông tin cho người phát triển, không hiện trong gợi ý Cò Trắng.
- Sai đóng lần trả lời; không trừ HP hay điểm. Lần tương tác kế tiếp chuyển sang xem manh mối. Đọc bia và xem hết đèn để thử tiếp.
- Đọc câu đố, manh mối và ký ức dừng thời gian, vật lý, đạn, bẫy và sát thương. Đèn trình diễn dùng thời gian thực để vẫn xem được khi thế giới dừng.
- Ba nhóm Giếng làng: Ma Nước trên nền khô, vị trí bên dòng nước nông, hai Ma Nước bắn lệch nhau 0,9 giây khi bắt đầu giao chiến.
- Boss: vòng 1 Đập/Sóng/Đập; vòng 2 Sóng/Đập/Sóng; vòng 3 Đập/Hai sóng nối tiếp/Đập. Hai sóng có hai cảnh báo độc lập. Không tính sóng thứ hai thành một ô đòn thứ tư. Giữ báo đòn 1,15/1,05 giây và lộ lõi 4,8 giây. Trượt cửa sổ lặp lại vòng hiện tại.
- Lõi nhận đòn qua cùng vòng quét Physics2D, kiểm tra tường, 0,18 giây lấy đà và 0,65 giây hồi gậy. Ba lần trúng thắng. Chết ở boss giữ sân đã dọn, bệ và mảnh trống.
- Hạ nhóm làm khu vực yên và lưu điểm thử lại; mảnh trống mở ký ức ngắn của An Mộc. Cò Trắng giữ cách gọi H và cách bay hiện có.

## Phản hồi hành động

| Cue | Dấu hiệu | Thời lượng / dọn dẹp |
| --- | --- | --- |
| Gậy hụt | SFX_Staff_Swing + vòng gậy | Vòng tự hủy sau 0,22 giây |
| Trúng | SFX_SacredDrum_Hit, lóe và giật lùi | Lóe 0,2 giây; quái đang cam kết giữ vị trí/hướng |
| Hạ quái | SFX_Purify_Success, hiệu ứng mảnh, dừng hình | Dừng 0,045 giây theo thời gian thực; không tự thoát chế độ đọc |
| Lấy đà | Tư thế hiện có + SFX_Lantern_Flicker | Hướng khóa; không thêm rung camera |
| Nhóm xong | Thông báo, khu yên, điểm thử lại | Thưởng một lần khi cả nhóm xong, tránh farm điểm khi thử lại |

Không thêm chớp màn hình toàn phần, camera shake hay asset ngoài kho hiện có. Reset nhóm xóa đạn/cảnh báo và phục hồi màu/collider/HP.

## Cách kiểm tra lại

Mở scene được nêu, vào Play Mode, gọi menu `SacredDrum/Skill Upgrade/Check Level 1 (Play Mode)` hoặc `Check Well and Boss (Play Mode)`. Chỉ chạy trong phiên thử riêng; bộ kiểm tra di chuyển nhân vật và thay đổi tiến độ trong Play Mode. Dừng Play Mode để khôi phục scene đã lưu. Báo cáo chi tiết ở `/tmp/sacreddrum-upgrade-level1.txt` và `/tmp/sacreddrum-upgrade-level2.txt`.

## Kết quả thực tế — 2026-12-03

- **PASS 22/22 Cánh đồng**: dấu báo đòn, bị gậy đánh không hủy đòn cam kết, khoảng hồi sức, reset nhóm đang thua/giữ nhóm đã xong, hai lính giữ khóa, nhặt khóa qua trigger, bốn lần chết liên tiếp, giữ khóa, mở cổng và trigger mảnh trống/màn thắng. Báo cáo: [SkillUpgrade-Level1-checks.txt](SkillUpgrade-Level1-checks.txt).
- **PASS 35/35 Giếng/boss**: dừng thế giới và sát thương khi đọc; sai kết thúc lượt; xem lại manh mối; thứ tự đèn thực tế 1,2,0 (giữa, phải, trái); giải thứ tự 3→1→2; rút nước xong mới hiện mảnh; ký ức; chết giữ bệ/mảnh và reset nhóm; ba chuỗi boss, cảnh báo sóng thứ hai độc lập; cửa lõi 4,8 giây; gậy thường/cooldown/va chạm lấy đúng một lần HP lõi; thắng và thử lại boss giữ sân sạch. Báo cáo: [SkillUpgrade-Level2-checks.txt](SkillUpgrade-Level2-checks.txt).
- **PASS cấu hình scene**: các điểm tuyến tuần tra nằm trên ô không chặn của đúng A/B; điểm thử lại trên ô chung A/B, cách cửa lửa và quái. Bốn nhóm Cánh đồng (ba tình huống chính cùng một tuyến tuần tra phụ), ba nhóm Giếng. Scene được tạo/lưu bằng API Unity Editor, không sửa YAML trực tiếp.
- **PASS giao diện quan sát**: đã xem Game View cho ký ức thắng và bia; mở rộng panel để bia không chồng lên nút. Chiều cao nội dung bia 192,4 trong vùng 260 đơn vị, TMP báo không tràn. HUD bỏ tim mạng, hiển thị thử lại không giới hạn và tên điểm lưu theo nhóm/đèn.
- **PASS C# compilation**: Editor hoàn tất compile/domain reload; không còn lỗi C# hay exception gameplay trong lượt kiểm chứng cuối. Console vẫn có lỗi xác thực từ plugin AI Game Developer khác (`McpManagerClientHub`), tách biệt với bridge Unity MCP đã dùng để kiểm chứng; không sửa cấu hình xác thực.
- **PASS** `git diff --check`. Không commit/push. Bảo toàn thay đổi Cò Trắng đã có trước lượt này; cập nhật trong phạm vi gợi ý/HUD, không thay cách gọi H. Font fallback đã có sửa sẵn và Unity tiếp tục cập nhật glyph tự động khi hiển thị nội dung tiếng Việt; không thay thế bằng bản Git cũ.

Bộ kiểm tra chủ động đặt vị trí và đẩy trạng thái boss để tái hiện các tình huống. Đây không phải lượt chơi xuyên suốt bằng input tự nhiên, không xác nhận thời lượng 3–5 phút, chất lượng âm thanh nghe thực tế, độ khó hay độ vui. Các bài kiểm chứng cũ về ba mạng/Game Over là lịch sử của bản trước. Chưa chạy lại toàn bộ các bộ kiểm tra cũ.

Ảnh quan sát: `Captures/SkillUpgrade/field-memory.png`, `Captures/SkillUpgrade/clue-inscription-1.png`. Không lưu trạng thái fixture vào scene. Bản sao lưu trước thay đổi: `/tmp/sacreddrum-skill-upgrade-20261203-170229.tar.gz`.

## Đánh giá người chơi — NOT RUN

Mời 5 người chưa chơi thử đoạn Cánh đồng từ xuất phát đến cửa lửa và điểm lưu. Đo 3–5 phút thực tế, số lần chết và nguyên nhân. Mục tiêu: 4/5 giải thích được vì sao chết; 3/5 vượt trong ba lần; có hành vi dụ đòn/đổi vị trí/dùng đá; người giải đố chỉ ra manh mối. Kiểm tra không có đòn bắt buộc chịu và không lặp đoạn chuẩn bị dài.

Windows x64 build / thử bằng người chơi thật: chưa chạy. Không suy ra độ khó đạt yêu cầu từ compile hoặc kiểm tra tự động.

## Tệp đã sửa / thêm trong lượt triển khai

- `Assets/_SacredDrum/10_Editor/Editor/SkillUpgradeChecks.cs`
- `Assets/_SacredDrum/10_Editor/Editor/SkillUpgradeSetup.cs`
- `Assets/_SacredDrum/03_Levels/Level01_CanhDong/Scenes/Level1_CanhDongBiLangQuen.unity`
- `Assets/_SacredDrum/03_Levels/Level02_GiengLang/Scenes/Level2_GiengLang.unity`
- `Assets/_SacredDrum/03_Levels/Level03_DinhLang/Scripts/DinhLangEncounter.cs`
- `Assets/_SacredDrum/04_Systems/Combat/BossWeakPoint.cs`
- `Assets/_SacredDrum/04_Systems/Combat/CombatFeedback.cs`
- `Assets/_SacredDrum/04_Systems/Combat/DamageFlash.cs`
- `Assets/_SacredDrum/02_Characters/Enemies/Shared/Scripts/EncounterGroup.cs`
- `Assets/_SacredDrum/02_Characters/Enemies/Shared/Scripts/EnemyHealth.cs`
- `Assets/_SacredDrum/01_Core/GameFlow/GameplayFlow.cs`
- `Assets/_SacredDrum/03_Levels/Level02_GiengLang/Scripts/GiengLangAdventure.cs`
- `Assets/_SacredDrum/03_Levels/Level01_CanhDong/Scripts/Level1Manager.cs`
- `Assets/_SacredDrum/03_Levels/Level01_CanhDong/Scripts/LevelKey.cs`
- `Assets/_SacredDrum/04_Systems/Combat/PlayerCombat.cs`
- `Assets/_SacredDrum/02_Characters/Enemies/Scarecrow/Scripts/ScarecrowPatrol.cs`
- `Assets/_SacredDrum/02_Characters/Enemies/WaterSpirit/Scripts/WaterSpiritGuard.cs`
- `Assets/_SacredDrum/03_Levels/Level02_GiengLang/Scripts/WellClues.cs`
- `Assets/_SacredDrum/02_Characters/NPCs/CoTrang/Scripts/WhiteStorkGuide.cs`
- `Assets/_SacredDrum/05_UI/Scripts/PedestalQuizUI.cs`
- `Assets/_SacredDrum/02_Characters/Player/Minh/Scripts/PlayerController.cs`
- `Assets/_SacredDrum/02_Characters/Player/Minh/Scripts/PlayerHealth.cs`
- `Assets/_SacredDrum/02_Characters/Player/Minh/Scripts/PlayerHealthAndScore.cs`
- `Assets/_SacredDrum/04_Systems/Puzzle/StonePedestal.cs`
- `Assets/_SacredDrum/05_UI/Scripts/DinhLangDisplay.cs`
- `Assets/_SacredDrum/05_UI/Scripts/Level1Hud.cs`
- `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset` — đã có thay đổi trước lượt này; Unity cập nhật glyph.
- `Assets/_SacredDrum/05_UI/Level1/Level1Hud.uss`
- `Assets/_SacredDrum/05_UI/Level1/Level1Hud.uxml`
- `Captures/SkillUpgrade/clue-inscription-1.png`
- `Captures/SkillUpgrade/field-memory.png`
- `Docs/Gameplay/Level1-Lives.md`
- `Docs/Gameplay/Level1-MapCycle.md`
- `Docs/Gameplay/LuatChoi-DeXuat.md`
- `Docs/Gameplay/SkillUpgrade-Level1-checks.txt`
- `Docs/Gameplay/SkillUpgrade-Level2-checks.txt`
- `Docs/Gameplay/SkillUpgrade-Validation.md`
