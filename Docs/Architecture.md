# SacredDrum — Kiến trúc dự án

Ảnh chụp mã nguồn local ngày 19/12/2026. Phạm vi: cấu hình, scene đã lưu trên đĩa, C# và migration SQL. Không phải kết quả chạy Play Mode, kiểm thử Cloud hay Windows build.

Game 2D top-down chạy trên Unity 6000.5.10f1, C#, URP 17.6.0 và Input System 1.20.0. Một ứng dụng Unity xử lý gameplay trên máy người chơi. Supabase cung cấp danh tính và bảng thành tích. Các nhóm bên dưới là trách nhiệm trong cùng ứng dụng, không phải các dịch vụ hoặc assembly tách biệt.

## Thư mục theo chức năng

Trong [Assets/_SacredDrum](../Assets/_SacredDrum), tìm tính năng trước, sau đó tìm loại file. Ví dụ: [Minh](../Assets/_SacredDrum/02_Characters/Player/Minh), [Cua Đá Hắc Thủy](../Assets/_SacredDrum/02_Characters/Bosses/CuaDaHacThuy), [Map 2](../Assets/_SacredDrum/03_Levels/Level02_GiengLang), [kho đồ](../Assets/_SacredDrum/04_Systems/Inventory), [bảng xếp hạng online](../Assets/_SacredDrum/09_Online/Leaderboard).

Code dùng cho nhiều màn đặt theo trách nhiệm trong 01_Core hoặc 04_Systems. Code riêng cho một nhân vật nằm cạnh hình ảnh của nhân vật đó. Code riêng cho một màn nằm trong 03_Levels. Giữ đúng tên thư mục con Editor trong 10_Editor để Unity tách mã công cụ khỏi bản chơi. Các tài nguyên nạp bằng Resources.Load vẫn ở Assets/Resources.

## 1. Luồng chính

```mermaid
flowchart TD
    Boot["Unity khởi động"] --> L1["0 · Cánh Đồng / menu"]
    Boot --> Cloud["CloudScores · tồn tại qua scene"]
    L1 -->|Chơi mới| Field["Level1Manager"]
    L1 -->|Tiếp tục| Save["FieldInventory.Resume"]
    Save -->|Theo chỉ số đã lưu| Field
    Save --> Well
    Save --> Temple
    Field -->|Mảnh trống thứ nhất| Well["1 · Giếng Làng"]
    Well -->|Level2ExitPortal| Temple["2 · Đình Làng"]
    Temple -->|Phục hồi trống| End["3 · Ending"]
    Field --> Run["CampaignRun · kết quả lượt chơi"]
    Well --> Run
    Temple --> Run
    Run --> Board["CampaignBoard · Top 5 trên máy"]
    Run --> Queue["Hàng đợi gửi điểm"]
    Queue --> Cloud
    Cloud --> Auth["Supabase Auth"]
    Cloud --> RPC["sd_submit / sd_board"]
    RPC --> DB[("PostgreSQL · game_results")]
```

Chỉ số scene bắt đầu từ 0. Trong bảng điểm, map_id = 0 lại là **toàn hành trình**, còn 1, 2, 3 là từng màn. Không dùng lẫn hai cách đánh số.

## 2. Mở file nào để giải thích từng màn?

[Build Settings](../ProjectSettings/EditorBuildSettings.asset) xác định thứ tự scene. [JourneyScreens.cs](../Assets/_SacredDrum/05_UI/Scripts/JourneyScreens.cs) triển khai menu chơi mới, tiếp tục và kết quả trong lớp FieldInventoryCanvas. [FieldInventoryView](../Assets/_SacredDrum/05_UI/Scripts/FieldInventoryView.cs) gọi ShowTitle khi cần; không có scene menu riêng trong danh sách build.

| Scene | Điều phối và điều kiện |
| --- | --- |
| [Cánh Đồng](../Assets/_SacredDrum/03_Levels/Level01_CanhDong/Scenes/Level1_CanhDongBiLangQuen.unity) | [Level1Manager](../Assets/_SacredDrum/03_Levels/Level01_CanhDong/Scripts/Level1Manager.cs) quản lý trạng thái chơi, chết, chìa khóa và cổng. CollectFragment kiểm tra chìa khóa, cổng mở, chưa nhặt; ghi mảnh trống, cộng điểm và chốt màn 1. |
| [Giếng Làng](../Assets/_SacredDrum/03_Levels/Level02_GiengLang/Scenes/Level2_GiengLang.unity) | [StonePedestal](../Assets/_SacredDrum/04_Systems/Puzzle/StonePedestal.cs), [VillageSealRegistry](../Assets/_SacredDrum/03_Levels/Level02_GiengLang/Scripts/VillageSealRegistry.cs) và [DrumGuardianBoss](../Assets/_SacredDrum/02_Characters/Bosses/CuaDaHacThuy/Scripts/DrumGuardianBoss.cs) xử lý bệ, ấn và Cua Đá Hắc Thủy. [Level2ExitPortal](../Assets/_SacredDrum/03_Levels/Level02_GiengLang/Scripts/Level2ExitPortal.cs) kiểm tra hai mảnh trống, Ngọc Linh Thủy và trạng thái mở khóa nếu có tham chiếu puzzle. Khi đủ điều kiện, nhấn E gần cổng để chốt màn và chuyển scene. |
| [Đình Làng](../Assets/_SacredDrum/03_Levels/Level03_DinhLang/Scenes/Level3_DinhLang.unity) | [DinhLangEncounter](../Assets/_SacredDrum/03_Levels/Level03_DinhLang/Scripts/DinhLangEncounter.cs) điều khiển các pha, [BronzeWarlord](../Assets/_SacredDrum/02_Characters/Bosses/BronzeWarlord/Scripts/BronzeWarlord.cs) là Quỷ Trống Đồng. [DinhLangFinale](../Assets/_SacredDrum/03_Levels/Level03_DinhLang/Scripts/DinhLangFinale.cs) là phần khác của cùng lớp DinhLangEncounter: sau khi boss gục và có đủ hai mảnh, TryFinish phải thành công mới bắt đầu đoạn kết. |
| [Ending](../Assets/_SacredDrum/03_Levels/Ending/Scenes/Ending.unity) | [DinhLangEnding](../Assets/_SacredDrum/03_Levels/Ending/Scripts/DinhLangEnding.cs) tạo giao diện kết quả và xử lý chơi lại. |

## 3. Cấu trúc bên trong Unity

- **Nhập liệu và vật lý:** [PlayerController](../Assets/_SacredDrum/02_Characters/Player/Minh/Scripts/PlayerController.cs) đọc thao tác trong Update và cập nhật vận tốc Rigidbody2D trong FixedUpdate. [PlayerCombat](../Assets/_SacredDrum/04_Systems/Combat/PlayerCombat.cs) xử lý chiến đấu. GameplayFlow quản lý trạng thái đọc và dừng ngắn khi đánh trúng.
- **Máu và kho:** Map 1 tham chiếu PlayerHealth, FieldInventory và FieldInventoryView trong scene. Map 2–3 tham chiếu [PlayerHealthAndScore](../Assets/_SacredDrum/02_Characters/Player/Minh/Scripts/PlayerHealthAndScore.cs); script này có thể thêm FieldInventory và FieldInventoryView lúc chạy. Chỉ tìm trong Hierarchy ở Edit Mode sẽ bỏ sót các thành phần tạo động.
- **Vòng đời:** [CampaignRun](../Assets/_SacredDrum/01_Core/Campaign/CampaignRun.cs) giữ lượt hiện tại và mốc đầu màn để thử lại. SoulLives quản lý mạng, DrumFragments ghi mảnh trống. SceneManager tải scene tiếp theo; trạng thái dùng chung và bản lưu giúp chuyển dữ liệu giữa các màn.
- **Giao diện:** UI Toolkit cho Level1Hud; uGUI Canvas cho kho, menu và kết quả; DinhLangDisplay còn dùng OnGUI. Các file JourneyScreens, CampaignHud, StoryPanels và FieldInventoryCanvas cùng triển khai một lớp partial.
- **Tài nguyên:** Assets/_SacredDrum/02_Characters gom sprite, animation, prefab và script theo nhân vật; Assets/_SacredDrum/03_Levels/Level01_CanhDong/LevelDesign chứa dữ liệu LDtk, tile và prefab địa hình; Assets/Resources có tài nguyên tải theo tên khi chạy. Tham chiếu GUID và chuỗi đường dẫn là hai cơ chế khác nhau. Đổi chỗ file có thể làm hỏng đường dẫn dù GUID vẫn còn.
- **Công cụ:** Assets/_SacredDrum/10_Editor/Editor chứa công cụ dựng map, nhập asset và kiểm tra; Tools chứa tiện ích Python; Packages/manifest.json khai báo phụ thuộc; ProjectSettings chứa cấu hình Unity. TraCuuAssets là mục lục liên kết ngoài Unity, không tham gia gameplay.

## 4. Dữ liệu và thành tích

| Nơi lưu | Nội dung | Code |
| --- | --- | --- |
| Bộ nhớ của lượt chơi | Điểm, thời gian, chết, kết quả từng màn | [CampaignRun](../Assets/_SacredDrum/01_Core/Campaign/CampaignRun.cs) |
| campaign-v1.json | Map, mạng, mảnh trống, kho, checkpoint và lượt chơi | [CampaignSave](../Assets/_SacredDrum/01_Core/SaveSystem/CampaignSave.cs), một phần của lớp FieldInventory |
| hon-trong-top5.json | Top 5 trên máy | [CampaignBoard](../Assets/_SacredDrum/01_Core/Campaign/CampaignBoard.cs) |
| hon-trong-pending.json | Kết quả chờ gửi hoặc bị từ chối | [CloudScores](../Assets/_SacredDrum/09_Online/Leaderboard/CloudScores.cs) |
| Supabase PostgreSQL | Thành tích từng màn và tổng hành trình | [Migration SQL](../supabase/migrations/20261218000100_sacred_drum_results.sql) |

Ba tệp JSON nằm dưới Application.persistentDataPath. PlayerPrefs lưu một số định danh và dấu hoàn thành. [CloudSessionStore](../Assets/_SacredDrum/09_Online/Authentication/CloudSessionStore.cs) xử lý phiên qua kho bảo mật hệ điều hành. Bản lưu để chơi tiếp nằm trên máy; đồng bộ điểm không phải đồng bộ checkpoint.

CloudScores được khởi tạo trước scene đầu, dùng DontDestroyOnLoad và UnityWebRequest. Client đăng nhập ẩn danh hoặc làm mới phiên, gọi sd_submit để ghi và sd_board để đọc. Migration bật RLS, thu hồi quyền truy cập bảng trực tiếp, cấp quyền gọi hàm cho authenticated. Khóa chính (player_id, result_id, map_id) và ON CONFLICT DO NOTHING chống ghi trùng khi gửi lại. Điểm do máy người chơi tính, cơ chế này không xác minh toàn bộ diễn biến trận đấu.

## 5. Khi cần sửa hoặc trình bày

Tìm theo chức năng trong [mục lục local](../TraCuuAssets/index.html), sau đó mở file gốc. Khi sửa logic dùng chung, kiểm tra cả hai hệ máu, nhánh chơi mới và tiếp tục, chuyển màn, thử lại và mất mạng. Khi kiểm tra boss hiện dùng, đối chiếu tham chiếu trong scene và code tạo động; tên asset cũ trong thư mục không đủ để kết luận.
