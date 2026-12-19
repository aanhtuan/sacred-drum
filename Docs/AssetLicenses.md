# Level 1 — Asset research và giấy phép

**Cập nhật 08/11/2026:** Scene hoạt động đã chuyển sang bộ asset tải từ tác giả, không dùng atlas AI cũ để hiển thị. Xem [layout mê cung hiện tại](Level1_Maze_Redesign.md), [licensed rural art pass](Level1_Vietnam_Asset_Pass.md), [manifest nguồn](Verification/VietnamAssetPass/AssetSources.json) và `Assets/StreamingAssets/ThirdPartyArtCredits.txt`. Các phần dưới giữ lại lịch sử nguồn của scene archive; không mô tả toàn bộ trạng thái art hiện tại.

Kiểm tra ngày 07/11/2026. Tải trực tiếp từ Kenney, sử dụng nút công khai Continue without donating và endpoint download-link của website. Không đăng nhập, mua asset, vượt paywall hoặc chạy chương trình trong ZIP.

## So sánh ba bộ

| Pack / tác giả | Top-down và phong cách | Tile | Nội dung / import Unity | License | Quyết định |
| --- | --- | --- | --- | --- | --- |
| [Tiny Town — Kenney](https://kenney.nl/assets/tiny-town) | Overworld góc nhìn 3/4, mặt đất trên mặt phẳng XY; cùng pixel density với Tiny Farm | 16×16 | Cỏ, đường nối 3×3, cây, nhà, gỗ; packed PNG 192×176, slice thuận tiện | CC0 | **Bộ chính**, chỉ dùng thành phần trung tính; không dùng tháp thành, mái nhà kiểu châu Âu hoặc vũ khí |
| [Tiny Farm — Kenney](https://kenney.nl/assets/tiny-farm) | Nông trại, cùng nhóm Tiny, palette và góc nhìn tương thích | 16×16 | Cây trồng, đá, mái xanh; packed PNG 192×176 | CC0 | **Bộ phụ**, dùng cây trồng và mái placeholder; không dùng máy móc/nông trại hiện đại |
| [Tiny Dungeon — Kenney](https://kenney.nl/assets/tiny-dungeon) | Top-down RPG nhưng thiên về dungeon, sewer và đá tối | 16×16 | Có tường/đồ vật dungeon; PNG dễ slice | CC0 theo trang chính thức | Không tải/import: bối cảnh lệch cánh đồng và không cần bộ thứ ba |

Nhận xét về sự phù hợp là đánh giá thiết kế cho prototype, không phải chứng nhận tính chính xác văn hóa. Không bộ nào là tileset Việt cổ chuyên dụng.

## Các bộ thực sự sử dụng

### Tiny Town 1.1

- Tác giả/đơn vị phát hành: **Kenney**, https://kenney.nl.
- Nguồn: https://kenney.nl/assets/tiny-town.
- License gốc: [tiny-town-License.txt](Licenses/tiny-town-License.txt).
- License: [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/).
- Cho phép sao chép, chỉnh sửa, sử dụng trong game thương mại và phân phối source PNG trong GitHub công khai. Không bắt buộc attribution; dự án vẫn ghi nguồn tự nguyện. Không ngụ ý Kenney bảo trợ dự án.
- ZIP gốc: `/home/atuna/Documents/Game/AssetDownloads/Level1/Original/kenney_tiny-town.zip`.
- Kích thước: **182243 bytes**. SHA-256: `9768692dccff1d706408a5aedd6ca4f6cd1409506cbc84cb2f862919764be977`.
- File import: `Assets/_SacredDrum/03_Levels/Level01_CanhDong/Environment/Tilesets/Kenney_TinyTown.png` — bản sao nguyên byte của `Tilemap/tilemap_packed.png`.
- 45 Tile assets được chọn từ bộ này; không copy toàn bộ thư mục asset pack, preview, shortcut hoặc sample map.

### Tiny Farm 1.0

- Tác giả/đơn vị phát hành: **Kenney**.
- Nguồn: https://kenney.nl/assets/tiny-farm.
- License gốc: [tiny-farm-License.txt](Licenses/tiny-farm-License.txt).
- CC0 1.0 Universal; quyền sửa, dùng trong game và phân phối source công khai tương tự Tiny Town. Attribution không bắt buộc, vẫn ghi nguồn tự nguyện.
- ZIP gốc: `/home/atuna/Documents/Game/AssetDownloads/Level1/Original/kenney_tiny-farm.zip`.
- Kích thước: **191128 bytes**. SHA-256: `a06f75f312c27eff15a2288475612e6f6699411be7259d408323cd15a790decc`.
- File import: `Assets/_SacredDrum/03_Levels/Level01_CanhDong/Environment/Tilesets/Kenney_TinyFarm.png` — bản sao nguyên byte của `Tilemap/tilemap_packed.png`.
- 23 Tile assets được chọn, chỉ một phần xuất hiện trong map.

Hai ZIP: **373371 bytes**; sau giải nén tổng **282 file**. Archive gốc, bản giải nén và bản HTML nguồn nằm ngoài repository. Manifest kiểm chứng: [Downloads.json](Verification/Downloads.json). Nội dung chữ của license giữ nguyên; bản trong Docs chỉ chuẩn hóa newline và bỏ khoảng trắng cuối dòng. License nguyên byte vẫn còn trong bản giải nén gốc.

## Các thay đổi import

- Không sửa pixel của hai sheet nguồn.
- Mỗi sheet packed 192×176 được slice bằng Unity Sprite Editor Data Provider: 12 cột × 11 hàng, mỗi ô 16×16, margin 0, spacing 0. Không dùng khoảng cách 1 px của sheet `tilemap.png` chưa packed.
- Tạo 132 sprite mỗi sheet, 264 sprite tổng cộng; sheet có các ô trống. Chỉ tạo Tile assets cho phần đã chọn.
- Unity tạo mọi asset và `.meta`; không sửa YAML/meta thủ công.
- Sprite PPU 16, Point filtering, Uncompressed, mipmaps tắt, Full Rect.
- Nền ruộng dùng sprite đất Tiny Town với tint nâu trong Tilemap; cây trồng dùng sprite Tiny Farm. Màu tint không sửa source PNG.

## Placeholder được tạo riêng cho SacredDrum

12 PNG 16×16 được tạo bằng API Texture2D trong công cụ Editor `Level1AssetSetup.cs`: Water, BankWest, BankEast, Bridge, Fence, StoneFloor, OilLamp, Gate, BronzeFragment, Spawn, EnemySpawn, Boundary.

Đây là placeholder pixel đơn giản tạo trong dự án, không tải từ bên thứ ba hoặc dùng concept image làm tileset. Việc đưa chúng vào repository được thực hiện theo yêu cầu xây map và push của Project Owner. Không có hạn chế phân phối từ nguồn asset ngoài dự án.

Tổng import ở bản blockout đầu: **14 PNG**, gồm hai sheet nguồn và 12 placeholder; **80 Tile assets**, một Tile Palette prefab. Không có file lớn cần thêm pattern Git LFS; file lớn nhất là scene text khoảng 2,2 MiB. Không thay đổi chính sách LFS hiện có.

## Art cần thay thế trước bản hoàn thiện

- Cây trồng vàng chỉ đại diện **ruộng lúa**, sprite hiện tại không mô tả chính xác cây lúa Việt Nam.
- Mái xanh/nhà nhỏ là placeholder trung tính, cần thiết kế lại mái tranh Việt cổ.
- Hàng rào gỗ cần thay bằng hàng rào tre có art thống nhất.
- Đèn dầu, cổng, bệ đá và mảnh trống cần sprite riêng; icon mảnh trống chưa tái hiện hoa văn Đông Sơn khảo cứu.
- Không sử dụng nhận diện thương hiệu, logo Kenney hoặc asset trả phí.


## Cập nhật art theo ảnh tham chiếu của Project Owner

- Atlas: `Assets/_SacredDrum/03_Levels/Level01_CanhDong/Environment/ReferenceArt/CanhDong_ReferenceProps.png` — 1536×1024 RGBA, tám sprite có alpha trong suốt, tạo bằng **built-in image_gen** theo tham chiếu do người dùng gửi.
- Đây là art tạo mới cho SacredDrum, **không phải asset Kenney và không gán giấy phép CC0 của Kenney cho atlas này**. Không tải thêm pack bên thứ ba. Prompt và nguồn output lưu tại [ReferenceArtPrompt.md](ReferenceArtPrompt.md).
- File output gốc được giữ ngoài project; chỉ copy vào project rồi slice bằng Sprite Editor API, không chỉnh sửa pixel hoặc meta thủ công. Các rect trim padding trong từng ô atlas; PPU64, Point, Uncompressed, mipmaps tắt.
- `ReferenceTiles/` có 29 texture 16×16 và 29 Tile assets được tạo trong Unity bằng công cụ Editor của dự án, cùng pipeline procedural-native với placeholder trước. Nền/đường/nước không phải một ảnh concept ghép phẳng.
- Tổng texture được kiểm tra trong CanhDong hiện là **44 PNG**: 14 trước đó + 1 atlas mới + 29 terrain native. Tổng Tile assets: 109. Các nguồn cũ được giữ để dùng cho scene archive.
- Nhà tranh, tre, đèn, cờ và bệ trống nay có sprite theo hướng art tham chiếu; còn cần review tính chính xác văn hóa, tỷ lệ và pixel density trước bản hoàn thiện. Icon trống không phải bản phục dựng khảo cổ.

## Nền sân Đình Làng — Level 3

- [DinhLangCourtyard.png](../Assets/_SacredDrum/03_Levels/Level03_DinhLang/Environment/DinhLangCourtyard.png) là ảnh nền 1254 × 1254 được tạo mới bằng ImageGen tích hợp. Ảnh Project Owner gửi được dùng làm tham chiếu bố cục và mỹ thuật. Tệp đưa vào Unity là bản sao của đầu ra ImageGen.
- Sprite được import ở 38 PPU, Point, Full Rect, không nén và không dùng mipmap. Collider được đặt riêng trong scene theo mép sân và lối đá qua hồ.

<details>
<summary>Prompt tạo ảnh</summary>

Create a new original environment artwork for a playable Vietnamese 2D top-down action RPG, SacredDrum. Use the attached image solely as a reference for layout and visual mood. Make an original, professional, cohesive 32-bit pixel-art game map, exact flat top-down orthographic camera with traditionally front-facing building facades and readable roofs as in top-down SNES RPGs. Square edge-to-edge map, no frames, no legends, no cutaway, no characters, no monsters, no UI, no postprocessing, no type, no perspective grid. Sharp visible pixel clusters and hand-pixelled texture (art should read well when nearest-neighbor downscaled to 576 px), no smoothed painterly rendering. Setting is an ancient rural Vietnamese communal đình, An Mộc. Broad faded terracotta low-pitched tile roof with modest curved tips, dark wooden columns, shallow pale granite steps, symmetrical temple centered at the north. Cool blue hour with hints of warm temple lanterns, sage and olive greenery, deep cyan-blue moat water. The entire squared area is visible and flat to the edges. Precise composition by percentages measured from the top left: building footprint and roof fit inside x=25–75%, y=9–31%. Main combat floor is an unobstructed clean continuous rectangular court x=17–83%, y=34–82%, richly shaded but low-contrast beige-gray granite paving in subtle staggered squares. No vegetation, columns, stairs, deep shadows, water, pedestals, obstacles, decorative central medallion or overlays within this rectangle. Leave a broad central southern stone causeway from x=42–58%, y=80–100%, flush with the courtyard, leading down to the bottom edge. Left and right perimeter outside the court frame the building and contain side ponds with hand-built stone embankments amid moss, trees, reeds, boulders and softly glowing Vietnamese lanterns. At the bottom, water clearly separates the flanks of the courtyard from surrounding ground and ends well before the center causeway. Courtyard occupies at least half the visible composition, large uninterrupted space specifically for boss dodge readability. Polished RPG environment with natural edges, carefully controlled palette, legible waterline, roof trim, organically placed handcrafted greenery, and visual depth around the border. Keep the recognizable simple composition of the reference but make it freely original. Render only the finished background game asset, no margin.

</details>

## Thủy Ảnh — Level 3

- [ThuyAnhPoses.png](../Assets/_SacredDrum/02_Characters/Enemies/ThuyAnh/Sprites/ThuyAnhPoses.png) chứa sáu tư thế trên atlas RGBA 1536 × 1024. [ThuyAnhWaterImpact.png](../Assets/_SacredDrum/02_Characters/Enemies/ThuyAnh/Sprites/ThuyAnhWaterImpact.png) là sprite cột nước RGBA 1199 × 1312.
- Cả hai ảnh được tạo bằng ImageGen tích hợp từ mẫu nhân vật do Project Owner cung cấp. Tệp PNG nguồn được sao chép nguyên byte. Unity slice các khung và căn pivot theo chân xoáy nước. Import dùng Point, alpha, texture không nén và không dùng mipmap.
- Vòng đỏ và dải báo sóng tiếp tục cho biết vùng nguy hiểm. Tư thế và cột nước minh họa sự kiện của trận hiện tại.

| Mốc | Hình ảnh | Kết thúc |
| --- | --- | --- |
| Lúc báo đòn | Thủy Ảnh thu tay và dâng thân nước. Vòng đỏ hoặc dải xanh xác định vùng cần né. | Chuyển tư thế đúng lúc tung đòn. |
| Khi đập đất | Tư thế đập xuống và một cột nước tại tâm vòng đỏ. | Cột nước dâng rồi tắt trong 0,34 giây. |
| Khi tung sóng | Tay quét thành sóng. Đợt nước di chuyển theo dải cảnh báo. | Boss trở lại dáng đứng sau 0,45 giây. |
| Khi lộ điểm yếu | Thân nước hạ thấp và mảnh trống sáng hiện trên ngực. | Ẩn mảnh trống khi cửa sổ kết thúc hoặc sau khi bị đánh trúng. |
| Sau cú đánh cuối | Thân boss tan thành vòng nước, vòng loang ra rồi mờ dần. | Sau 0,75 giây, sân mở và hai mảnh trống xuất hiện. |

<details>
<summary>Prompt tạo atlas Thủy Ảnh</summary>

Create a production pixel-art sprite atlas for THỦY ẢNH, the final boss in our original Vietnamese top-down action game SacredDrum. The attached image is the project owner's character reference: match the core silhouette and character identity, a tall humanoid water spirit with a stern eerie face, briefly glowing pale gold eyes, crest made of fluid pointed fins, two powerful arms curved into breaking waves, dark indigo torso tapering into a vortex and a pale-cyan foam pool around the base. Torso and head clearly readable; distinctly a water humanoid, not a slime, mechanical armor, a mermaid, or a generic blue monster. Retain the original water spirit form, same face and blue palette across all six poses. Three-quarter front-facing overhead RPG view (show front torso and entire swirl base). Intentional chunky retro pixels matching an artisanal Vietnamese stone courtyard game: hard pixel clusters, navy definition, medium cerulean volumes, cold cyan rims and restrained pale foam. No smooth vector, painting blur, terrain, shadows detached from subjects, text, numbers, labels, grid lines, frame, UI, extra monsters, or backgrounds. True transparent RGBA negative space. EXACT SIX sprites, separate rectangles in an exact regular THREE columns by TWO rows, landscape 3:2 canvas, every subject fully contained in its own cell with at least 9% transparent gutter on all sides. Center the standing body around the horizontal middle of each cell. Align the bottom of the foamy pool across each row at approximately 83% of the cell height and keep the same character scale. Top row left to right: (1) full definitive standing pose, shoulders square, crest and two curled wave arms lifted to each side (2) same boss crouched and gathering water, arms drawn upward and in, readable anticipation silhouette (3) same boss forcefully slams water down into its own pool, low forward silhouette with arms stretched to the ground and foamy splash at base. Bottom row left to right: (4) same boss rounds one arm into a horizontal sweeping crest of water, torso still centered, pumping a water wave forward (5) same boss visibly exhausted, shoulders droop and water level sinks, face still visible above parted water torso, leave chest dark and clear for a separate gameplay sprite (6) boss completely dissolved, only a low, wide, elliptical blue water ripple pool with concentric foam, at the same bottom baseline, transparent space above. No bronze object rendered into the boss art. Carefully craft the individual character poses as a coherent sprite sequence. Return the bare atlas only.

</details>

<details>
<summary>Prompt tạo cột nước</summary>

One original isolated water-impact VFX sprite for SacredDrum, a Vietnamese top-down pixel-art RPG. Use the small vertical water geyser ("Tụ động" pool marker) from the reference only for direction. Draw a slender upright transparent cyan water column rising from a flat elliptical foamy blue splash ring, camera from above with the front of the column visible. Crisp intentional pixel clusters, blue and cyan matching a navy humanoid water spirit, a few suspended droplets, moderate saturation. A narrow tip, strong sunny off-white cyan accents and navy contours, grounded clear ellipse base. One centered object only on true transparent RGBA, empty transparent space at least 12% around all edges. No background, no illustration panel, no labels, no creatures, no rocks, no second effect, no radial light spill, no ground, no gradients or glow halo. Game-ready impact frame matching the pixel sprites of a retro top-down RPG.

</details>

## Cò Trắng, Ma Nước và vật phẩm theo bảng tham chiếu

- [CampaignSupportSprites.png](../Assets/_SacredDrum/01_Core/Campaign/Art/CampaignSupportSprites.png) là atlas RGBA 1774 × 887 tạo bằng ImageGen tích hợp dựa trên bảng mỹ thuật Project Owner gửi. Tệp PNG trong repo là bản sao của đầu ra.
- Unity slice tám sprite gồm ba khung bay Cò Trắng, Ma Nước đứng và báo đòn, đèn dầu tắt và sáng, cùng mảnh trống. Pivot của hai tư thế Ma Nước được căn theo chân. Import dùng Point và giữ alpha.

<details>
<summary>Prompt tạo atlas</summary>

Create a single production game sprite atlas for our original top-down Vietnamese folk RPG SacredDrum, using the attached project art reference only for visual direction. Exact eight isolated sprite cells in an even regular grid of four columns and two rows, landscape. Transparent RGBA background everywhere outside each sprite, no gradients or glow halo spilling into the transparent space, no grid, no labels, no type, no card, no decorative background, no ground tiles, no sample UI. Keep every individual sprite clear of its cell edges with at least 12 percent padding. Clear deliberate warm SNES-era pixel clusters, hard contours, same visual scale and front-three-quarter RPG view as the reference sheet, carefully restricted palette. Top row left to right: 1 white Vietnamese stork flying facing right with wings raised; 2 the same white stork facing right, wings stretched horizontally; 3 the same white stork facing right with wings lowered; 4 small blue water-sprite enemy from the reference, a rounded humanoid water droplet with big expressive eyes, tiny hands and feet, cyan highlights on navy outlines. Keep all three stork bodies fully consistent with the neck, orange bill and feet and with bodies centered at the same height. Bottom row left to right: 1 same blue water-sprite enemy in a distinct attack wind-up pose, raising one hand shaped like a small water crest and opening its mouth, keep the same character and same world scale; 2 short antique brass Vietnamese oil lantern, dull and unlit; 3 the very same antique brass lantern with a warm yellow flame visibly lit inside the glass and amber highlights, with zero external ambient glow; 4 broken curved red-brown bronze Đông Sơn drum fragment, with chipped gilded edge, simple incised circular pattern, fully isolated. These are editable game assets, with generous fully transparent gaps. Return only the 4 by 2 atlas.

</details>

## Ma Nước theo mẫu nhân vật

- [WaterSpiritPoses.png](../Assets/_SacredDrum/02_Characters/Enemies/WaterSpirit/Sprites/WaterSpiritPoses.png) là atlas RGBA 1536 × 1024 tạo bằng ImageGen tích hợp dựa trên dải tham chiếu Ma Nước của Project Owner.
- Unity slice năm tư thế cùng một sprite đạn nước. Pivot của các tư thế được căn theo chân. Import dùng Point, giữ alpha và tắt mipmap.

## Giếng Làng và lòng sông khi rút nước

- [WellAndRiverbed.png](../Assets/_SacredDrum/03_Levels/Level02_GiengLang/Environment/WellAndRiverbed.png) dùng phần giếng nguyên khối từ `Assets/_SacredDrum/03_Levels/Level02_GiengLang/Environment/Level2.png`. Lòng sông dùng đất và màu bùn dựa trên chính atlas đó. Tile bờ giữ phần cỏ, bờ đá và chỉ thay phần nước bằng bùn ẩm.
- [RiverbedTiles.asset](../Assets/_SacredDrum/03_Levels/Level02_GiengLang/Environment/RiverbedTiles.asset) lưu các tile có thể vẽ lại trong Unity. Lớp nền đất nằm dưới lớp nước và được lộ dần theo dòng rút. Các sprite nước, bẫy và tài nguyên gốc giữ GUID.
- [GiengLangGrass.png](../Assets/_SacredDrum/03_Levels/Level02_GiengLang/Environment/GiengLangGrass.png) ghép họa tiết từ `CanhDong/ReferenceTiles/Grass.png` theo lối đi Giếng Làng. Mép cỏ được làm tròn trên nền trong suốt và import Point để giữ nét pixel.
- [WellPedestals.png](../Assets/_SacredDrum/03_Levels/Level02_GiengLang/Environment/WellPedestals.png) cắt ba bệ đá Xoáy Nước, Hoa Sen và Trống Đồng từ atlas gốc `Assets/_SacredDrum/03_Levels/Level02_GiengLang/Environment/Level2.png`.

## Hai cánh sân Đình Làng

- [CourtyardTerrain.png](../Assets/_SacredDrum/03_Levels/Level03_DinhLang/Environment/CourtyardTerrain.png) lấy họa tiết đá, cây và nước từ `DinhLangCourtyard.png`. Mặt cầu gỗ và bụi cây lấy từ `Assets/_SacredDrum/03_Levels/Level02_GiengLang/Environment/Level2.png`. Tilemap sử dụng các sprite đã cắt từ atlas này.
- Bẫy nước Giếng Làng dùng lại `SlamCue.png` cho vòng cảnh báo và `ThuyAnhWaterImpact.png` cho cột nước lúc ra đòn.

## Atlas hiệu ứng thử thách ba màn

- [DifficultyEffects.png](../Assets/_SacredDrum/01_Core/Campaign/Art/DifficultyEffects.png) là atlas RGBA 1536 × 1024 được tạo bằng ImageGen tích hợp cho SacredDrum. Unity cắt sprite lửa rồng, nền than, cửa gỗ, bọt chỉ hướng, vũng nước, đĩa đồng và viên đá. Import dùng Point và giữ alpha.
- Hiệu ứng kích hoạt đĩa đồng và cửa tắt dùng lại `SFX_StoneRune_Activate.mp3`. Cột nước phun dùng lại `ThuyAnhWaterImpact.png`. Sóng quét của boss dùng lại `WaterWave.png`.

<details>
<summary>Prompt tạo atlas</summary>

Create ONE game-ready RGBA sprite atlas for an original top-down Vietnamese folklore SNES pixel-art game (SacredDrum), with exact 3 columns x 2 rows of 6 isolated 2D VFX/small props, centered within each equal cell, at least 15% transparent padding per cell. Actual transparent empty background everywhere, no text, no grid, no frames, no scene, no floor outside each effect. High contrast intentional crisp indie pixel clusters, no gradient or blurring. Top left: long horizontal dragon-breath fire stream traveling from left narrow source to right widening torn tongues of layered dark red, copper orange and off-white gold, strongly directional. Top middle: elongated horizontal glowing cracked charcoal track, black charred shards outlined in dark red, a few ember chips that read like a channel from left to right and with completely transparent areas. Top right: small dark lacquered wooden slat barricade with bronze end clasps, viewed top down, silhouette with two posts, not a fence tile connected to edge. Bottom left: long horizontal fast cyan river current made of layered flattened foam chevrons and water stream streaks all visibly pointing right, dark teal edges and white splash tips, 3 clear repetitions, mostly transparent between streaks. Bottom middle: broad flat irregular top-down dark blue puddle, lobed outline, integrated ripples with broken rings, translucent navy center, turquoise-white broken foam rim, no shadow beyond shape, recognizable spill, not a generic circle. Bottom right: squat ancient Vietnamese carved bronze pressure plate on flat sandstone with a distinctive incised spiral and small loose charcoal stones, muted aged copper, moss green accents, no glowing fake gem. Every item has centered pivot and occupies its own cell, separated by transparent gutters. Use no modern material, glyph or signage.

</details>

<details>
<summary>Prompt tạo atlas Ma Nước</summary>

Production 2D pixel-art atlas for Ma Nước, a small hostile water elemental in SacredDrum. Use the attached supplied character strip as the DESIRED CHARACTER DESIGN. Match the older design silhouette closely: small upright humanoid spirit made of swirling water, with a pointed crest, squarish chest, distinct little legs and arms like wave curls, two small ominous dark eyes. Lean agile body, spirit expression. Avoid a giant round droplet head, cute mascot smile, human skin, armor, pastel gradients or big round eyes. Pale water blue and medium cerulean with navy contour, pale-cyan splash clusters, deliberate sharp SNES RPG pixels. True clean transparent RGBA behind all sprites, no alpha halo. Exact THREE equal columns and TWO equal rows, fully separated with 10 percent transparent margins, same size and consistent ground line. Top row from left: standing upright in three-quarter front view matching reference; moving right with torso leaning, little legs stepping and two water ribbons curling around the hips; firing to the right with extended arm and a short attached blue jet, facing right. Bottom row from left: taking a hit and collapsing low with a single wave shoulder and splash; dead and dissolved into a long flat blue puddle with a small splash, no body; a single isolated horizontal compact blue water projectile pointing right like a water comet with a thin foam tail. No type, text, numbers, row lines, styleboard, extra props or foreground. Strong silhouette and consistent cool blue water palette, no smile, no cartoon oversized round toddler head. Return the actual atlas only.

</details>

## Bẫy ngang lối và đường cỏ Giếng Làng

- [CorridorTrapSprites.png](../Assets/_SacredDrum/01_Core/Campaign/Art/CorridorTrapSprites.png) là atlas RGBA được tạo bằng ImageGen tích hợp cho SacredDrum. Unity cắt bốn sprite gồm hố sập, hàng gai bật lên, phiến đá thu gai và bụi tre. Import dùng Point và giữ alpha.
- [WellPathTiles.asset](../Assets/_SacredDrum/03_Levels/Level02_GiengLang/Environment/WellPathTiles.asset) dùng lại sprite cỏ từ `Assets/_SacredDrum/03_Levels/Level02_GiengLang/Environment/Level2.png`. Hàng cây đánh dấu mép đường; Tilemap va chạm bảo vệ vùng ngoài đường. Bẫy nước dùng lại cột nước Thủy Ảnh và các ngầm cạn dùng lại bọt nước trong atlas hiệu ứng thử thách.
- Prompt ImageGen: “One RGBA sprite atlas for SacredDrum, top-down Vietnamese folklore pixel art game in late SNES visual style. Exact 2x2 equal grid of FOUR isolated sprites with 15% transparent padding in every cell, completely transparent background, no text, boxes, border or icons. Top left: a single rectangular overhead earthen trapdoor hole from a top-down RPG, black deep interior, dark umber layered soil edges, jagged broken wooden slats and moss, unmistakably a pit. Top right: one compact row of three pointed steel pressure trap spikes fully raised from a square bronze and grey stone floor mechanism, bright silver tips, clear silhouette. Bottom left: same square bronze and grey floor pressure mechanism with spikes completely retracted, narrow dark metal slots matching above, no spikes protruding. Bottom right: small tuft of dense tropical ornamental bamboo and ferns growing over dark moss and small scattered stone rubble, isometric top-down RPG view, rich forest green, compact opaque foliage with clear pixel silhouette. Hard-edged readable pixel clusters, no atmospheric lighting, no outer shadow glow, each sprite stands alone at game camera scale.”

## Chuột Tro — boss Map 1

- Project Owner cung cấp và cho phép dùng bộ GIF Chuột Tro trong SacredDrum. Bộ đang dùng là 11 GIF trong `SacredDrum_Rat_Boss_Transparent_GIFs(2).zip` do Project Owner gửi để thay bộ cũ.
- [AshRat](../Assets/_SacredDrum/02_Characters/Bosses/AshRat/Sprites/) chứa các dải PNG lấy trực tiếp từ GIF trong suốt bằng [script đóng gói](../Tools/import_ash_rat_transparent_gifs.py). Script giữ RGBA và độ phân giải từng khung, không sửa alpha, không đổi kích thước ảnh nguồn.
- `FieldRat.png` là bộ sprite chuột nhỏ vẽ riêng cho SacredDrum bằng [script vẽ pixel](../Tools/draw_field_rat_sprites.py), không lấy khung từ GIF của boss.
- [AshRatStride.png](../Assets/Resources/FieldArt/AshRatStride.png) gồm 16 khung di chuyển tạo từ hình Chuột Tro trong `Idle.png`, chỉnh riêng chân, thân và đuôi cho SacredDrum.
- Biểu tượng `Loot.png`, nền đá và cụm đá trong hang được vẽ cho SacredDrum; chìa trên lưng dùng lại `BronzeKey.png` của Map 1.

## Atlas vật phẩm Map 1

- Nguồn: ảnh `Vietnamese dark fantasy inventory sprite atlas.png` do Project Owner cung cấp và chỉ định dùng cho giao diện SacredDrum.
- Bản trong dự án: `Assets/Resources/FieldItems/InventoryIcons.png` giữ nguyên PNG nguồn. Unity cắt riêng 10 icon từ hai hàng qua menu **SacredDrum → LDtk Level 1 → Slice inventory icons**; không thay đổi pixel gốc.

## Trang bị Minh — cả ba màn

- Project Owner cung cấp `SacredDrum_Equipment_Complete_34.zip` cho SacredDrum. [Equipment.png](../Assets/Resources/FieldItems/Equipment.png) ghép 34 biểu tượng 64 px, gồm cả Gậy Gỗ mặc định. Giá và chỉ số lấy từ bảng CSV đi kèm.
- Các lớp trang bị Minh dùng ảnh độ phân giải cao của bộ này. MinhUnarmed giữ khung và độ phân giải của 72 tư thế MinhChibi gốc, xử lý vùng gậy để thay vũ khí. Không thay đổi bản nguồn.
