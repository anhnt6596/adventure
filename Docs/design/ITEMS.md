# Đồ (item)

Luật của đồ: mỗi món cho gì, quân nào lắp gì, ghép ra sao, rơi ở đâu. Lên màu bằng đồ thế nào: [PROGRESSION.md](PROGRESSION.md#màu).
Học từ Disney Heroes: [dữ liệu và những điều đã học](../reference/disney-heroes/README.md). Con số ở đây là điểm xuất phát, chỉnh được khi chơi thử.

## Mỗi món cho gì

32 món, 4 bậc × 8. Mỗi bậc có đủ tám loại. Các món cùng bậc đáng giá ngang nhau, chỉ khác loại chỉ số.

| Loại | Bậc 1 | Bậc 2 | Bậc 3 | Bậc 4 |
|---|---|---|---|---|
| Máu | Bát Ăn | Xúc Xích | Bình Thuốc | Ngọc Linh Hồn |
| Sát thương | Xương Gặm | Đèn Pin | Kiếm Gỗ | Kiếm Bạc |
| Giáp | Dép Bị Gặm | Ủng Đi Mưa | Khiên Gỗ | Khiên Rồng |
| Tốc đánh | Bóng Tennis | Đĩa Bay | Găng Da | Cúp Vàng |
| Mana nhận | Chuông Nhỏ | Còi | Chìa Khóa Đồng | Sách Phép |
| Máu + giáp | Dây Dắt | Mũ Lưỡi Trai | Mũ Sắt | Vương Miện |
| Sát thương + tốc đánh | Cành Cây | La Bàn | Bản Đồ Kho Báu | Huy Chương |
| Máu + sát thương | Bánh Xương | Kính Bơi | Tù Và | Xương Vàng |
| **Giá trị (điểm)** | 1,5 | 2 | 2,5 | 3 |

- **Chỉ số theo nghĩa của món với một con chó:** đồ ăn cho máu; đồ gặm, đồ cầm đánh cho sát thương; đồ mặc, đồ che thân cho giáp; đồ để đuổi bắt cho tốc đánh;
  tiếng gọi, đồ mở khóa, phép thuật cho thêm mana nhận; đồ chỉ đường giúp ra đòn nhanh và trúng. Thêm món mới cũng chọn theo cách này.
- 1 điểm = 1% máu = 1% sát thương = 1 giáp = 1% tốc đánh = 2% mana nhận. Mana nhận là phần cộng thêm vào mana có được từ đánh trúng và mất máu, không phải mana tự hồi theo thời gian.
- Món hai chỉ số chia điểm cho cả hai: 1 + 0,5 · 1 + 1 · 1,5 + 1 · 1,5 + 1,5.
- Lắp đủ cả 15 bước được khoảng 150 điểm.

## Chọn đồ cho quân

Mỗi bước 4 món, các bước xen kẽ hai bộ để không lặp. Chọn theo vai trò; con nào cũng có cả công lẫn thủ.

| Vai trò | Nghiêng về |
|---|---|
| Đỡ đòn | máu, giáp, máu + giáp; ít sát thương, không tốc đánh |
| Cận chiến | cân bằng máu và sát thương, thêm giáp |
| Bắn xa, sát thủ | sát thương, tốc đánh; một món thủ mỗi bước hoặc cách bước |
| Phép | sát thương, máu + sát thương; tốc đánh chỉ có từ món sát thương + tốc đánh |
| Sống nhờ kĩ năng | mana nhận ở mọi bước |
| Không có kĩ năng | không bao giờ có món mana nhận |

Bước đầu của quân chỉ dùng món đã rơi ở các màn mở trước khi có con đó.

## Ghép

Món bậc 2 trở lên = 2 món cùng loại ở bậc dưới + 1 món bậc dưới khác + coin. Không món nào chỉ rơi mà không ghép được.
Quy ra món bậc 1, một món đáng giá 3^(bậc − 1): 1, 3, 9, 27.

## Xếp đồ rơi cho màn

Áp dụng mỗi khi thêm hay sửa màn.

1. **Số món rơi:** màn thường 1 chỗ, màn chốt chặng (3, 6, 9) có 2 chỗ. Mỗi chỗ ra đồ theo **tỉ lệ rơi của màn**: 80% ở sáu màn đầu, 50% từ màn 7; mỗi màn một số riêng, muốn cho dễ hay khó thì chỉnh số này. Lần thắng đầu chắc chắn đủ số chỗ, lấy từ đầu bảng.
2. **Bậc nào bắt đầu rơi từ màn nào:** bậc sau mở khi đồ chắc chắn nhận được đủ cho một quân chính đi hết các bước của bậc trước, rồi cho sớm vài màn làm mồi.
   Số món cần = 4 × số bước của bậc: 8, 12, 20. Mỗi màn cho khoảng 1,3 món. Vậy: **bậc 1 từ màn 1, bậc 2 từ màn 5, bậc 3 từ màn 16, bậc 4 từ màn 32.**
3. **Số loại một màn:** 2 ở màn đầu, sau đó 3–4, màn 2 chỗ thì 4–5. Tỉ lệ ra đúng món cần = tỉ lệ rơi của màn × số chỗ ÷ số loại, không để dưới 10%, tức trung bình không quá 10 trận.
4. **Pha bậc:** bậc mới vào thì chiếm khoảng một phần tư tới một nửa bảng, tăng dần; phần còn lại là bậc ngay dưới, vì nó là nguyên liệu ghép.
5. **Không kẹt:** món bậc 1 có ở ít nhất 2 trong 10 màn đầu. Bậc khác: mỗi món ít nhất 1 màn trong khoảng 6 màn đầu từ lúc bậc đó mở, ít nhất 2 màn khi đã được 10 màn.
6. **Món đầu bảng** là món quân chính đang thiếu ở bước kế. Sáu màn đầu phải đủ cho Cún Phang Xương lên Xanh lá trước màn 7, là lúc địch bắt đầu có kĩ năng.
7. **Hai màn liền nhau** không trùng quá nửa bảng, để đi tiếp luôn thấy món mới.

Xếp xong chạy `node Tools/Items/check_drops.mjs`: in bảng rơi, tỉ lệ từng món, và báo chỗ sai luật 2, 3, 5. Luật 4, 6, 7 tự xem.
