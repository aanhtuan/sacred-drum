> **Lịch sử kiểm chứng:** nội dung dưới đây mô tả bản trước ngày 2026-12-03. Luật ba mạng và các kết quả cũ không áp dụng cho bản thử hiện tại. Xem [SkillUpgrade-Validation.md](SkillUpgrade-Validation.md) cho luật thử lại không giới hạn và kết quả mới. Các fixture cũ về ba mạng/Game Over không phải bài kiểm chứng cho bản mới.

# Level 1: máu, mạng, checkpoint và mục tiêu

Scene duy nhất: `Assets/Scenes/Prototype_LDtk_Import.unity`.
Map và vị trí các mục tiêu: `Assets/_SacredDrum/03_Levels/Level01_CanhDong/LevelDesign/LDtkPrototype/Prototype_LDtk_Import.ldtk`.
Giữ nhân vật Minh, controller và các clip animation hiện có.

## Quy trình

- Bắt đầu với **3 mạng, mỗi mạng 3 máu**. Mạng đang chơi được tính trong số 3; chết lần thứ ba thì hết mạng.
- Đến đèn, nhấn **E** để lưu checkpoint. Đèn mới sáng một lần; trở lại đèn đã sáng và nhấn E vẫn có thể chọn lại checkpoint. Đèn vàng là điểm đang được chọn, đèn sáng màu xanh nhạt là điểm đã kích hoạt; HUD xác nhận khi lưu.
- Hết máu: dừng điều khiển, phát hiệu ứng gục dần trong 0,6 giây và báo chết đúng một lần. Sau khoảng 0,65 giây, nếu còn mạng, hồi sinh tại đèn được chọn; nếu chưa chọn đèn, về điểm xuất phát.
- Hồi sinh đủ 3 máu, bất tử 0,8 giây; xóa vận tốc, đòn đánh đang chờ và trạng thái trốn cũ. Giữ chìa khóa, đèn đã sáng, quái đã hạ và số đá còn lại. Bố cục và đồng hồ map không đặt lại.
- Nếu đang chuyển map, chờ collider của bố cục mới được áp dụng trước khi hồi sinh. Hai đèn gần cửa lửa được lùi xuống một ô để vùng nghỉ không che điểm chạm lửa. Tất cả checkpoint nằm trên ô đi được của cả A/B; vùng nghỉ tại đèn chặn phát hiện/đòn đánh và đường tìm kiếm của quái.
- Hết mạng: hiện **Thất bại**, dừng thế giới bằng `Time.timeScale = 0`. Nút **Chơi lại Level 1** khôi phục thời gian và nạp lại scene: 3 máu, 3 mạng, 3 đá, toàn bộ quái, chưa có khóa, đèn chưa kích hoạt, map A và đồng hồ 90 giây.
- Lấy chìa khóa ở nhánh khu trên, đến cổng phòng tím, nhấn **E**, rồi lấy mảnh trống để thắng. Số đèn không còn mở cổng. Phòng tím là vùng an toàn cố định; không thay tường/collider của phòng.

## Gợi ý

Ghi vị trí chết trước khi hồi sinh, gom thành cụm 3×3 ô. Chết đủ ba lần cùng cụm mở gợi ý đom đóm; HUD giải thích và đom đóm chỉ về hướng nghỉ gần đó khi quay lại vùng này. Lần thứ ba cũng là hết mạng, nên bộ đếm/gợi ý tồn tại qua thao tác chơi lại trong cùng phiên. Dữ liệu này chỉ nằm trong bộ nhớ, được xóa khi bắt đầu ứng dụng/Play Mode mới; không ghi save ra ổ đĩa.

## Dữ liệu và trách nhiệm code

- LDtk có `CheckpointLamp` (4 điểm, gồm checkpoint giữa trước đây), `LevelKey`, `LevelExitGate`, `LevelReward`. Chìa khóa đặt tại ô LDtk (36,11), có nhánh đường hai ô và cưa cạnh đường trong cả A/B; ô bên cạnh cưa vẫn là đường tránh. Người chơi phải đi lên qua các cửa lửa trước khi tới khu chìa khóa.
- `Tools/add_level1_objectives.py` bổ sung marker/nhánh chìa khóa theo cách có thể chạy lại, giữ IID/UID đã có và không sửa collision/tường/cây. Nếu chạy lại trình tạo bố cục cũ, chạy script này sau đó để khôi phục nhánh chìa khóa và cưa bảo vệ.
- Chạy **SacredDrum > LDtk Level 1 > Build gameplay** ở Edit Mode sau khi sửa LDtk. Builder đọc vị trí marker, giữ Player, dựng HUD và cập nhật scene. Scene được thêm đầu danh sách Build Settings để chức năng nạp lại scene hoạt động; các scene khác được giữ.
- `PlayerHealth`: máu, thời gian miễn sát thương, checkpoint, sự kiện `Died`. Không tự quyết định số mạng hoặc Game Over.
- `Level1Manager`: mạng, trạng thái `Playing/Respawning/Won/GameOver`, chìa khóa, cổng, checkpoint đang chọn và nạp lại màn. Chỉ nhận sự kiện chết khi đang `Playing`, ngăn trừ mạng trùng.
- `SafeZone`: vùng nghỉ cố định. AI tìm đường tránh vùng nghỉ; tìm đường kiểm tra/hướng dẫn vẫn được tới đèn.
- `DeathHints`: dữ liệu trong phiên; `DeathHintView`: hiển thị đom đóm. Không ghi trạng thái gameplay vào phần hiển thị.
- HUD dùng UI Toolkit với UXML/USS và PanelSettings riêng, hiển thị máu/mạng/đá/khóa/điểm hồi sinh/mục tiêu/đổi map. UI vẫn nhận chuột khi thế giới dừng ở màn kết quả.
- Sprite `BronzeKey.png` 16×16 do script vẽ bằng các hình pixel đơn giản; không dùng asset tải ngoài. Import Point, 16 PPU, không nén.

## Kiểm chứng

Menu **Check lives and objectives in Play Mode** chạy fixture cho mạng, tương tác E, checkpoint, giữ tiến độ, cảnh báo/chuyển map, Game Over, nhấn nút chơi lại bằng chuột, gợi ý tồn tại qua scene reload, nhận khóa và kết thúc màn.

Menu **Play full journey with two real map cycles** đợi A→B→A ở chu kỳ thật 90 giây, không tăng `timeScale`, sau đó dùng input bàn phím để đi qua các đèn, lấy khóa, mở cổng và lấy mảnh trống. Bộ điều khiển kiểm thử chọn làn tránh gai/cưa và chờ lửa tắt; không dịch chuyển người chơi trong lượt này. Đây là playthrough tự động, không thay thế đánh giá độ khó bởi người chơi thật.

Bộ kiểm tra cơ chế có dịch chuyển người chơi và điều chỉnh chu kỳ trong các fixture riêng. Báo cáo chi tiết sẽ nằm trong các file `Level1-*-checks.txt` cạnh tài liệu này. Windows x64 build không nằm trong phạm vi kiểm chứng này.

## Tệp thuộc thay đổi này

- Máu/mạng: `Assets/_SacredDrum/02_Characters/Player/Minh/Scripts/PlayerHealth.cs`, `Assets/_SacredDrum/03_Levels/Level01_CanhDong/Scripts/Level1Manager.cs`.
- Tương tác/an toàn: `Lamp.cs`, `SafeZone.cs`, `LevelKey.cs`, `LockedGate.cs`, `DeathHints.cs`, `DeathHintView.cs` trong `Assets/_SacredDrum/01_Core/GameFlow/`.
- Khóa thao tác và phục hồi: `PlayerController.cs`, `MinhSpriteAnimation.cs`, `PlayerCombat.cs`, `ThrowingStone.cs`, `HandLantern.cs`, `DamageFlash.cs`; AI/navigation chỉ bổ sung tránh vùng nghỉ và dừng khi kết thúc.
- Hiển thị: `Assets/_SacredDrum/05_UI/Scripts/Level1Hud.cs`, `Assets/_SacredDrum/05_UI/Level1/Level1Hud.uxml`, `Level1Hud.uss`, `Level1Panel.asset`.
- Dựng scene/dữ liệu: `Assets/_SacredDrum/10_Editor/Editor/LDtkLevel1Setup.cs`, source LDtk, scene LDtk, `Tools/add_level1_objectives.py`, `BronzeKey.png` và metadata. Build Settings thêm scene LDtk vào đầu, giữ các scene khác.
- Kiểm chứng: `Level1ProgressChecks.cs`, `Level1JourneyChecks.cs`; cập nhật các bộ kiểm tra combat/map/movement cho quy trình mới. Các fixture luôn khôi phục cấu hình nhận input sau khi chạy.

Bản sao lưu trước khi triển khai: `/tmp/sacreddrum-level1-lives-20261124-233609.tar.gz`. Chưa commit hoặc push.


## Kết quả thực tế — 2026-11-25

Kiểm tra trực tiếp bằng Unity MCP trong `SacredDrum`, đúng scene LDtk, Editor 6000.5.10f1.

| Bộ kiểm tra | Kết quả |
|---|---|
| Máu, mạng, checkpoint, giữ tiến độ, Game Over/chơi lại, gợi ý và mục tiêu | PASS 31/31 |
| Combat và va chạm | PASS 21/21 |
| Di chuyển quái | PASS 10/10; 127 mẫu không dừng khựng hoặc trượt lùi trong fixture |
| Lửa và chu kỳ map | PASS 20/20 |
| Checkpoint, mục tiêu và vùng an toàn A/B | PASS 20/20 |
| Chơi bằng input bàn phím qua hai chu kỳ thật 90 giây đến thắng | PASS 12/12 |
| Console cuối vòng chơi | PASS: không có lỗi |

Vòng chơi cuối dùng tốc độ thời gian bình thường, có một lần chết và kết thúc ở 2 mạng/3 máu; lưu đèn, lấy khóa, mở cổng bằng E và nhận mảnh trống. Đã quan sát A→B→A tự động, không tăng tốc hoặc dịch chuyển người chơi trong vòng này. Các fixture cơ chế riêng có điều khiển vị trí/thời gian để tái hiện trường hợp chết trong cảnh báo và chuyển map.

Ảnh vòng chơi cuối: `Captures/level1-final-win-20261125.png`; HUD: `Captures/level1-lives-hud-1.png`. Báo cáo chi tiết: `Level1-Progress-checks.txt`, `Level1-Combat-checks.txt`, `Level1-Movement-checks.txt`, `Level1-MapCycle-checks.txt`, `Level1-ObjectiveLayout-checks.txt`, `Level1-Journey-checks.txt`.

**NOT RUN:** đánh giá độ khó/cảm giác điều khiển bởi người chơi thật; Windows build. Playthrough tự động và các mẫu di chuyển xác nhận trường hợp đã kiểm tra, chưa chứng minh hết mọi tình huống khi chơi tự do.


## HUD tim — 2026-11-25

Làm gọn cụm chỉ số: 3 tim đỏ biểu diễn 3 máu, 3 tim vàng biểu diễn 3 mạng, tim mất được đổi thành viền xám. Hai hàng có nhãn riêng để tránh nhầm máu và mạng. Mục tiêu chuyển xuống góc trái dưới và rút ngắn câu chữ. Xóa dòng phím WASD/Shift/C/E/F/Q/J cố định. Đồng hồ góc phải hiển thị mm:ss trực tiếp trên màn chơi, không nền hoặc viền; chuyển màu cam và hiện cảnh báo khi gần đổi map.

Tệp sửa: `Assets/_SacredDrum/05_UI/Scripts/Level1Hud.cs`, `Assets/_SacredDrum/05_UI/Level1/Level1Hud.uxml`, `Level1Hud.uss`. Thêm hai ảnh pixel tim gốc `HeartFull.png`, `HeartEmpty.png` 16×16 và metadata Unity, import Point/không mipmap/không nén.

Kiểm chứng Play Mode: đủ 3 tim máu/3 tim mạng khi bắt đầu; nhận sát thương còn 2 tim máu/3 tim mạng; chết và hồi sinh khôi phục 3 tim máu/còn 2 tim mạng; đồng hồ đếm lùi và đổi màu/cảnh báo đúng. Kiểm tra visual tree xác nhận không còn controls, đồng hồ có nền trong suốt và không viền. Không có lỗi Console hay cảnh báo UI ở lần kiểm tra cuối; `git diff --check` PASS. Ảnh: `Captures/level1-heart-hud-final.png`. Không chạy lại toàn màn hoặc Windows build cho thay đổi giao diện này.
