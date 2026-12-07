# SacredDrum — danh sách commit để duyệt

Ngày đóng gói: 2026-12-07. Base: `d239a69` trên `main`.

Các commit và nhánh dưới đây được tạo cục bộ; chưa push. `main` không thay đổi. Không sửa thêm code, scene hoặc asset khi chia Git; chỉ thêm tài liệu này.

## Cách đọc các nhánh

Đây là các nhánh nối tiếp theo phụ thuộc: mỗi nhánh chứa các task trước nó. Khi review task, so với nhánh nền ngay trước, không so toàn bộ với `main`. Nhánh cuối `test/skill-upgrade-validation` chứa bản đầy đủ.

Các task dùng chung pause, combat và thử lại. Code boss nằm ở task boss; collider lõi được nối cùng các thay đổi của scene Level2 ở task Giếng Làng. Hai scene giữ nguyên byte đã được Unity Editor lưu, không tách hay sửa YAML để chia commit.

| Thứ tự | Nhánh task | Nền để review | Commit |
| --- | --- | --- | --- |
| 1 | `feat/gameplay-pause-feedback` | `main` | `eefce0b` |
| 2 | `feat/encounter-retries` | `feat/gameplay-pause-feedback` | `7aed536` |
| 3 | `feat/field-skill-challenges` | `feat/encounter-retries` | `0db5bd8` |
| 4 | `feat/thuy-anh-attack-patterns` | `feat/field-skill-challenges` | `012f9b5` |
| 5 | `feat/well-observation-puzzles` | `feat/thuy-anh-attack-patterns` | `a8812fa` |
| 6 | `feat/white-stork-guide` | `feat/well-observation-puzzles` | `7ca2bfb` |
| 7 | `test/skill-upgrade-validation` | `feat/white-stork-guide` | `f339762` |
| 8 | `test/skill-upgrade-validation` | Commit kiểm chứng ngay trước | `docs(gameplay): record skill upgrade rules checks and task branches` |

## Nội dung từng commit

### 1. `eefce0b` — feat(gameplay): coordinate reading pauses and combat feedback

Nhánh: `feat/gameplay-pause-feedback`.

- Thêm GameplayFlow dùng chung cho lúc đọc và hit-stop, tránh khôi phục thời gian sai khi hai hiệu ứng chồng nhau.
- Thêm âm thanh gậy hụt/trúng/hạ quái và cảnh báo; hạ quái dừng hình 0,045 giây.
- Chặn điều khiển, sát thương và lời nhắc đình khi thế giới đang dừng; hỗ trợ reset hiệu ứng lóe.
- Đây là nền dùng chung, các task tiếp theo nối các cue vào AI và scene. Không đổi HP, sát thương hoặc package.

Tệp trong commit:

- `Assets/Scripts/Gameplay/GameplayFlow.cs`
- `Assets/Scripts/Gameplay/GameplayFlow.cs.meta`
- `Assets/Scripts/Gameplay/CombatFeedback.cs`
- `Assets/Scripts/Gameplay/CombatFeedback.cs.meta`
- `Assets/Scripts/Gameplay/DamageFlash.cs`
- `Assets/Scripts/Player/PlayerController.cs`
- `Assets/Scripts/Player/PlayerHealth.cs`
- `Assets/Scripts/PlayerHealthAndScore.cs`
- `Assets/Scripts/UI/DinhLangDisplay.cs`

### 2. `7aed536` — feat(gameplay): retry unfinished encounters without a life limit

Nhánh: `feat/encounter-retries`.

- Thêm EncounterGroup với trạng thái chưa bắt đầu/đang diễn ra/hoàn thành; chết chỉ reset nhóm chưa hoàn thành, khôi phục HP/collider/AI và giữ nhóm đã xong.
- Bỏ giới hạn ba lượt ở Cánh đồng và Giếng Làng; giữ tiến độ nhiệm vụ, điểm thử lại và giá trị HP/sát thương cũ trong phiên chơi. Thưởng nhóm một lần để tránh farm điểm khi hồi sinh.
- Bóng Rơm khóa hướng lấy đà, gậy không hủy đòn đã cam kết trừ khi hạ quái; thêm khoảng hồi 0,65 giây. Ma Nước hỗ trợ reset và độ lệch nhịp bắn.
- Phụ thuộc: feat/gameplay-pause-feedback. Không thêm lưu tiến độ ra ổ đĩa.

Tệp trong commit:

- `Assets/Scripts/Gameplay/EncounterGroup.cs`
- `Assets/Scripts/Gameplay/EncounterGroup.cs.meta`
- `Assets/Scripts/Gameplay/EnemyHealth.cs`
- `Assets/Scripts/Gameplay/ScarecrowPatrol.cs`
- `Assets/Scripts/Gameplay/WaterSpiritGuard.cs`
- `Assets/Scripts/Gameplay/Level1Manager.cs`
- `Assets/Scripts/Gameplay/GiengLangAdventure.cs`

### 3. `0db5bd8` — feat(level1): stage skill encounters and require both key guards

Nhánh: `feat/field-skill-challenges`.

- Bố trí bốn nhóm Cánh đồng: học đọc đòn, chiến đấu cạnh cửa lửa, hai lính giữ khóa và tuyến tuần tra phụ; lưu điểm thử lại phù hợp bản đồ A/B.
- Chỉ nhặt chìa khóa sau khi hạ cả hai lính; tiếp tục kiểm tra khi người chơi đứng trong trigger. Giữ chu kỳ A/B 90 giây và cảnh báo 5 giây.
- HUD hiển thị thử lại không giới hạn, số lần thử lại, tên điểm lưu và ký ức An Mộc khi lấy mảnh trống.
- Scene giữ nguyên bản đã được Unity Editor lưu; bao gồm trường serialized của Cò Trắng đã có. Phụ thuộc: feat/encounter-retries.

Tệp trong commit:

- `Assets/Scripts/Gameplay/LevelKey.cs`
- `Assets/Scenes/Level1_CanhDongBiLangQuen.unity`
- `Assets/Scripts/UI/Level1Hud.cs`
- `Assets/UI/Level1/Level1Hud.uxml`
- `Assets/UI/Level1/Level1Hud.uss`

### 4. `012f9b5` — feat(boss): vary Thuy Anh rounds and share normal staff collision

Nhánh: `feat/thuy-anh-attack-patterns`.

- Thay chuỗi đòn theo vòng: Đập/Sóng/Đập; Sóng/Đập/Sóng; Đập/Hai sóng nối tiếp/Đập. Sóng thứ hai có cảnh báo riêng, không tính thành ô đòn thứ tư.
- Lõi nhận sát thương qua cùng lấy đà, cooldown, overlap và kiểm tra tường của gậy thường; bỏ nhánh input đánh lõi riêng.
- Giữ thời gian báo đòn, cửa lõi 4,8 giây và ba lần đánh lõi để thắng.
- Phụ thuộc: feat/field-skill-challenges. Collider lõi được nối trong scene Level2 của task Giếng Làng kế tiếp.

Tệp trong commit:

- `Assets/Scripts/Gameplay/BossWeakPoint.cs`
- `Assets/Scripts/Gameplay/BossWeakPoint.cs.meta`
- `Assets/Scripts/Gameplay/PlayerCombat.cs`
- `Assets/Scripts/Core/DinhLangEncounter.cs`

### 5. `a8812fa` — feat(level2): connect pedestal riddles to replayable world clues

Nhánh: `feat/well-observation-puzzles`.

- Thêm bia Nước/Sen/Trống và chuỗi đèn Giữa/Phải/Trái có thể xem lại. Ba bệ A/B/C dùng manh mối trong cảnh, giải theo thứ tự tùy ý.
- Trả lời sai đóng lượt và yêu cầu đọc bia/xem hết đèn trước khi thử tiếp; không phạt HP hay điểm. Đọc câu đố, manh mối và ký ức dừng thế giới hoàn toàn.
- Bố trí ba nhóm Ma Nước: nền khô, nước nông và hai hướng bắn lệch nhịp; mở ký ức khi thu hồi mảnh trống. Nối collider lõi boss trong cùng scene.
- Giữ GUID và glyph tiếng Việt trong font fallback đã được Unity cập nhật. Phụ thuộc: feat/thuy-anh-attack-patterns.

Tệp trong commit:

- `Assets/Scripts/Gameplay/WellClues.cs`
- `Assets/Scripts/Gameplay/WellClues.cs.meta`
- `Assets/Scripts/PedestalQuizUI.cs`
- `Assets/Scripts/StonePedestal.cs`
- `Assets/Scripts/Gameplay/GiengLangAdventure.cs`
- `Assets/Scenes/Level2_GiengLang.unity`
- `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset`

### 6. `7ca2bfb` — feat(guide): refine White Stork flight and observation hints

Nhánh: `feat/white-stork-guide`.

- Giữ và đóng gói thay đổi Cò Trắng có sẵn: thu nhỏ, xuất hiện vài giây, gọi lại bằng H, bay theo hướng di chuyển, nghiêng/cánh và mờ dần.
- Gợi ý cách quan sát bia/đèn và né/phản công; không đọc sẵn đáp án. HUD Giếng Làng hiển thị thử lại không giới hạn.
- Phụ thuộc: feat/well-observation-puzzles. Trường serialized liên quan đã có trong hai scene ở các task trước.

Tệp trong commit:

- `Assets/Scripts/Gameplay/WhiteStorkGuide.cs`

### 7. `f339762` — test(gameplay): add encounter puzzle and boss integration checks

Nhánh: `test/skill-upgrade-validation`.

- Thêm công cụ dựng cấu hình scene qua API Unity Editor và hai menu kiểm chứng Play Mode. Asset mới đi cùng .meta.
- Bộ kiểm chứng chủ động đặt vị trí/thay trạng thái để kiểm tra nhóm, thử lại, chìa khóa, pause, manh mối, thứ tự giải bệ và lõi boss qua gậy thường.
- Kết quả đã ghi ngày 2026-12-03: 22/22 Cánh đồng, 35/35 Giếng/boss; không coi đây là lượt chơi tự nhiên hay đánh giá độ vui.
- Phụ thuộc: feat/white-stork-guide. Không chạy lại Play Mode trong lượt chỉ chia Git này; tài liệu và báo cáo được thêm ở commit kế tiếp.

Tệp trong commit:

- `Assets/Editor/SkillUpgradeSetup.cs`
- `Assets/Editor/SkillUpgradeSetup.cs.meta`
- `Assets/Editor/SkillUpgradeChecks.cs`
- `Assets/Editor/SkillUpgradeChecks.cs.meta`

### 8. docs(gameplay): record skill upgrade rules checks and task branches

Nhánh: `test/skill-upgrade-validation`.

- Ghi luật hiện hành; đánh dấu tài liệu ba mạng là lịch sử.
- Lưu hai báo cáo Play Mode ngày 2026-12-03 và ảnh quan sát UI.
- Thêm bảng nhánh, hash và nội dung commit trong tài liệu này để Owner duyệt trước khi push.

## Kiểm chứng và phần giữ ngoài commit

- Khi chia Git: kiểm tra danh sách file stage, diff stat, `git diff --cached --check`, mẫu credentials, đường dẫn sinh tự động và `.meta` của script mới trước từng commit.
- Đối chiếu SHA-256 các file ban đầu với bản sao lưu để bảo đảm thao tác Git không thay nội dung gameplay, scene, font hoặc ảnh.
- Kết quả Play Mode 22/22 Cánh đồng và 35/35 Giếng/boss là kết quả đã ghi ngày 2026-12-03; không chạy lại gameplay hoặc Windows build trong lượt đóng gói Git này.
- Chưa đánh giá bằng năm người chơi và chưa xác nhận độ cuốn hút/thời lượng chơi. Xem [SkillUpgrade-Validation.md](SkillUpgrade-Validation.md) để đọc phạm vi và giới hạn.
- `.mcp.json` là cấu hình MCP cục bộ, giữ nguyên trên máy và không đưa vào commit. Không commit cache Unity, token hoặc dữ liệu đăng nhập.
- Thư mục sao lưu trước khi chia Git nằm ngoài repository, trong `/tmp/sacreddrum-before-task-commits-*`; gồm patch, archive, refs và SHA-256.
