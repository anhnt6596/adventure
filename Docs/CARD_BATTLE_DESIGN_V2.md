# Card Battle — Định hướng thiết kế V2 (Island Ship)

**Ngày:** 16/12/2026 · **Trạng thái:** baseline cho prototype tiếp theo. Các con số chỉ để playtest.

> Xây vương quốc chó trên đảo-tàu bằng bộ thẻ của mình, chèo đi chinh phạt các vương quốc mèo trong những trận tự động khoảng 2 phút, can thiệp bằng thẻ Action.

**Mục tiêu duy nhất của V2: gameplay không dồn vào một mối.** Mọi quyết định bên dưới đều phục vụ mục tiêu này.

## 1. Vấn đề: phòng thủ mạnh hơn hẳn mọi chiến thuật khác

Ở prototype cũ, phòng thủ rõ ràng là chiến thuật mạnh nhất, nên mọi người chơi đều co cụm về cùng một lối: thủ nhà, tích vàng, xây cụm tháp, rồi mới bung quân. Có bốn nguyên nhân:

1. **Thủ là kiếm tiền.** Giết địch được vàng, nên đứng thủ wave là một nguồn thu an toàn.
2. **Tiền tích được vô hạn.** Chờ càng lâu càng giàu, chờ không tốn gì.
3. **Một thẻ tháp + tiền = xây vô hạn tháp.** Slot deck không giới hạn được sức thủ: chỉ cần một thẻ tháp rồi giữ tiền xây thật nhiều. Phòng thủ gần như không tốn gì về mặt deck, mà tháp xây xong lại bắn mọi wave, bảo vệ lẫn nhau.
4. **Tấn công thì lỗ.** Quân gửi đi chết là mất tài nguyên, lại không có áp lực thời gian nào buộc phải đánh sớm.

Kết quả: game có nhiều thẻ nhưng thực chất chỉ có một chiến thuật.

**Mục tiêu của V2:** phòng thủ chỉ còn là một lựa chọn ngang hàng với các lựa chọn khác. Nhiều chiến thuật cùng sống được, và người chơi chọn lối chơi của mình qua bộ thẻ.

## 2. Quyết định core gameplay

| Quyết định | Gỡ nguyên nhân nào |
| --- | --- |
| **Mana thay vàng**: tự hồi theo thời gian, có giới hạn, không kiếm từ việc giết địch. Nhà chính có tốc độ hồi cơ bản, thẻ hỗ trợ tăng tốc độ hồi | (1) thủ không còn là kiếm tiền; (2) không tích được, chờ không có lợi |
| **Không cho xây tháp trong trận. Tháp thành thẻ Setup, có sẵn khi vào trận, chiếm slot deck** | (3) mỗi tháp là một thẻ, chiếm một slot. Không xây thêm được trong trận, nên cố thủ bằng cách xây ồ ạt bị phá sản. Vẫn có thể cố thủ, nhưng mỗi tháp thêm vào là bớt một phương án tấn công |
| **Mode chơi buộc phải tấn công**: Công thành phải phá nhà địch; Phá trước hạn có deadline. Tử thủ là mode dành cho deck thủ | (4) có áp lực thời gian, ngồi thủ không thắng được mọi màn |
| **Mọi nguồn sức mạnh là thẻ, dùng chung giới hạn deck** (Setup / Passive / Action, Action 0–6) | Phòng thủ chỉ còn là một trong nhiều cách xây deck: thiên tháp, thiên quân, thiên Action, kết hợp. Để trận tự chạy hay mang 6 Action đều hợp lệ |

Các luật đi kèm: không draw/shuffle, không điều khiển lính, giữ chiến trường hai đảo nối cầu.

## 3. Deck

| Nhóm | Hoạt động | Ví dụ |
| --- | --- | --- |
| Setup | Có sẵn trên đảo từ đầu trận, cần vị trí | Tháp cung, pháo, doanh trại, trụ mana |
| Passive | Nội tại, không cần vị trí | Tự sinh quân, cung độc, mana đầu trận, buff theo mana |
| Action | Người chơi chủ động dùng bằng mana | Viện binh, triệu hồi tức thời, hỏa cầu, hồi máu, cuồng nộ |

- Baseline: deck 10 thẻ / 10 slot xây dựng. Action 0–6.
- Có cả thẻ sản xuất quân định kỳ lẫn thẻ spawn ngay.
- Action tiêu mana, có thể có cooldown riêng.

### Gọi quân

- Mỗi lần bấm gọi chỉ ra 1 quân.
- Bấm thẻ: quân đi ra từ nhà, ở một vị trí ngẫu nhiên quanh cửa (40% ra ở chính giữa).
- Kéo thẻ vào phần thềm tàu trước cửa (không tới ván): quân spawn ngay chỗ thả.
- Lúc spawn có particle khói nhẹ.

### Quân thủ thành trên chòi

- Quân tay dài (trừ quân bay) có thể kéo lên chòi. Quân đó biến ngay thành quân thủ thành.
- Quân thủ thành tăng 50% tầm đánh, chỉ đứng trên chòi đánh xuống.
- Mỗi chòi có tối đa 2 con đứng.
- Quân trên chòi vẫn có thể bị quân tay dài khác đánh.
- Các thẻ xây tháp sẽ tìm chức năng khác thay thế sau.

### Câu cá

- Thẻ câu cá có thể xây, vào slot xây cố định của riêng nó: dãy bên phải tàu là dãy câu cá, có 4 slot câu.
- Càng nhiều người câu, sản lượng cá câu được càng giảm.
- Khi thêm người câu, mức giảm áp cho cả các con đã có, nhưng từ lượt câu mới: lượt đang câu dở giữ nguyên.
- Dãy câu cá dọn hết đồ linh tinh, để trống. Ghế và xô không có sẵn: đánh thẻ câu cá vào slot thì mới có, đi theo thẻ (thẻ khác vào slot có thể mang thứ khác).
- Lúc xây, các slot đặt được sáng lên; thả thẻ vào slot thì có particle khói (dùng chung với khói spawn quân).
- Sẽ có vài thẻ bài tương tác với câu cá. Ví dụ:
  - Cần thủ biển sâu: câu được kho báu; mở ra được vàng/kim cương, đôi khi câu được mảnh thẻ.
  - Thợ câu hấp tấp: cơ bắp, câu nhanh nhưng ngẫu nhiên hơn. Có thể ra cá to, cá bé, đôi ủng (0 đồng), đôi khi câu ra lính (melee). Lính câu được đi bộ ra chiến trường đánh nhau luôn. Câu được hộ pháp là trúng số.

### Cách dùng thẻ
- Cố gắng làm thẻ kiểu bấm thẳng là dùng được ngay.
- Một số thẻ có thể kéo để chọn vị trí, nhưng vẫn nên dùng ngay được bằng một lần bấm.
- Kiểu bấm chọn thẻ rồi bấm chỗ dùng chỉ làm cho trường hợp đặc biệt.

### Đô đốc
- Thẻ đô đốc có skill riêng. Skill đô đốc không tốn cost, chỉ có thời gian init và cooldown.
- Skill đô đốc không nằm trong danh sách thẻ đánh mà ở riêng góc phải màn hình.
- Đô đốc đầu tiên: skill bắn hỏa lực vào một vùng.
  - Bấm skill: hỏa lực nhắm vào kẻ địch đi xa nhất.
  - Kéo tay: chọn được vị trí bắn.
  - Bấm mà không có địch: bắn thẳng vào nhà chính địch.
  - Skill này thay thẻ thả bom; thẻ thả bom bị xóa.
- Hoạt ảnh dùng skill (đang nghiên cứu): có thể là đô đốc ngồi trên ghế ném hỏa lực xuống dưới.

Các phần trên sẽ cân bằng lại sau.

## 4. Đảo-tàu và Build Island

- Đảo của người chơi là một con tàu: layout và đội hình được giữ giữa các màn.
- Slot cố định trên nền bê tông quanh nhà chính. Mỗi thẻ Setup chiếm 1 slot.
- Slot có vị trí khác nhau: tiền tuyến hỏa lực tốt nhưng dễ bị phá, phía sau an toàn nhưng tham chiến muộn.
- Setup được bố trí ngay trong màn Build Deck, không có Setup Phase riêng:
  - thêm thẻ thì công trình tự vào slot trống;
  - kéo thả để đổi chỗ hoặc hoán đổi;
  - bỏ thẻ thì công trình biến mất;
  - layout được lưu theo deck.
- Bốn con chó chèo đảo: chỉ là animation chuyển màn.

## 5. Mode chơi

| Mode | Thắng | Thua |
| --- | --- | --- |
| Công thành (các màn đầu) | Phá nhà chính mèo | Nhà chính chó bị phá |
| Tử thủ | Tiêu diệt hết wave yêu cầu | Nhà chính chó bị phá |
| Phá trước hạn | Phá mục tiêu trước deadline | Hết giờ, hoặc nhà chính bị phá |

Mỗi trận khoảng 120 giây.

## 6. Thứ tự prototype

- **P0:** mana thay vàng, Action tiêu mana, deck chung, tháp thành Setup spawn vào slot cố định, chạy thử ba mode.
- **P1:** Build Deck + Build Island (preview đảo, kéo thả, lưu layout theo deck).
- **P2:** hòm, mảnh thẻ, nâng cấp; mèo khiên, mèo hóa thú; animation chèo đảo, skin.

## 7. Meta

- Hòm cho mảnh thẻ. Đủ mảnh và tiền thì mở khóa hoặc nâng cấp thẻ.
- Tiền meta dễ kiếm, mảnh thẻ là nút thắt chính.
- Cosmetic theo theme đảo-tàu.
