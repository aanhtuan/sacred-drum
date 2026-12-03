# NGƯỜI GIỮ HỒN TRỐNG

Xây dựng game phiêu lưu hành động dựa trên văn hóa dân gian Việt Nam: "Người Giữ Hồn Trống"

- Nguyễn Anh Tuấn
- Nguyễn Quốc Viễn
- Lê Thị Đức Hạnh

## Thông tin chung

| Hạng mục | Nội dung |
| --- | --- |
| Tên game | Người Giữ Hồn Trống |
| Thể loại | Phiêu lưu, hành động, giải đố nhẹ |
| Phong cách | Truyện cổ Việt Nam giả tưởng |
| Thời lượng | 15 – 25 phút |
| Số màn chơi | 3 màn (2 màn chính + 1 màn boss) |
| Số loại quái | 2 loại |
| Số boss | 1 |
| Số vũ khí | 1 cây gậy |
| Nhân vật điều khiển | Minh |
| Công cụ phát triển | Unity |
| Ngôn ngữ lập trình | C# |

## 1. Nhân vật

### 1.1. Nhân vật chính: Minh

| Hạng mục | Nội dung |
| --- | --- |
| Tên | Minh |
| Tuổi | 16 |
| Nguồn gốc | Là một người học việc tại đình làng An Mộc. Thường giúp người giữ đình dọn dẹp, thắp đèn và chăm sóc chiếc trống cổ. |
| Đặc điểm | Là người duy nhất trong làng không bị mất ký ức, vì đã từng chạm vào mặt trong của chiếc trống cổ. |
| Vũ khí | Một cây gậy gỗ. |
| Chức năng của gậy | Tấn công quái vật, phá vật cản nhỏ, kích hoạt cột đá, đánh vào trống trong trận boss cuối. |
| Giới hạn | Không có hệ thống đổi vũ khí, không có trang bị phức tạp, không có phép thuật. |

### 1.2. Nhân vật hỗ trợ: Cò Trắng

| Hạng mục | Nội dung |
| --- | --- |
| Tên | Cò Trắng |
| Nguồn gốc | Là hình chim trên mặt trống cổ, biến thành sinh vật sống sau khi trống vỡ. |
| Vai trò | Chỉ hướng đến mục tiêu, phát sáng khi ở gần mảnh trống, nhắc người chơi về nhiệm vụ hiện tại. |
| Giới hạn | Không tham gia chiến đấu. Không cần xây dựng AI đồng đội phức tạp. |

### 1.3. Kẻ thù

| Tên | Loại | Nguồn gốc | Hành vi |
| --- | --- | --- | --- |
| Bóng Rơm | Quái cơ bản | Tạo ra từ những bù nhìn trên cánh đồng. | Đứng yên khi người chơi ở xa, đuổi theo khi đến gần, tấn công cận chiến, dừng đuổi nếu người chơi chạy quá xa. |
| Ma Nước | Quái khu vực | Xuất hiện quanh giếng làng. | Đứng trong khu vực cố định, tấn công khi người chơi đến gần, không đuổi quá xa. |
| Thủy Ảnh | Boss cuối | Kết hợp từ hai mảnh trống và nỗi sợ của dân làng. | Có 2 đòn tấn công: đập đất và sóng nước. Sau 3 lần tấn công sẽ mệt và đứng yên trong vài giây. |

## 2. Cảnh (Scene)

### 2.1. Level 1: Cánh đồng bị lãng quên

| Hạng mục | Nội dung |
| --- | --- |
| Bối cảnh | Mảnh trống đầu tiên rơi xuống một cánh đồng phủ đầy sương. Những bù nhìn trên đồng đã biến thành Bóng Rơm. |
| Mục tiêu | Đi theo Cò Trắng, đánh bại Bóng Rơm, tìm 3 chiếc đèn dầu, thắp sáng 3 đèn, mở cánh cổng, nhặt mảnh trống đầu tiên. |
| Quái vật | Bóng Rơm |
| Câu đố | Tìm 3 đèn dầu, nhấn E để thắp. Khi đủ 3 đèn, cánh cổng tự động mở. |
| Checkpoint | Đầu cánh đồng, trước cánh cổng. |
| Điều kiện hoàn thành | Nhặt được mảnh trống đầu tiên. |

### 2.2. Level 2: Giếng làng và đình cổ

| Hạng mục | Nội dung |
| --- | --- |
| Bối cảnh | Mảnh trống thứ hai nằm gần giếng làng. Năng lượng từ mảnh trống làm nước tràn ra ngoài và tạo ra các Ma Nước. Phía sau giếng là con đường quay về đình làng. |
| Mục tiêu | Đánh bại Ma Nước, tìm 3 viên đá có biểu tượng, đặt 3 viên đá vào bệ, làm nước rút xuống, nhặt mảnh trống thứ hai, quay lại đình làng. |
| Quái vật | Ma Nước |
| Câu đố | Tìm 3 viên đá ở 3 vị trí khác nhau, nhấn E để nhặt, mang đến bệ, nhấn E để đặt. Khi đủ 3 viên, nước tự động rút xuống. |
| Checkpoint | Gần giếng làng, trước khi đánh boss. |
| Điều kiện hoàn thành | Nhặt được mảnh trống thứ hai và quay về đình làng. |

### 2.3. Level 3: Đình làng (Boss)

| Hạng mục | Nội dung |
| --- | --- |
| Bối cảnh | Sau khi Minh mang hai mảnh trống về đình làng, các mảnh trống kết hợp với nỗi sợ của dân làng và tạo thành boss Thủy Ảnh. |
| Mục tiêu | Đánh bại Thủy Ảnh, ghép lại chiếc trống cổ. |
| Boss | Thủy Ảnh |
| Cách đánh boss | Boss có 2 đòn tấn công: đập xuống đất (có vùng đỏ báo trước) và sóng nước (né sang trái hoặc phải). Sau 3 lần tấn công, boss mệt và đứng yên trong vài giây. Người chơi chạy đến đánh vào mảnh trống trên người boss. Lặp lại 3 lần. |
| Điều kiện hoàn thành | Đánh bại boss, ghép trống, xem màn hình kết thúc. |

## 3. Luật chơi

### 3.1. Điều khiển

| Phím | Hành động |
| --- | --- |
| W, A, S, D | Di chuyển |
| Shift | Chạy |
| Chuột trái | Tấn công |
| Space | Né đòn |
| E | Tương tác hoặc nhặt vật phẩm |
| Q | Sử dụng Lá Thuốc |
| Esc | Tạm dừng game |

### 3.2. Hệ thống máu

| Hạng mục | Nội dung |
| --- | --- |
| HP tối đa | 100 |
| Mất máu khi | Bị quái vật đánh, bị boss tấn công, chạm vào vùng nước nguy hiểm. |
| Hồi máu | Tìm Lá Thuốc trên bản đồ. Mỗi Lá Thuốc hồi 30 HP. Nhấn Q để sử dụng. Tối đa mang 3 Lá Thuốc. |
| Khi HP về 0 | Quay lại checkpoint gần nhất. HP được phục hồi đầy. Vật phẩm nhiệm vụ đã nhặt vẫn được giữ lại. |

### 3.3. Hệ thống điểm

| Hành động | Điểm |
| --- | --- |
| Tiêu diệt quái vật | +10 điểm |
| Nhặt vật phẩm nhiệm vụ | +50 điểm |
| Hoàn thành màn chơi | +100 điểm |
| Bị quái vật đánh trúng | -20 điểm |
| Bị boss tấn công | -50 điểm |

### 3.4. Chiến đấu

| Hạng mục | Nội dung |
| --- | --- |
| Tấn công | Nhấn chuột trái để đánh bằng gậy. |
| Số đòn để tiêu diệt quái | 3 – 5 đòn. |
| Né đòn | Nhấn Space. Sau mỗi lần né, cần chờ 1 giây mới được né tiếp. |
| Combo | Không có. |
| Stamina | Không có. |
| Phép thuật | Không có. |

### 3.5. Điều kiện thắng

Người chơi chiến thắng khi:

1. Tìm đủ hai mảnh trống.
2. Hoàn thành hai câu đố.
3. Đánh bại Thủy Ảnh.
4. Khôi phục chiếc trống cổ.

### 3.6. Điều kiện thua

Người chơi thất bại tạm thời khi:

1. HP giảm xuống 0.
2. Rơi khỏi bản đồ.
3. Bị rơi xuống vùng nước sâu.

Sau khi thất bại, người chơi quay lại checkpoint gần nhất.

### 3.7. Checkpoint

| Màn | Vị trí |
| --- | --- |
| Màn 1 | Đầu cánh đồng, trước cánh cổng |
| Màn 2 | Gần giếng làng, trước khi đánh boss |

Khi chạm vào checkpoint:

- Lưu vị trí hiện tại.
- Hồi đầy HP.
- Lưu số vật phẩm nhiệm vụ đã thu thập.

## 4. Kịch bản

### Cảnh 1: Đình làng – Ngày

*Minh đang quét sân đình. Cò Trắng đậu trên mái đình.*

**MINH:** (tự nhủ) Hôm nay trời lại không mưa...

**CÒ TRẮNG:** (kêu) Quạc! Quạc!

*Tiếng trống vang lên từ trong đình. Minh chạy vào.*

### Cảnh 2: Trong đình – Ngày

*Chiếc trống cổ đang rung lên. Trưởng làng đứng trước trống.*

**TRƯỞNG LÀNG:** Ba tiếng trống... ta phải cầu mưa!

**MINH:** Không được! Chưa làm lễ!

*Trưởng làng đánh tiếng trống thứ ba. Một cơn bão lớn xuất hiện. Chiếc trống vỡ thành hai mảnh. Những ký ức bên trong thoát ra ngoài.*

### Cảnh 3: Làng An Mộc – Ngày

*Dân làng bắt đầu quên tên, quên người thân, quên cả đường về nhà. Quái vật xuất hiện.*

**CÒ TRẮNG:** (bay đến bên Minh) Ngươi là người duy nhất không bị mất ký ức. Hãy tìm hai mảnh trống và mang chúng về đình làng.

**MINH:** Ta sẽ đi.

*Minh cầm cây gậy gỗ và bắt đầu hành trình.*

### Cảnh 4: Cánh đồng bị lãng quên – Ngày

*Sương mù bao phủ cánh đồng. Những bù nhìn biến thành Bóng Rơm.*

**CÒ TRẮNG:** Mảnh trống đầu tiên nằm phía sau cánh cổng. Ngươi cần thắp sáng ba chiếc đèn dầu để mở cổng.

*Minh đánh bại Bóng Rơm, tìm và thắp sáng ba chiếc đèn. Cánh cổng mở ra. Minh nhặt mảnh trống đầu tiên.*

### Cảnh 5: Giếng làng – Ngày

*Nước từ giếng tràn ra ngoài. Ma Nước xuất hiện.*

**CÒ TRẮNG:** Mảnh trống thứ hai nằm dưới giếng. Ngươi cần tìm ba viên đá có biểu tượng và đặt vào bệ để nước rút xuống.

*Minh đánh bại Ma Nước, tìm ba viên đá, đặt vào bệ. Nước rút xuống. Minh nhặt mảnh trống thứ hai.*

### Cảnh 6: Đình làng – Đêm

*Minh mang hai mảnh trống về đình làng. Các mảnh trống kết hợp với nỗi sợ của dân làng và tạo thành Thủy Ảnh.*

**THỦY ẢNH:** (gầm lên) Ngươi không thể thoát khỏi nỗi sợ!

**MINH:** Ta không sợ ngươi!

*Minh né các đòn tấn công của Thủy Ảnh, chờ boss mệt và đánh vào mảnh trống trên người boss. Sau ba lần, Thủy Ảnh bị đánh bại.*

### Cảnh 7: Đình làng – Sáng

*Hai mảnh trống rơi xuống. Minh ghép chúng lại và đánh một tiếng trống. Âm thanh lan khắp ngôi làng. Quái vật biến mất. Người dân dần lấy lại ký ức.*

**MINH:** (nhìn chiếc trống) Thì ra, chiếc trống không tạo ra mưa. Nó chỉ lưu giữ kiến thức của những người đi trước.

*Người dân nhớ lại vị trí của một con mương cũ. Họ cùng nhau sửa lại con mương và dẫn nước về cánh đồng. Cò Trắng bay quanh chiếc trống rồi trở lại thành hình chim trên mặt trống.*

**THÔNG ĐIỆP:** Sức mạnh thật sự không nằm trong chiếc trống, mà nằm trong những bài học được truyền lại từ thế hệ trước.

## 5. Các scene trong Unity

| Scene | Mô tả |
| --- | --- |
| `MainMenu` | Màn hình chính, có nút Bắt đầu, Cài đặt, Thoát. |
| `Level_CanhDong` | Màn 1: Cánh đồng bị lãng quên. |
| `Level_GiengLang` | Màn 2: Giếng làng và đình cổ. Boss đặt ở cuối scene này. |
| `Ending` | Màn hình kết thúc, hiển thị hình ảnh và đoạn chữ kể lại kết thúc. |

## 6. Giao diện cần có

| Thành phần | Mô tả |
| --- | --- |
| Thanh HP | Hiển thị máu hiện tại của Minh. |
| Số Lá Thuốc | Hiển thị số Lá Thuốc đang mang. |
| Nội dung nhiệm vụ | Hiển thị nhiệm vụ hiện tại và tiến độ. |
| Số vật phẩm | Hiển thị số vật phẩm nhiệm vụ đã tìm thấy. |
| Màn hình Pause | Hiển thị khi nhấn Esc. |
| Màn hình chiến thắng | Hiển thị khi hoàn thành game. |
| Màn hình thất bại | Hiển thị khi HP về 0. |

## 7. Các chức năng cần lập trình

### 7.1. Chức năng bắt buộc

| STT | Chức năng |
| --- | --- |
| 1 | Nhân vật di chuyển. |
| 2 | Camera đi theo nhân vật. |
| 3 | Tấn công bằng gậy. |
| 4 | Người chơi có HP. |
| 5 | Quái vật phát hiện và tấn công người chơi. |
| 6 | Quái vật có HP và bị tiêu diệt. |
| 7 | Nhặt vật phẩm bằng phím E. |
| 8 | Đếm số vật phẩm đã thu thập. |
| 9 | Mở cổng khi đủ vật phẩm. |
| 10 | Chuyển màn chơi. |
| 11 | Boss có hai đòn tấn công. |
| 12 | Màn hình thắng và thua. |

### 7.2. Chức năng thêm nếu còn thời gian

| STT | Chức năng |
| --- | --- |
| 1 | Né đòn. |
| 2 | Vật phẩm hồi máu. |
| 3 | Cò Trắng chỉ đường. |
| 4 | Hiệu ứng sương. |
| 5 | Hội thoại ngắn. |
| 6 | Checkpoint. |
| 7 | Âm thanh tiếng trống. |
| 8 | Animation boss. |

## 8. Những phần không cần làm (Có thể làm thêm nếu còn thời gian)

Để giữ phạm vi nhỏ, game không cần:

- Thế giới mở.
- Nhiệm vụ phụ.
- Nhiều kết thúc.
- Nhiều loại vũ khí.
- Hệ thống trang bị.
- Inventory phức tạp.
- Cây kỹ năng.
- Hệ thống nâng cấp.
- Chế tạo vật phẩm.
- Ngày và đêm.
- Multiplayer.
- Hệ thống hội thoại có lựa chọn.
- Hệ thống nhịp điệu.
- AI đồng đội.

## 9. Vòng lặp gameplay

```text
Khám phá
  ↓
Đánh quái
  ↓
Tìm vật phẩm
  ↓
Mở đường
  ↓
Nhận mảnh trống
  ↓
Đánh boss
  ↓
Kết thúc
```

## 10. Phạm vi tối thiểu

Nếu không có đủ thời gian, có thể thu nhỏ game thành:

- Một bản đồ duy nhất.
- Một loại quái là Bóng Rơm.
- Tìm ba đèn dầu.
- Mở cổng đình.
- Đánh một boss.
- Ghép lại chiếc trống.
- Hiển thị màn hình kết thúc.

Phiên bản tối thiểu này vẫn đầy đủ:

- Có cốt truyện.
- Có nhân vật.
- Có chiến đấu.
- Có thu thập vật phẩm.
- Có câu đố.
- Có boss.
- Có điều kiện thắng và thua.

## 11. Phụ lục

### 11.1. Asset cần tìm

| Loại | Mô tả |
| --- | --- |
| Nhân vật | Minh (low-poly), Cò Trắng, Bóng Rơm, Ma Nước, Thủy Ảnh. |
| Môi trường | Cánh đồng, giếng làng, đình làng, cây cối, đá, đèn dầu, cổng gỗ. |
| UI | Thanh HP, icon Lá Thuốc, khung nhiệm vụ, màn hình Pause, màn hình thắng/thua. |
| Âm thanh | Tiếng trống, tiếng bước chân, tiếng quái vật, nhạc nền. |
