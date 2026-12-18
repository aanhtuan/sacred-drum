# SacredDrum — bảng thành tích

[Dashboard](https://supabase.com/dashboard/project/ikncbkcxsgidyisoyygp) · [Table Editor](https://supabase.com/dashboard/project/ikncbkcxsgidyisoyygp/editor) · [Authentication](https://supabase.com/dashboard/project/ikncbkcxsgidyisoyygp/auth/providers)

Project Free riêng tại Singapore. SQL trong migrations đã được áp dụng trực tiếp trên Cloud; không chạy lại lệnh CREATE trên cùng project. Không cần Docker. Unity đọc URL và publishable key từ Assets/Resources/SacredDrumCloud.json.

Để chơi không cần email, dự án cần bật Anonymous Sign-Ins. Phiên gắn với tài khoản hệ điều hành: Windows Credential Manager hoặc Secret Service qua /usr/bin/secret-tool trên Linux. Không có cơ chế khôi phục khi mất phiên. Đổi tên trên cùng phiên vẫn tính là một người chơi.

## Thử trong game

1. Bắt đầu hành trình mới, nhập tên. Bản lưu từ trước khi có mã hành trình vẫn chơi offline.
2. Nhặt mảnh trống ở Cánh Đồng, qua cổng Giếng Làng, ghép trống tại Đình Làng. Kiểm tra game_results: map_id 1, 2, 3 là từng màn; 0 là cả hành trình. Thời gian tính bằng giây chơi, gồm các lần thử lại. gold là số dư, gold_collected là vàng nhặt được trong phần tương ứng sau khi áp dụng quy tắc hoàn tác khi chơi lại.
3. Trong Bảng xếp hạng chọn Máy (Top 5), Tổng hoặc Màn 1–3 (Top 10), Của tôi (10 hành trình gần nhất). Điểm giảm dần, số lần chết rồi thời gian tăng dần.
4. Nếu mất mạng khi qua màn, kiểm tra hon-trong-pending.json trong Application.persistentDataPath. Game thử gửi lại sau 45 giây, khi khởi động lại hoặc mở bảng online. Khóa duy nhất gồm người chơi, mã hành trình và màn giúp tránh ghi trùng.

Bảng bật RLS, không cấp quyền trực tiếp cho client. sd_submit sử dụng auth.uid(); sd_board không trả ID. Kết quả do client tính nên không bảo đảm chống sửa điểm. Không đưa khóa quản trị hoặc mật khẩu vào Unity.
