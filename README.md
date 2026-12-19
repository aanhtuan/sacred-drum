# Guardian of the Sacred Drum — Người Giữ Hồn Trống

**SacredDrum: Hành Trình An Mộc** là game hành động phiêu lưu 2D góc nhìn từ trên xuống, với đồ họa pixel art lấy cảm hứng từ làng quê Việt và trống đồng Đông Sơn. Bạn vào vai Minh, tìm hai mảnh trống, khôi phục cầu An Mộc và đối đầu với Quỷ Trống Đồng tại Đình Làng.

| Màn chơi | Hành trình |
| --- | --- |
| **I · Cánh Đồng** | Tìm Chuột Tro, lấy chìa mở cổng và thu mảnh trống đầu tiên. |
| **II · Giếng Làng** | Tìm ba ấn, đặt vào đúng bệ để rút nước và mở đường tới Cua Đá. |
| **III · Đình Làng** | Khôi phục cầu An Mộc, vượt bẫy và lính canh để mở trận Quỷ Trống Đồng. |

Menu **Hồn Trống** cho phép bắt đầu hoặc tiếp tục hành trình, xem hướng dẫn và mở bảng xếp hạng. Hệ thống Mệnh Hồn bắt đầu với 3 mạng, tích mảnh để nhận thêm mạng; đèn checkpoint lưu tiến trình và hồi máu. Thành tích có bảng trên máy và bảng online qua Supabase.

## Hình ảnh trong game

Ảnh chụp từ Game View của Unity ở độ phân giải 1920 × 1080.

![Đình Làng An Mộc với HUD Mệnh Hồn](Docs/Screenshots/Showcase/dinh-lang.png)

| I · Cánh Đồng | II · Giếng Làng |
| --- | --- |
| ![Minh ở Cánh Đồng](Docs/Screenshots/Showcase/canh-dong.png) | ![Minh ở Giếng Làng và HUD ba ấn](Docs/Screenshots/Showcase/gieng-lang.png) |

| Canvas hướng dẫn | Canvas túi đồ |
| --- | --- |
| ![Các phím điều khiển trong menu Hướng dẫn](Docs/Screenshots/Showcase/huong-dan.png) | ![Túi đồ và thông tin trang bị](Docs/Screenshots/Showcase/tui-do.png) |

![Canvas tổng kết và bảng xếp hạng](Docs/Screenshots/Showcase/tong-ket.png)

*Màn tổng kết được mở trực tiếp trong Unity để minh họa bố cục.*

## Chạy trong Unity

1. Cài Unity **6000.5.10f1** qua Unity Hub và cài Git LFS.
2. Tải repository và các tài nguyên LFS:

   ```sh
   git clone https://github.com/aanhtuan/sacred-drum.git
   cd sacred-drum
   git lfs pull
   ```

3. Mở thư mục dự án bằng Unity Hub, chờ import xong rồi mở scene `Assets/_SacredDrum/03_Levels/Level01_CanhDong/Scenes/Level1_CanhDongBiLangQuen.unity`.
4. Bấm **Play**, chọn **Bắt đầu** và nhập tên. Xem mục **Hướng dẫn** ở menu để tra phím.

| Thao tác | Phím |
| --- | --- |
| Di chuyển | WASD hoặc phím mũi tên |
| Đánh | J hoặc chuột trái |
| Nhảy / lướt / ném đá | Space / K / Q |
| Tương tác | E |
| Túi đồ / cửa hàng | I hoặc Tab / B |

Dự án dùng C#, Unity 2D và URP **17.6.0**. Nền tảng đích là Windows x64; cần cài Windows Build Support trước khi build.

- [Luật chơi và cách tính điểm](Docs/Gameplay/LuatChoi-DeXuat.md)
- [Cấu hình bảng xếp hạng Supabase](supabase/README.md)
- [Nguồn tài nguyên và giấy phép](Docs/AssetLicenses.md)
- [Báo cáo thiết lập Sprint 0](docs/SPRINT_0_REPORT.md)

## Tra cứu dự án

[Xem kiến trúc và luồng chuyển màn](Docs/Architecture.md) · [Mở thư mục game](Assets/_SacredDrum) · [Cấu trúc](#cấu-trúc)

Chạy `python3 Tools/asset_index.py` từ thư mục dự án trên Linux sau khi thêm, đổi tên hoặc di chuyển file. Mở [trang tra cứu](TraCuuAssets/index.html) hoặc duyệt các thư mục trong `TraCuuAssets/`. Đây là liên kết đến bản gốc: sửa nội dung qua liên kết cũng sửa file gốc. Di chuyển và đổi tên asset trong Unity để giữ đúng `.meta`.

Nhấn `/` để tìm, `Esc` để xóa bộ lọc. Thử `Minh đánh gậy`, `boss map 2 code`, `kho do`, `bang xep hang`. Chọn nhóm và loại file để thu hẹp kết quả. Trong Unity, tìm theo tên file ở cửa sổ Project.

Mục lục gồm tài nguyên game, script, tài liệu, công cụ Editor và Python, README và migration Supabase, cùng manifest package, phiên bản Unity và danh sách scene build. Không lập chỉ mục thư viện plugin, cấu hình kết nối, cache hay metadata. Các nhãn tìm kiếm theo chức năng là gợi ý, không xác nhận asset đang chạy trong scene.

## Cấu trúc

```text
Assets/
  _SacredDrum/
    01_Core/         Camera, Campaign, GameFlow, SaveSystem
    02_Characters/   Player/Minh, Enemies, Bosses, NPCs
    03_Levels/       Level01_CanhDong, Level02_GiengLang, Level03_DinhLang, Ending
    04_Systems/      Combat, Inventory, Equipment, Puzzle, Checkpoint, Hazards, Skills, Interactions
    05_UI/           HUD và màn hình giao diện
    06_Audio/        Music, SFX
    07_VFX/          Hiệu ứng
    08_Shared/       Tài nguyên dùng chung
    09_Online/       Authentication, Leaderboard
    10_Editor/Editor/ Công cụ Unity, dựng map và kiểm tra
  Resources/         Tài nguyên nạp theo tên
  StreamingAssets/   Dữ liệu đóng gói nguyên bản
  Settings/          Cấu hình Unity
  Plugins/           Thư viện bên ngoài
```

Giữ file và .meta cùng nhau. Mỗi màn có thư mục Scenes riêng. Dùng tên nhân vật để tìm script, prefab, sprite và animation. Một số hình trang bị, vật phẩm và nhạc được nạp từ Resources theo tên, có thể tìm qua mục lục. Các đường dẫn prototype trong báo cáo lịch sử có thể chỉ tồn tại ở phiên bản cũ.

<details>
<summary>Lịch sử prototype và Sprint 0</summary>

Các ghi chú dưới đây mô tả các mốc phát triển trước chiến dịch An Mộc. Dùng mục **Chạy trong Unity** ở trên để mở bản hiện tại.

### Prototype LDtk

Bản thử nghiệm map và nhân vật được lưu trên branch `codex/minh-farmer-preview`.

```sh
git clone --branch codex/minh-farmer-preview https://github.com/aanhtuan/sacred-drum.git
cd sacred-drum
git lfs pull
```

Mở bằng Unity **6000.5.10f1**, chờ Package Manager và import hoàn tất, sau đó mở
`Assets/_SacredDrum/03_Levels/Level01_CanhDong/Scenes/Level1_CanhDongBiLangQuen.unity` và bấm Play. LDtkToUnity **6.12.4**
và OpenUPM đã có trong cấu hình Packages; không cần cài LDtk để chạy scene.

- Map nguồn: `Assets/_SacredDrum/03_Levels/Level01_CanhDong/LevelDesign/LDtkPrototype/Prototype_LDtk_Import.ldtk`.
- [Minh](Assets/_SacredDrum/02_Characters/Player/Minh) và [người rơm](Assets/_SacredDrum/02_Characters/Enemies/Scarecrow): prefab, sprite và animation.
- WASD: di chuyển; J hoặc chuột trái: animation đánh gậy; Space: animation nhảy; giữ C: cúi người.
- Người rơm hiện có animation minh họa, chưa có AI hoặc sát thương.
- Chỉnh map bằng LDtk 1.5.3 rồi lưu để Unity reimport; tileset dùng đường dẫn tương đối trong repository.

Xem [Minh hiện tại](Docs/Minh_Readability.md), [người rơm](Docs/Scarecrow_Straw_Integration.md),
[vật trang trí hiện tại](Docs/Sparse_Vegetation_Prototype.md). Các báo cáo cũ là lịch sử kiểm chứng.

### Level 1 map prototype

Bản layout hiện hành đã thu hẹp đường, tạo ruộng và sông có đường viền cong, gom cụm cảnh vật, chuyển spawn tới chòi và bố trí lại ba đèn. Xem [báo cáo refinement cùng ảnh trước/sau](Docs/Level1_Refinement_Report.md).

Scene `Assets/Scenes/Level1_CanhDong.unity`: map top-down 88×56 tile theo ảnh tham chiếu Level 1, đường uốn qua ruộng vàng, nhà tranh, tre, cây tán lớn, suối/cầu và bệ trống; có collision cùng marker cho ba đèn/cổng/mảnh trống. Terrain 16×16, prop atlas PPU64. Bản blockout giữ trong `Assets/Scenes/Archive/Level1_CanhDong_Blockout.unity`. Xem [thiết kế và kiểm chứng](Docs/Level1_Map_Design.md), [nguồn asset và giấy phép](Docs/AssetLicenses.md). Chưa có Player Controller hoặc gameplay thắp đèn/mở cổng.

### Thiết lập nền tảng Sprint 0

Đã thiết lập cấu trúc, Git/Git LFS, GitHub và kiểm thử Unity MCP thực tế. Chưa triển khai gameplay. Xem [báo cáo kiểm chứng](docs/SPRINT_0_REPORT.md).

- Unity Editor: **6000.5.10f1** (revision `3bd4f66ad299`).
- URP **17.6.0**, renderer thực tế: `Renderer2D`.
- Force Text, Visible Meta Files, Editor Mode 2D đã được bật sẵn.
- Scene chuẩn bị: `Assets/Scenes/Prototype_Player.unity`.
- Scene gốc `Assets/Scenes/SampleScene.unity` và scene template được bảo toàn.
- Prototype chỉ có Main Camera (Orthographic, Base) và Global Light 2D (Global, intensity 1).
- Windows Build Support **chưa được cài**; chưa build hay chạy bản Windows.

### Roadmap

- Sprint 0: môi trường, cấu trúc, GitHub, MCP, scene trống và tài liệu.
- **Sprint 1: Player Controller**, chỉ bắt đầu khi Project Owner giao việc.
- Các Sprint sau: animation, combat, skills, interactions, enemies, UI và level; thứ tự chi tiết do Project Owner phê duyệt.

### Package inventory tại Sprint 0

Danh sách khai báo trực tiếp; dependency bắc cầu và revision Git nằm trong `Packages/packages-lock.json`.

| Package | Version / source |
| --- | --- |
| `com.coplaydev.unity-mcp` | `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity` |
| `com.unity.2d.animation` | `15.1.0` |
| `com.unity.2d.aseprite` | `5.0.3` |
| `com.unity.2d.psdimporter` | `14.0.3` |
| `com.unity.2d.sprite` | `1.0.0` |
| `com.unity.2d.spriteshape` | `15.0.3` |
| `com.unity.2d.tilemap` | `1.0.0` |
| `com.unity.2d.tilemap.extras` | `8.0.3` |
| `com.unity.2d.tooling` | `3.0.1` |
| `com.unity.ai.assistant` | `2.21.0-pre.2` |
| `com.unity.ai.inference` | `2.6.1` |
| `com.unity.collab-proxy` | `2.13.6` |
| `com.unity.ide.rider` | `3.0.38` |
| `com.unity.ide.visualstudio` | `2.0.26` |
| `com.unity.inputsystem` | `1.20.0` |
| `com.unity.multiplayer.center` | `1.0.1` |
| `com.unity.pipeline` | `0.10.0-exp.1` |
| `com.unity.render-pipelines.universal` | `17.6.0` |
| `com.unity.test-framework` | `1.7.0` |
| `com.unity.timeline` | `1.8.13` |
| `com.unity.ugui` | `2.5.0` |
| `com.unity.visualscripting` | `1.9.12` |
| `com.unity.modules.accessibility` | `1.0.0` |
| `com.unity.modules.adaptiveperformance` | `1.0.0` |
| `com.unity.modules.ai` | `1.0.0` |
| `com.unity.modules.androidjni` | `1.0.0` |
| `com.unity.modules.animation` | `1.0.0` |
| `com.unity.modules.assetbundle` | `1.0.0` |
| `com.unity.modules.audio` | `1.0.0` |
| `com.unity.modules.cloth` | `1.0.0` |
| `com.unity.modules.director` | `1.0.0` |
| `com.unity.modules.imageconversion` | `1.0.0` |
| `com.unity.modules.imgui` | `1.0.0` |
| `com.unity.modules.jsonserialize` | `1.0.0` |
| `com.unity.modules.particlesystem` | `1.0.0` |
| `com.unity.modules.physics` | `1.0.0` |
| `com.unity.modules.physics2d` | `1.0.0` |
| `com.unity.modules.physicscore2d` | `1.0.0` |
| `com.unity.modules.screencapture` | `1.0.0` |
| `com.unity.modules.terrain` | `1.0.0` |
| `com.unity.modules.terrainphysics` | `1.0.0` |
| `com.unity.modules.tilemap` | `1.0.0` |
| `com.unity.modules.ui` | `1.0.0` |
| `com.unity.modules.uielements` | `1.0.0` |
| `com.unity.modules.umbra` | `1.0.0` |
| `com.unity.modules.unityanalytics` | `1.0.0` |
| `com.unity.modules.unitywebrequest` | `1.0.0` |
| `com.unity.modules.unitywebrequestassetbundle` | `1.0.0` |
| `com.unity.modules.unitywebrequestaudio` | `1.0.0` |
| `com.unity.modules.unitywebrequesttexture` | `1.0.0` |
| `com.unity.modules.unitywebrequestwww` | `1.0.0` |
| `com.unity.modules.vectorgraphics` | `1.0.0` |
| `com.unity.modules.vehicles` | `1.0.0` |
| `com.unity.modules.video` | `1.0.0` |
| `com.unity.modules.wind` | `1.0.0` |
| `com.unity.modules.xr` | `1.0.0` |

</details>
