# Game — tổng quan

> Xây vương quốc chó trên đảo-tàu bằng bộ thẻ của mình, chèo đi chinh phạt các vương quốc mèo trong những trận tự động khoảng 2 phút, can thiệp bằng thẻ Action.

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
| **Mana thay vàng**: tự hồi theo thời gian, có giới hạn, không kiếm từ việc giết địch. Nhà chính có tốc độ hồi cơ bản, thẻ hỗ trợ tăng tốc độ hồi | (1) thủ không còn là kiếm tiền; (2) không tích được, chờ không có lợi |
| **Không xây tháp trong trận.** Công trình là thẻ Setup, có sẵn khi vào trận, chiếm slot deck | (3) mỗi công trình là một thẻ, chiếm một slot. Vẫn cố thủ được, nhưng mỗi công trình thủ thêm vào là bớt một phương án tấn công |
| **Mode chơi buộc phải tấn công**: Công thành phải phá nhà địch; Phá trước hạn có deadline. Tử thủ là mode dành cho deck thủ | (4) có áp lực thời gian, ngồi thủ không thắng được mọi màn |
| **Mọi nguồn sức mạnh là thẻ, dùng chung giới hạn deck** (Setup / Passive / Action, Action 0–6) | Phòng thủ chỉ còn là một trong nhiều cách xây deck: thiên công trình, thiên quân, thiên Action, kết hợp. Để trận tự chạy hay mang 6 Action đều hợp lệ |

Luật đi kèm: không draw/shuffle, không điều khiển lính, giữ chiến trường hai đảo nối cầu.

## Đảo-tàu

- Đảo của người chơi là một con tàu: layout và đội hình được giữ giữa các màn.
- Slot cố định trên nền quanh nhà chính. Mỗi thẻ Setup chiếm 1 slot.
- Slot có vị trí khác nhau: tiền tuyến hỏa lực tốt nhưng dễ bị phá, phía sau an toàn nhưng tham chiến muộn.
- Dãy bên phải tàu là dãy câu cá (xem [BATTLE.md](BATTLE.md#câu-cá)).
- Setup được bố trí ngay trong màn Build Deck, không có Setup Phase riêng:
  - thêm thẻ thì công trình tự vào slot trống;
  - kéo thả để đổi chỗ hoặc hoán đổi;
  - bỏ thẻ thì công trình biến mất;
  - layout được lưu theo deck.
- Bốn con chó chèo đảo: chỉ là animation chuyển màn.

## Mode chơi

| Mode | Thắng | Thua |
| --- | --- | --- |
| Công thành (các màn đầu) | Phá nhà chính mèo | Nhà chính chó bị phá |
| Tử thủ | Tiêu diệt hết wave yêu cầu | Nhà chính chó bị phá |
| Phá trước hạn | Phá mục tiêu trước deadline | Hết giờ, hoặc nhà chính bị phá |

Mỗi trận khoảng 120 giây.

## Meta

- Hòm cho mảnh thẻ. Đủ mảnh và tiền thì mở khóa hoặc nâng cấp thẻ.
- Tiền meta dễ kiếm, mảnh thẻ là nút thắt chính.
- Cosmetic theo theme đảo-tàu.

Chi tiết: [PROGRESSION.md](PROGRESSION.md).
