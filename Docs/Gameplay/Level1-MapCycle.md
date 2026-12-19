> **Lịch sử kiểm chứng:** nội dung dưới đây mô tả bản trước ngày 2026-12-03. Luật ba mạng và các kết quả cũ không áp dụng cho bản thử hiện tại. Xem [SkillUpgrade-Validation.md](SkillUpgrade-Validation.md) cho luật thử lại không giới hạn và kết quả mới. Các fixture cũ về ba mạng/Game Over không phải bài kiểm chứng cho bản mới.

# Level 1: cửa lửa và map chuyển động

Scene: `Assets/Scenes/Prototype_LDtk_Import.unity`.
Nguồn duy nhất: `Assets/_SacredDrum/03_Levels/Level01_CanhDong/LevelDesign/LDtkPrototype/Prototype_LDtk_Import.ldtk`.

## Cách chơi

- Ba cửa quan trọng có vòi đá phun lửa ngang hành lang 3 ô. Nghỉ 3 giây → cảnh báo 1 giây → phun 2.5 giây. Vệt cảnh báo và vòi nóng lên báo trước vùng nguy hiểm. Trong lúc phun, lửa gây 1 sát thương và có collider chắn đường; chờ tắt rồi vượt qua.
- Mỗi 90 giây map đổi giữa hai bố cục A/B. HUD đếm ngược; 5 giây cuối hiện cảnh báo và đánh dấu các ô sắp đóng. Tường và đường đất chuyển mờ đồng bộ trong 0.6 giây, tạm ngưng di chuyển và sát thương từ các bẫy của bố cục cũ.
- Nếu người chơi còn chạm ô sắp đóng, map chờ và nhắc bước ra. Quái được dẫn sang ô dùng chung an toàn trước khi đổi; collider, đường đất, cây, bụi trốn và bẫy đổi cùng bố cục. Quái nhận tuyến tuần tra mới và tìm đường theo collider mới, tránh vùng lửa đang phun.
- Phòng tím trên phải, đèn nghỉ và mục tiêu được giữ. Cả hai bố cục đều nối được điểm xuất phát tới các mục tiêu. Đây là hai bố cục được thiết kế trước, luân phiên, không sinh mê cung ngẫu nhiên.

## Dữ liệu và code

- A: `ThornWalls`, `Dirt_Path`, `Collision`, `DeadTrees`.
- B: `ShiftWalls`, `ShiftPaths`, `ShiftCollision`, `ShiftTrees`.
- Custom fields cấp level: `shiftPeriod`, `shiftWarning`, `fireActive`, `fireRest`, `fireWarning` (đơn vị giây).
- Entity `LayoutItem`: `kind`, `layout` (0=A, 1=B), `linkedSwitchId`, `length`, `facing`, `triggerRadius`. Mỗi bố cục có 3 cửa lửa, 1 gai, 1 cưa và 3 bụi trốn.
- Scarecrow: `patrolA`, `patrolB` là danh sách điểm LDtk. 5 quái phân bố theo các khu.
- `LDtkLayoutSetup`: đọc LDtk và dựng các component trong Editor. Sau khi sửa dữ liệu LDtk, đợi import rồi chạy **SacredDrum > LDtk Level 1 > Build gameplay** ở Edit Mode. Scene hiện tại là bản dựng độc lập nên cần bước cập nhật này.
- `MapCycle`: thời gian, kiểm tra ô sắp đóng, bật/tắt collider/layer và đổi tuyến. Giữ Grid hoạt động để đọc tọa độ cả bố cục chưa hiển thị.
- `MapShiftView`: cảnh báo ô và chuyển đồng bộ các lớp đường/tường; `DragonFireView`: hình ảnh lửa. Hai lớp hiển thị không gây sát thương.
- `MapNavigation`: BFS trên lưới 48×36 với bộ đệm dùng lại; AI giữ cả tuyến, chỉ đổi hướng ở điểm kế tiếp, cập nhật ngay khi map/lửa đổi. Mục tiêu di động được xét lại tối thiểu sau 0.35 giây tại cuối đoạn đang đi. Không thêm package pathfinding.
- `Tools/build_ldtk_layouts.py`: script tác giả bố cục B và dữ liệu entity. Chạy lại sẽ ghi lại các phần này; lưu chỉnh sửa LDtk thủ công trước khi dùng. `Tools/draw_field_props.py` tự vẽ asset vòi đá/cây/bụi, không tải asset ngoài.

## Kiểm chứng

Trong Play Mode: **SacredDrum > LDtk Level 1 > Check fire and map cycle in Play Mode**. Bộ kiểm tra tạm tăng tốc chu kỳ để kiểm chứng hai lần đổi tự động, không phải chờ 90 giây. Dừng Play Mode để khôi phục scene ban đầu.

Kiểm tra lại ngày 2026-11-24, Unity 6000.5.10f1: 20/20 kiểm tra lửa/map PASS; báo cáo `Level1-MapCycle-checks.txt`. Kiểm tra thật trigger gây sát thương, collider chặn/vượt cửa, cảnh báo, chờ người ra khỏi ô đóng, A→B→A, quái tránh ô đóng, tuyến tuần tra, phòng tím và đường tới mục tiêu. Compile/Console không có error.

Chưa kiểm chứng chơi xuyên suốt để cân bằng độ khó; chưa chạy Windows x64 build. Hai chu kỳ 90 giây thực tế chưa được chờ trọn trong kiểm tra tự động; thời gian được đọc từ cấu hình và kiểm tra bằng chu kỳ rút ngắn.


## Sửa nối đường và di chuyển ngày 2026-11-24

- Nối đường đất thật tới cả ba đèn và checkpoint giữa; bỏ đầu đường A còn sót trên B. A có 363 ô đường, B có 384 ô đường, mỗi bố cục là một nhóm nối liền. Các ô phòng tím/collider phòng tím được giữ.
- Import scene cập nhật cả layer A lẫn B từ LDtk, không chỉ cập nhật B. Quái bắt đầu tại điểm đầu tuyến trong LDtk, tránh gom ở tọa độ spawn cũ.
- `ScarecrowPatrol`: giữ danh sách waypoint cho cả tuyến, không tính lại từng bước từ ô hiện tại; qua điểm tuần tra không chèn một nhịp Idle, giới hạn vượt đích và làm mượt vận tốc khi rẽ. Bật Rigidbody2D interpolation. Hồi chiêu không ép quái đứng yên sau khi đã cào xong; thời gian báo đòn và sát thương vẫn giữ.
- `MapNavigation`: cache collider theo bố cục, dùng lại mảng BFS và List tuyến, cập nhật khi lửa bật/tắt. `CombatSight`: dùng bộ đệm Linecast thay vì cấp phát mảng mỗi lần nhìn.
- Menu **Check continuous movement in Play Mode** kiểm tra đường thẳng, góc rẽ, dừng/quay ngược ngoài lúc đổi hướng ở đầu tuần tra, cấp phát tìm đường và kết nối đường tới đèn/checkpoint. Báo cáo: `Level1-Movement-checks.txt`.
- PASS 10/10 kiểm tra mới; 121 mẫu ngoài thời gian tăng tốc/đổi đầu tuần tra, 0 dừng bất thường, 0 quay ngược trước đích. 100 lần tìm đường đã làm nóng: 45.47 ms tổng cộng, 0 byte managed cấp phát trong đoạn đo. Đây là đo cục bộ trong Editor, không phải benchmark FPS/Windows build.
- Kiểm tra hồi quy: lửa/map 20/20 PASS, combat 21/21 PASS. Ảnh thực tế mới: `Captures/level1-connected-A-20261124.png`, `Captures/level1-connected-B-20261124.png`.
- Chạy thêm với cả 5 AI hoạt động qua 3 lần đổi tự động (rút ngắn chu kỳ để quan sát): không kẹt chuyển bố cục, không quái nào đứng trong collider tường sau lần đổi cuối. Kết thúc kiểm tra ở Edit Mode, chu kỳ scene vẫn 90 giây.

## Sửa thân quái trượt lùi trong animation

Phản hồi sau kiểm tra: quái vẫn tiến rồi lùi ở cả tuần tra và đuổi. Trace Rigidbody không cho thấy quay đầu giữa các điểm tuần tra trong đoạn quan sát, nhưng kiểm tra ảnh nguồn Walk cho thấy thân quái lệch khoảng 80 pixel từ đầu tới cuối hàng sprite. Importer cũ dùng pivot X=0.5 cho toàn bộ ô, khiến ảnh trượt ngang rồi bật về khi animation lặp. Kiểm tra chỉ đo Rigidbody trước đó đã bỏ sót chuyển động của phần ảnh.

`ScarecrowAnimationAssets.ImportFrames` căn pivot ngang của từng frame Idle/Walk theo tâm vùng ảnh có alpha, không sửa PNG, không thay GUID/spriteID/internalID. Các animation Attack/Hurt/Die không bị thay đổi. Menu **SacredDrum > Prototype Cast > Align Scarecrow Idle and Walk** áp dụng riêng bản sửa này, không dựng lại controller hoặc scene.

Kiểm chứng ngày 2026-11-24: 8/8 hàng Idle/Walk có độ trượt ngang của tâm vùng ảnh 0 pixel. Trong Play Mode, thân quái hiển thị không lùi qua 4 vòng Walk (557 mẫu, 0 lần lùi); hồi quy đường/di chuyển 10/10 PASS, Console không lỗi. Báo cáo `Level1-SpriteAlignment-checks.txt`. Ảnh động `Captures/scarecrow-sprite-alignment.gif` là đối chiếu cùng sprite nguồn trước/sau căn tâm, không phải video quay gameplay. Kiểm tra này không chứng minh mọi tình huống đuổi, va chạm hoặc đổi map đều không bao giờ đảo hướng.

## Quy trình mạng/checkpoint cập nhật 2026-11-25

Xem `Level1-Lives.md` cho quy trình hiện tại: 3 mạng × 3 máu, 4 đèn lưu bằng E, chìa khóa mở cổng và màn thắng/thất bại. Hai đèn sát lửa đã lùi xuống một ô trên đường sẵn có để vùng nghỉ không vô hiệu hóa sát thương tiếp xúc của cửa lửa. Các layer collision/tường/cây và cấu trúc phòng tím không thay đổi trong lần bổ sung này. Bộ kiểm tra lửa/map đã được cập nhật để kiểm tra các mục tiêu lấy từ scene và ổn định input khi cửa sổ Editor mất focus; vẫn phục hồi cài đặt input sau khi kiểm tra.
