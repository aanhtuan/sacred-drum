# Sửa phát hiện và đuổi của scarecrow — 2026-11-25

Scene kiểm tra: `Assets/Scenes/Prototype_LDtk_Import.unity`, Unity 6000.5.10f1. Không thay map, prefab hoặc animation Minh.

## Nguyên nhân đã tái hiện

Trong Play Mode, Minh đứng tại (33.65, -6.75), quái tại (33.62, -7.83). Minh không trốn, không ở vùng an toàn; đường nhìn thông thoáng. Tuy nhiên đầu tuyến B là (31.50, -13.50), cách quái 6.06 ô. Code cũ ngừng nhìn ngoài 5 ô và ngừng đuổi ngoài 6 ô tính từ đầu tuyến, gây hiện tượng đi qua người chơi hoặc quay đầu dù người chơi đứng sát bên.

Bộ kiểm tra trước sửa thất bại ở 5 trường hợp: phát hiện xa đầu tuyến, đi về phía người chơi, cào xa đầu tuyến, phát hiện và đuổi tại hành lang trên sau đổi map. Bản báo cáo trước sửa nằm ở `/tmp/sacreddrum-detection-20261125/before.txt`; bản sao code cũ cùng thư mục.

## Thay đổi

- `Assets/_SacredDrum/02_Characters/Enemies/Scarecrow/Scripts/ScarecrowPatrol.cs`: bỏ hai điều kiện khoảng cách tới đầu tuyến. Nhìn thấy người chơi trong khoảng nhìn và không bị che thì đuổi, kể cả lúc quay về tuyến mới.
- Lưu `lastSeenPosition`. Khi mất dấu, tìm ở vị trí thấy cuối cùng trong 3 giây rồi tiếp tục tuần tra. Không theo vị trí mới của người đang trốn.
- Giữ các chặn hiện có: tường, bụi trốn, đèn an toàn/phòng tím, người chơi chết, thoát vùng map sắp đóng và trạng thái kết thúc level. Giữ thời gian báo trước đòn cào, tốc độ và cơ chế tìm đường.
- `Assets/_SacredDrum/10_Editor/Editor/Level1DetectionChecks.cs`: fixture Play Mode tái hiện giới hạn cũ, hành lang trên sau đổi sang B, tầm nhìn, tường, bụi, vùng nghỉ, mất dấu và đòn cào. Fixture có dịch chuyển nhân vật và gọi áp dụng bố cục B trực tiếp; không phải lượt chơi trọn màn hoặc chờ chu kỳ thật.

## Kiểm chứng

- Phát hiện: PASS 12/12; báo cáo `Level1-Detection-checks.txt`.
- Di chuyển: PASS 10/10; 103 mẫu, không khựng hoặc trượt lùi trong tuyến tuần tra kiểm tra; báo cáo `Level1-Movement-checks.txt`.
- Combat: PASS 21/21; báo cáo `Level1-Combat-checks.txt`.
- Console sau các kiểm tra: không có lỗi. `git diff --check`: PASS.

Chưa chạy lại toàn màn tới thắng hoặc hai chu kỳ 90 giây cho thay đổi nhỏ này. Chưa kiểm tra Windows build hoặc đánh giá độ khó bởi người chơi thật. Chưa commit/push.
