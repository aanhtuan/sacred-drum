# Level 1: combat, bẫy và nước

Scene: `Assets/Scenes/Prototype_LDtk_Import.unity`. Giữ nhân vật Minh và animation hiện có.

## Điều khiển

- WASD / phím mũi tên: di chuyển; Shift: chạy; C / Ctrl: ngồi.
- J / chuột trái / Enter: đánh gậy theo hướng nhìn. Có thời gian hồi đòn.
- F: đèn cầm tay; Q: ném đá; E: tương tác.

## Code chính

- `PlayerCombat`: nhận lệnh đánh, phát animation, chờ 0.18 giây rồi kiểm tra vùng đánh. Mỗi quái nhận tối đa một lần sát thương trong một đòn; tường chặn đòn.
- `PlayerController`: di chuyển bằng Rigidbody2D; tạm ngưng ghi vận tốc khi bị đẩy lùi. Nước giảm tốc còn 55%.
- `ScarecrowPatrol`: tuần tra theo tuyến của bố cục A/B, tìm đường trên lưới collider hiện tại, phát hiện qua đường nhìn, tìm tại vị trí thấy cuối cùng trong tối đa 3 giây khi mất dấu rồi quay về tuần tra, cào sau 0.35 giây báo trước. Đá ném kéo quái đến vị trí tiếng động.
- `EnemyHealth` / `PlayerHealth`: 3 máu; quái rơi rơm, phát Hurt/Die và được xóa sau animation. Người chơi nhấp nháy, bất tử 0.8 giây sau khi bị đánh; chết thì chờ 0.65 giây rồi hồi sinh ở checkpoint.
- `HealthBarWorld`: hiển thị thanh máu trên đầu cả hai phía.
- `AttackArc`, `HitEffect`, `DamageFlash`, `WaterRipple`: chỉ hiển thị hiệu ứng, không tự gây sát thương.
- `HazardTrap`: gai bật/tắt có cảnh báo; cưa quay liên tục. Vị trí được đặt rõ trong LDtk theo từng bố cục, thay cho rải ngẫu nhiên.
- `DragonFire` / `DragonFireView`: lửa phun dài ngang cửa, logic và hình ảnh riêng. Xem `Level1-MapCycle.md` để biết chu kỳ và bố cục.
- `WaterWading`: đọc Tilemap Water từ map LDtk, giảm tốc và tạo sóng theo vận tốc thực tế. Collision tile Water được đặt None; Obstacle giữ nguyên.

Bụi/cây PNG mới do script `Tools/draw_field_props.py` vẽ trực tiếp, nền trong suốt. Không tải asset bên ngoài. Layer DeadTrees cũ được ẩn phần hiển thị và thay bằng cây mới; vị trí cây lấy từ layer cây tương ứng trong LDtk. Ba bụi trốn dùng HidingBush thay tile vuông.

## Cập nhật scene và kiểm tra

Trong Edit Mode, menu `SacredDrum > LDtk Level 1 > Build gameplay` cập nhật scene và lưu. Nhân vật Player được giữ lại trước khi tạo lại nhóm gameplay; trường hợp chưa có Player thì dùng prefab Minh.

Trong Play Mode, menu `SacredDrum > LDtk Level 1 > Check combat in Play Mode` chạy kiểm tra các đòn đánh, bẫy, va chạm, nước và hồi sinh. Bài kiểm tra tạm đổi vị trí Player, tắt AI và tạo quái thử ở vùng trống. Dừng Play Mode sau khi kiểm tra để trở lại scene đã lưu. Báo cáo ghi ở `/tmp/sacreddrum-combat-checks.txt` và Console.

Đây là kiểm tra cơ chế. Vẫn cần chơi xuyên suốt Level 1 để đánh giá nhịp độ, độ khó, đường đi và cảm giác điều khiển; không thay thế kiểm thử Windows x64.

Kết quả ngày 2026-11-18 trên Unity 6000.5.10f1: 21/21 kiểm tra combat PASS (lửa chuyển sang bộ kiểm tra riêng), Console không có error. Chi tiết trong `Level1-Combat-checks.txt`. Chưa chạy Windows build hoặc chơi xuyên suốt toàn level.

## Quy trình chết cập nhật 2026-11-25

`PlayerHealth` hiện chỉ quản lý máu, phát sự kiện chết và phục hồi người chơi. `Level1Manager` trừ mạng đúng một lần, đợi khoảng 0,65 giây và đợi map chuyển xong trước khi hồi sinh nếu còn mạng. Hết mạng thì hiện màn Thất bại và dừng thế giới. Chi tiết checkpoint, giữ tiến độ và chơi lại: `Level1-Lives.md`.

Kiểm tra hồi quy hiện tại: 21/21 PASS, bao gồm tín hiệu cào trước sát thương, gậy/rơm/knockback, gai/cưa, lội nước, tách collider quái và hồi sinh. Bài kiểm tra cào quan sát tín hiệu trong từng frame trước khi mất máu, thay cho lấy đúng một mẫu sau 0,15 giây.


## Sửa phát hiện gần người chơi — 2026-11-25

Đã bỏ điều kiện khoảng cách tới đầu tuyến tuần tra khỏi phát hiện và đuổi. Sau khi map đổi, đầu tuyến có thể nằm xa vị trí thực của quái; giới hạn cũ 5/6 ô khiến quái đứng sát Minh vẫn không phản ứng. Khoảng nhìn, tường, bụi trốn và vùng nghỉ vẫn được kiểm tra. Khi mất dấu, quái đi tới vị trí thấy cuối cùng thay vì biết vị trí mới của người đang trốn. Xem `Level1-Detection.md` và `Level1-Detection-checks.txt`.
