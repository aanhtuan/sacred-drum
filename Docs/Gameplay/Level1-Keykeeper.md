# Map 1 · Chuột Tro giữ chìa

Cả hai bố cục dùng nền đất liền mạch và tường đá cùng kiểu với hang Chuột Tro. Các ô tường nối sát nhau, chừa lối đi và vùng phun lửa; đầu phun nằm trong hốc đá dễ thấy. Lớp đường xanh đã được gỡ; va chạm địa hình vẫn bám tường, biên map và vật cản.

- **Đánh gậy (J):** Animation Event kích hoạt lực đánh tại 0,36 giây, khung gậy duỗi. Trúng đòn có nháy màu, mảnh va chạm và phản lực. Đòn kết liễu bỏ collider ngay; quái trong nhóm được ẩn sau hoạt ảnh để có thể phục hồi nếu nhóm chưa hoàn thành.
- **Túi đồ (I/Tab):** 4 ô trang bị và lưới 4×4. Các bản sao của Mảnh Đồng Cổ dùng cùng một ô. Minh có 100 HP. Đeo Vòng Đá Hộ Mệnh tăng giới hạn lên 130 HP; tháo vòng đưa giới hạn về 100. Cả hai giữ nguyên tỉ lệ máu hiện tại. Đồ bổ trợ mới nhặt được tự trang bị nếu còn ô; khi đủ 4 ô, đồ nằm trong túi và có thông báo bấm I để đổi.
- **Shop (B):** bán Bình Linh Dược Nhỏ (20 vàng), Bình Linh Dược Lớn (55), Bùa Hộ Thân Tạm Thời (40), Trà Thảo Mộc (25). Phím **1–4** dùng nhanh theo thứ tự trên. Không mở Shop hoặc mua đồ khi giao tranh với Chuột Tro. Shop và Túi đồ tạm dừng gameplay; thời gian hiệu ứng và hồi chiêu tính theo thời gian chơi. HUD hiển thị thời gian còn lại của Bùa và Trà bên dưới thanh máu. Trà chỉ tăng tốc vì Map 1 chưa có thể lực. Giảm sát thương từ vòng đá và bùa được nhân với nhau; sát thương nhận vào làm tròn, tối thiểu 1 HP. Huyết Ấn hồi 5% sát thương thực gây ra, tối thiểu 1 HP mỗi mục tiêu trúng đòn. Đồ và vàng giữ qua checkpoint trong lượt Map 1.
- **Farm:** 12 chuột đồng có thanh máu, mỗi con có 45 HP (ba đòn gậy 15 sát thương). Chuột dừng chạy, quay mặt và cắn 8 HP nếu Minh đứng trong tầm. Chuột nhỏ rơi 12 vàng cùng cơ hội nhận đồ bổ trợ; lô rơi đầu cho Mảnh Đồng Cổ và có bảo hiểm rơi Vòng Đá Hộ Mệnh đầu lượt. Nhặt đồ bằng cách đi qua điểm rơi. Chuột đồng ẩn sau hiệu ứng chết và hồi sinh tại chỗ xuất phát sau 28 giây, khi Minh cách xa hơn 3,5 đơn vị. Khi Minh hồi sinh ở checkpoint, các chuột đang ẩn có thể trở lại sớm nếu đủ khoảng cách. Chuột do boss gọi không rơi đồ và không hồi sinh theo cơ chế này.
- **Chuột Tro:** ở hang phía tây bắc, có lối vào phía đông dùng chung cho cả hai bố cục. Boss có 500 HP và 6 giáp nên gậy đầu màn chỉ gây 9 sát thương. Vuốt kép và phun độc gây 28 HP; quét đuôi, vồ, dậm đất, gầm và phục kích gây 38 HP. Chuột triệu hồi có 15 HP. Thanh máu Boss hiện trên cùng khi vào tầm giao tranh. Vòng trên đất báo vùng bị đánh. Boss còn sống sẽ về chỗ phục kích và hồi máu khi Minh chết.
- **Bù nhìn và bẫy:** Bù nhìn có 75 HP và đánh 14 HP. Bẫy thường gây 15–20 HP. Hố tử thần vẫn hạ Minh ngay; đòn thường dùng chung 0,8 giây miễn sát thương sau khi trúng.
- **Qua màn:** nhặt Chìa Khóa Đền Cổ từ Chuột Tro để lưu vào Túi đồ. Nhấn **E** tại cổng phòng tím, lấy mảnh trống và chọn **Đến Giếng Làng**. Chìa không bị tiêu hao, không thể bán hoặc vứt.

| Đòn | Dấu hiệu | Khung tác động (từ 0) |
| --- | --- | --- |
| Quét đuôi / vồ | Vòng cam ở chân boss / điểm lao đã khóa | 6 / 6 |
| Phun độc / vuốt kép | Vòng xanh ở điểm rơi / vòng cam trước mặt | 8 / 4 và 10 |
| Dậm đất / gầm cuồng nộ | Vòng cam quanh boss, lớn hơn khi gầm | 8 / 6 |
| Gọi chuột / phục kích | Sprite tụ năng lượng / vòng cam ở vị trí khóa | 8 / 10 |
| Kết liễu | Tắt va chạm và vòng báo, nhả chìa | GIF hạ gục 2,08 giây |

Chuột Tro dùng 11 GIF trong suốt: 8 đòn, đứng chờ, trúng đòn và gục. Giữ nhịp khung nguồn, lọc Point và không nén texture. Hoạt ảnh trúng đòn chỉ hiện giữa các chiêu để giữ dấu hiệu ra đòn. Các đòn dùng chung một LineRenderer; vòng báo được dọn khi boss chết hoặc người chơi hồi sinh.

Chạy **SacredDrum → LDtk Level 1 → Check field economy in Play Mode** trong Map 1. Phép kiểm tra tự đặt vị trí để cô lập từng chặng. Dừng Play Mode để phục hồi scene đã lưu.
