# Game — tổng quan

> Xây vương quốc chó, mang bộ thẻ của mình lên tàu chèo đi chinh phạt các vương quốc mèo dàn quân trên boong, bấm Đánh rồi xem hai bên tự đánh, can thiệp bằng kĩ năng của Đô đốc.

Luật trong trận: [BATTLE.md](BATTLE.md). Nâng cấp thẻ và phần thưởng: [PROGRESSION.md](PROGRESSION.md). Đoạn đầu game: [FTUE.md](FTUE.md). Giao diện: [UI_DESIGN.md](UI_DESIGN.md).

## Mục tiêu thiết kế: gameplay không dồn vào một mối

Mọi quyết định thiết kế đều phục vụ mục tiêu này: nhiều chiến thuật cùng sống được, người chơi chọn lối chơi của mình qua bộ thẻ. Phòng thủ chỉ là một lựa chọn ngang hàng với các lựa chọn khác.

### Vì sao: prototype cũ dồn hết vào phòng thủ

Ở prototype cũ, mọi người chơi đều co cụm về cùng một lối: thủ nhà, tích vàng, xây cụm tháp, rồi mới bung quân. Bốn nguyên nhân:

1. **Thủ là kiếm tiền.** Giết địch được vàng, nên đứng thủ wave là một nguồn thu an toàn.
2. **Tiền tích được vô hạn.** Chờ càng lâu càng giàu, chờ không tốn gì.
3. **Một thẻ tháp + tiền = xây vô hạn tháp.** Phòng thủ gần như không tốn gì về mặt deck, mà tháp xây xong lại bắn mọi wave, bảo vệ lẫn nhau.
4. **Tấn công thì lỗ.** Quân gửi đi chết là mất tài nguyên, lại không có áp lực thời gian nào buộc phải đánh sớm.

### Các quyết định gỡ từng nguyên nhân

| Quyết định | Gỡ nguyên nhân nào |
| --- | --- |
| **Thịt thay vàng**: thịt đến từ thẻ, không kiếm từ việc giết địch | (1) thủ không còn là kiếm tiền |
| **Không xây tháp trong trận.** Thủ thành bằng quân tay dài đứng trên chòi, mỗi chòi tối đa 2 | (3) không còn xây vô hạn tháp |
| **Hai đội đánh nhau quân tử, nhiều hiệp**: bấm Đánh là cả hai bên cùng lao lên, không có nhà để thủ hay để phá | (4) không còn ngồi thủ chờ thời |
| **Mọi nguồn sức mạnh là thẻ, dùng chung giới hạn deck** (nhóm thẻ đang thiết kế lại) | Phòng thủ chỉ còn là một trong nhiều cách xây deck: thiên thủ, thiên quân, thiên Action, kết hợp. Để trận tự chạy hay mang 6 Action đều hợp lệ |

Luật đi kèm: không draw/shuffle, không điều khiển lính, chiến trường là tàu mình cập đảo mèo, nối bằng cầu.

## Con tàu

- Đảo mèo nào cũng có nhà chính và đường từ nhà chính ra cầu ở cùng một chỗ. Phần còn lại là cảnh riêng của từng đảo, không có ô xây.
- Đảo là đảo, tàu là tàu. Đảo vương quốc chó là nhà (sảnh); người chơi ra trận bằng con tàu.
- Chỗ chưa mở khóa nhìn khác hẳn trên tàu, mở xong tàu đổi theo.
- Bốn con chó chèo tàu: chỉ là animation chuyển màn.

## Mode chơi

| Mode | Thắng | Thua |
| --- | --- | --- |
| **Dàn trận** (mode chính), một hay nhiều hiệp | Hạ hết quân địch của mọi hiệp | Hết quân để đánh |
| Tử thủ | Tiêu diệt hết wave yêu cầu | Nhà chính chó bị phá |
| Phá trước hạn | Phá mục tiêu trước deadline | Hết giờ, hoặc nhà chính bị phá |
| Trận trùm | Như dàn trận, mèo trùm rời ngai vào đánh ([LEVELS.md](LEVELS.md)) | Như dàn trận |

Mỗi trận khoảng 120 giây.

## Chapter và màn

- Mỗi chapter có 9 màn riêng, chơi lần lượt, chia 3 chặng: màn 1, 4, 7 chuyển pha, đưa ra điều mới; màn 3, 6, 9 chốt chặng, màn 9 là trùm. Từng màn: [LEVELS.md](LEVELS.md).
- Mỗi chapter ghi rõ nó mở sau chapter nào. Xong một chapter có thể mở ra nhiều chapter cùng lúc, chơi chapter nào trước cũng được.

## Truy Quét

Chế độ phụ (endless mode): leo vòng để cày thêm thẻ và đồ khi kẹt màn chính.

- Mỗi chapter có một vòng. Xong chapter thì vòng của nó mới mở.
- Một vòng có **10 round**. Đảo, ánh sáng, thời tiết và quân mèo giống hệt chapter tương ứng. Cả vòng một cấp địch; round sau khó hơn vì quân mèo đông hơn.
- Thuần dàn trận tự đánh: không có Đô đốc, không có mèo trùm.
- Mỗi vòng có **2 lượt** đánh riêng mỗi ngày, xem quảng cáo thì được thêm 2 lượt nữa.
- Quà: mỗi round **mới** qua trong lần đánh đó cho mảnh thẻ, đồ và kim cương. Thắng lại round đã qua từ trước thì chỉ được 1 mảnh thẻ hoặc 1 món đồ.
- Vòng đã qua đủ 10 round có thêm nút **Bỏ qua**: bấm là nhận quà luôn, không phải đánh.

## Meta

- Hòm cho mảnh thẻ. Đủ mảnh và tiền thì mở khóa hoặc nâng cấp thẻ.
- Tiền meta dễ kiếm, mảnh thẻ là nút thắt chính.
- Cosmetic theo theme tàu và đảo.

### Khu câu cá

- Gần đảo chó có một khu câu cá, nơi các thẻ cần thủ ngồi câu. Thẻ cần thủ không hỗ trợ chiến đấu.
- Mở khóa Cún Giật Cần thì thuyền câu của nó xuất hiện ở đây. Các cần thủ khác cũng về khu này:
  - **Cần thủ biển sâu**: câu được kho báu.
  - **Thợ câu hấp tấp**: cơ bắp, câu nhanh nhưng ngẫu nhiên hơn.
- Báu vật câu được rơi vào xô, có cả tiền, mảnh tướng và mảnh trang phục. Lâu lâu người chơi ghé qua lấy.
- Cần thủ diễn cảnh câu được tiền hay món gì đó rồi thả vào xô. Chỉ diễn khi trong xô đã có đồ.
- Bấm vào xô thì hiện tooltip liệt kê các thứ đã câu được. Bấm lần nữa thì nhận hết vào kho.
- Trang thẻ của cần thủ đã mở khóa có nút xem trên đảo: mở đảo, camera bay tới thuyền câu.
- Thẻ cần thủ mở khóa và nâng cấp như mọi thẻ khác. Nâng cấp chỉ tăng sản lượng câu và dung tích xô.
- Danh sách thẻ chia ba loại: **Đô đốc**, **Tiền tuyến** (quân ra trận), **Hậu phương** (không ra trận, như các cần thủ và Bà Mặc Cả).
- Mở khóa Bà Mặc Cả thì bà đứng trước quầy rương trên đảo, chốc chốc lại kỳ kèo phàn nàn giá.

### Ruộng và thẻ Nông Dân

- Mở khóa thẻ **Nông Dân** thì ruộng trên đảo chó trụi hết cây, thành đất trống để trồng.
- Bấm vào ruộng thì hiện bảng chọn hạt giống để trồng.
- Mỗi loại hạt có thời gian lớn riêng, và thu hoạch ra một loại tài nguyên riêng: có loại ra tiền, có loại ra kim cương, có loại ra thẻ...
- Hạt giống kiếm được từ đánh nhau, nằm trong kho đồ cùng các món khác.

### Vòng quay may mắn

- Vòng quay là **một thẻ**: có thẻ Vòng Quay May Mắn thì mới có tính năng này, như ruộng cần thẻ Nông Dân. Thẻ là chính cái vòng quay, không phải nhân vật. Chưa có thẻ thì trên đảo chỉ có cái móng chờ sẵn, bấm vào không phản hồi gì, có thẻ rồi vòng quay mới dựng lên ở đó.
- Thẻ này lắp đồ và lên màu được. Lên màu thì quà trên vòng quay đáng giá hơn: nhiều kim cương hơn, và có thêm quà xịn như mảnh thẻ 2★, 3★, đồ bậc cao.
- Vòng quay luôn có **10 ô**, tỉ lệ dừng ở mỗi ô không đổi theo màu. Lên màu thì quà trong từng ô được thay bằng quà tốt hơn, không ô nào kém đi. Con số là điểm xuất phát, chỉnh khi chơi thử:

| Ô | Tỉ lệ | Trắng | Xanh lá | Xanh dương | Tím | Cam |
|---|---|---|---|---|---|---|
| Kim cương ít | 15% | 20 | 30 | 40 | 50 | 60 |
| Kim cương vừa | 9% | 40 | 60 | 80 | 100 | 120 |
| Kim cương nhiều | 5% | 60 | 90 | 120 | 150 | 180 |
| Kim cương trúng lớn | 2% | 100 | 150 | 200 | 250 | 300 |
| Mảnh thẻ thường | 17% | 1 mảnh 1★ | 2 mảnh 1★ | 3 mảnh 1★ | 1 mảnh 2★ | 2 mảnh 2★ |
| Mảnh thẻ khá | 11% | 2 mảnh 1★ | 1 mảnh 2★ | 2 mảnh 2★ | 3 mảnh 2★ | 1 mảnh 3★ |
| Mảnh thẻ hiếm | 4% | 1 mảnh 2★ | 2 mảnh 2★ | 1 mảnh 3★ | 2 mảnh 3★ | 3 mảnh 3★ |
| Đồ thường | 14% | 2 món bậc 1 | 3 món bậc 1 | 2 món bậc 2 | 3 món bậc 2 | 2 món bậc 3 |
| Đồ xịn | 8% | 3 món bậc 1 | 1 món bậc 2 | 1 món bậc 3 | 2 món bậc 3 | 1 món bậc 4 |
| Năng lượng | 15% | 10 | 10 | 15 | 15 | 20 |

- Nấc phụ trong một màu chỉ tăng kim cương, chia đều quãng tới màu sau.
- Mỗi ngày quay miễn phí 1 lần. Thẻ từ màu **Tím** trở lên thì **2 lần**.

### Bảng nâng cấp

- Người chơi kiếm điểm nâng cấp, tiêu vào các node của bảng nâng cấp. Node xếp theo nhánh: nâng node trước mới mở node sau.
- Điểm nâng cấp có được khi thắng lần đầu một trận lớn.
- Bảng chỉ nâng thứ không thuộc thẻ nào. Chỉ số và khả năng của quân, Đô đốc, chó câu cá nâng qua thẻ, không qua bảng.
- Node đã chốt: thêm máu nhà chính, thêm thịt ban đầu, thêm ô thẻ trong deck.

Chi tiết: [PROGRESSION.md](PROGRESSION.md).
