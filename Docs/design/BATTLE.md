# Trận đánh

Luật trong trận. Vì sao luật như vậy: [GAME.md](GAME.md). Các con số chỉ để playtest, sẽ cân bằng lại.

## Mở trận

- Đầu trận nào tàu cũng cập bến: camera đứng yên ở góc đánh trận, tàu từ ngoài khung hình tiến thẳng vào. Tàu tới nơi, cuốn buồm hạ ván thì Ready rồi vào trận.
- Riêng trận đầu của game có camera bám theo tàu ([FTUE.md](FTUE.md#3-trận-tutorial)).

## Tài nguyên trong trận

- Tiền trong trận luôn là **thịt**. Thịt không tự hồi; giết địch không ra thịt.
- Thẻ Action tiêu thịt.
- Nguồn thịt: cá do chó câu cá câu được, và các thẻ khác cho thịt.

## Deck

| Nhóm | Hoạt động | Ví dụ |
| --- | --- | --- | --- |
| Passive | Nội tại, không cần vị trí | Tự sinh quân, cung độc, thịt đầu trận, buff theo thịt |
| Action | Người chơi chủ động dùng bằng thịt | Viện binh, triệu hồi tức thời, hỏa cầu, hồi máu, cuồng nộ |

- Nhóm thẻ đang thiết kế lại.
- Số thẻ hành động mang theo có giới hạn. Thẻ passive cũ vẫn giữ trong save, không đưa vào bộ bài mới. Nội tại của Đô đốc vẫn hoạt động.
- Cún Giật Cần là thẻ xây tại điểm câu cá, tốn thịt và có hồi chiêu.
- Không trùng thẻ trong một deck.
- Mọi thẻ trong deck luôn nằm trên thanh thẻ: không draw, không shuffle.
- Action tiêu thịt, có thể có cooldown riêng.
- Có cả thẻ sản xuất quân định kỳ lẫn thẻ spawn ngay.
- Không có thẻ xây tháp. Thủ thành bằng quân tay dài kéo lên chòi (xem [Quân thủ thành trên chòi](#quân-thủ-thành-trên-chòi)).

## Cách dùng thẻ

- Cố gắng làm thẻ kiểu bấm thẳng là dùng được ngay.
- Một số thẻ có thể kéo để chọn vị trí, nhưng vẫn nên dùng ngay được bằng một lần bấm.
- Kiểu bấm chọn thẻ rồi bấm chỗ dùng chỉ làm cho trường hợp đặc biệt.
- Chỗ thả không hợp lệ thì báo rõ, và không mất thịt.

## Gọi quân

- Mỗi lần bấm gọi chỉ ra 1 quân.
- Bấm thẻ: quân đi ra từ nhà, ở một vị trí ngẫu nhiên quanh cửa (40% ra ở chính giữa).
- Kéo thẻ vào phần thềm tàu trước cửa (không tới ván): quân spawn ngay chỗ thả.
- Lúc spawn có particle khói nhẹ.
- Quân ra rồi thì tự đánh, người chơi không điều khiển.
- Quân còn trong sân nhà (trong tường, trước cổng) thì không đánh ai và không ai nhắm vào nó; ra khỏi cổng mới vào trận.

### Vai trò quân cơ bản

```text
cận chiến  = tiền tuyến vững
tay dài    = sát thương từ phía sau, yếu khi bị áp sát
hộ vệ      = máu trâu, giữ chân địch, đắt hơn, chậm
bầy        = nhanh, đông, yếu, quấy rối và chiếm chỗ
```

Thẻ sau có thể cùng vai trò nhưng phải đổi lấy một điểm yếu hay khả năng mới, không làm thẻ khởi đầu thành vô dụng.

### Sức mạnh quân địch

- Mỗi quân địch giống một thẻ: có chỉ số cơ bản ở level 1 và % tăng mỗi level đặt riêng cho nó. Level chỉ tăng máu và sát thương.
- Mỗi stage đặt một level địch. Mọi quân địch trong stage đó ra trận ở level này.

### Hành vi và mục tiêu

- Mỗi thẻ quân có một thứ tự ưu tiên mục tiêu khi có nhiều mục tiêu gần. Người chơi điều khiển kết quả qua việc chọn thẻ, vị trí và thời điểm, không qua điều khiển lính.
- Quân địch có hai loại:
  - **Thủ**: đứng quanh công trình được giao, đánh ai vào tầm, không bỏ khu vực đi xa.
  - **Công**: ra khỏi doanh trại, đi đánh mục tiêu theo hành vi riêng. Hành vi phải đủ rõ để người chơi đoán và lợi dụng được.

## Quân thủ thành trên chòi

- Quân tay dài (trừ quân bay) có thể kéo lên chòi. Quân đó biến ngay thành quân thủ thành.
- Quân thủ thành tăng 50% tầm đánh, chỉ đứng trên chòi đánh xuống.
- Mỗi chòi có tối đa 2 con đứng. Chòi chỉ có 1 con thì con đó đứng giữa; có 2 con thì đứng hai bên trái phải.
- Trên tàu, đang kéo thẻ quân thì khoảng boong thả được sáng lên; đưa tới đó thì thấy ngay con quân đứng ở chỗ sẽ thả. Thả ở đâu trên tàu cũng được, quân ra chỗ gần nhất của khoảng đó.
- Kéo quân tới chòi còn chỗ thì thấy ngay con đó đứng trên chòi, kèm vòng tầm bắn. Chỉ đúng cả thân chòi, không cần trúng đỉnh.
- Quân trên chòi vẫn có thể bị quân tay dài khác đánh.

## Câu cá

- Thẻ câu cá có thể xây, vào slot xây cố định của riêng nó: dãy bên phải tàu là dãy câu cá, có sẵn 4 slot câu.
- Càng nhiều người câu, sản lượng cá câu được càng giảm.
- Cá rơi vào xô thì thịt mới tăng.
- Mỗi lần được thịt, icon thịt bật lên ngay chỗ đó rồi bay về ô thịt, tới nơi thì số mới tăng; được nhiều thì bay nhiều miếng.
- Thỉnh thoảng một con cá tự nhảy từ biển lên boong tàu, giãy một lúc rồi nhảy về biển. Đầu trận cá nhảy dồn dập hơn, vì lúc đó thịt có giá trị nhất; về sau thưa dần. Bấm vào nó để lấy thịt. Có hai loại: cá thường như cá câu được, giá trị bằng một lần câu; cá to thì hiếm hơn và được nhiều thịt hơn.
- Cầm thẻ câu cá lên thì camera tự đưa tới dãy câu.
- Khi thêm người câu, mức giảm áp cho cả các con đã có, nhưng từ lượt câu mới: lượt đang câu dở giữ nguyên.
- Dãy câu cá để trống. Ghế và xô không có sẵn: đánh thẻ câu cá vào slot thì mới có, đi theo thẻ (thẻ khác vào slot có thể mang thứ khác).
- Lúc xây, các slot đặt được sáng lên; thả thẻ vào slot thì có particle khói (dùng chung với khói spawn quân).
- Thẻ tương tác với câu cá:
  - **Cần thủ biển sâu**: câu được kho báu; mở ra được vàng/kim cương, đôi khi câu được mảnh thẻ.
  - **Thợ câu hấp tấp**: cơ bắp, câu nhanh nhưng ngẫu nhiên hơn. Có thể ra cá to, cá bé, đôi ủng (0 đồng), đôi khi câu ra lính (melee). Lính câu được đi bộ ra chiến trường đánh nhau luôn. Câu được hộ pháp là trúng số.

## Đô đốc

Đô đốc là con chó ngồi trên ngai của tàu.

- Mỗi deck mang **1–3** Đô đốc khác nhau, ở các slot riêng. Deck không có Đô đốc là không hợp lệ. Đầu game người chơi chọn 1 trong 3 Đô đốc khởi đầu (xem [FTUE.md](FTUE.md)).
- Mỗi bộ có một **Thủy sư** và tối đa hai Đô đốc phụ. Ban đầu chỉ có ghế Thủy sư; ghế phụ mở bằng bảng nâng cấp (xem [GAME.md](GAME.md#bảng-nâng-cấp)). Nội tại phải mở khóa mới có, và chỉ chạy khi Đô đốc ngồi ghế sau (ghế phụ), không chạy ở ghế Thủy sư.
- Trong bảng kĩ năng, dùng hai nhãn **Nội tại** và **Kĩ năng Thủy sư**. Chỉ Thủy sư được kích hoạt kĩ năng thứ hai.
- Skill không tốn thịt, dùng lại được, chỉ có thời gian init và cooldown.
- Người chơi có cài đặt **camera theo chiêu**, nằm ở popup tạm dừng. Bật (mặc định): camera bay theo mọi lần tung chiêu. Tắt: chỉ theo lần đầu tiên mỗi chiêu được tung ra. Riêng trận đầu của game, camera luôn bay theo chiêu, bất kể cài đặt. Chiêu xong thì camera về thẳng góc nhìn trận, không quay lại chỗ Đô đốc. Với Hàng Long Chưởng, camera lùi về góc nhìn trận ngay trong lúc rồng bay và tới nơi trước khi nổ: vụ nổ nhìn từ góc nhìn trận, nổ xong không còn đoạn trả camera. Chỗ nổ nằm ngoài khung hình thì góc nhìn trận dời tới cho thấy được. Với Mưa băng, camera mở đầu nhìn ngang Bà Sương, xoay về đúng góc nhìn trận rồi chạy theo ô dọc đường. Với Gọi chó săn, camera mở đầu ngay trên ghế Tù trưởng, lùi ra trước mũi tàu nhìn lại lúc chó hiện ra trên boong, chạy theo đàn một đoạn ngắn rồi về góc nhìn trận.
- Skill không nằm trong danh sách thẻ đánh mà ở riêng góc phải màn hình.
- Đổi Thủy sư sẽ đổi kĩ năng kích hoạt. Khi bổ nhiệm một Đô đốc phụ, Thủy sư cũ chuyển sang vị trí phụ của người đó.

### 3 Đô đốc khởi đầu

Mỗi con một hướng chơi. Chi tiết skill chốt khi thiết kế tướng. Mỗi Đô đốc một màu riêng, không trùng nhau. Màu đỏ để dành cho Đô đốc sau.

| Hướng | Đô đốc | Màu | Skill |
| --- | --- | --- | --- |
| Gây sát thương | Bang chủ | Chưa chọn | **Chưởng Rồng** (xem dưới) |
| Khống chế | Bà Sương | Xanh nhạt | **Mưa băng** (xem dưới) |
| Gọi quân | Tù trưởng | Xanh xám | Gọi chó săn đi bốn chân, ban đầu mỗi lần gọi ra 2 con. Mở khóa nâng cấp kỹ năng thì mỗi lần gọi thêm được 1 con. |

### Bang chủ

- Con chó trong vai bang chủ một bang võ hiệp. Tên trong game là tên của mình, không dùng tên Kim Dung.
- Skill **Chưởng Rồng**: nhắm một vị trí trên bản đồ. Rồng bay từ tàu đến điểm đã chọn, gây sát thương tại đó, không đẩy lùi. Từ tâm ra 2/3 bán kính ăn đủ sát thương, ra tới rìa giảm dần còn một nửa.
  Chạm vào thẻ thì tự nhắm chỗ đông quân địch nhất, tính theo vị trí chúng sẽ đứng lúc rồng tới nơi. Kéo thẻ thì rơi đúng chỗ thả.
- **Nội tại 1**: khi Chưởng Rồng chạm đất, rồng lớn vỡ thành 5 rồng con văng ngẫu nhiên ra xung quanh điểm rơi.
- **Nội tại 2**: định kỳ bắn một rồng nhỏ từ chỗ Bang chủ ngồi về nhà chính đối thủ. Vừa qua mép mái khoang, rồng chọn làn ngẫu nhiên và liệng xuống làn đó. Khi xuống ngang tầm lính, rồng bay thẳng dọc bản đồ. Mỗi khi chạm mục tiêu, rồng gây sát thương. Nếu đòn đó kết liễu mục tiêu, rồng bay tiếp. Nếu mục tiêu sống sót, rồng phát nổ tại chỗ.

### Bà Sương

- Skill **Mưa băng**: Bà Sương vừa đứng dậy vừa tung chiếc ô lên trời. Ô bung to ra và bay từ phía mình sang phía đối thủ, mưa băng rơi dưới tán ô suốt đường bay, dừng khi mưa chạm nhà chính đối thủ. Quân địch dính mưa bị đóng băng vài giây, số giây tăng theo nâng cấp. Tới nơi, ô thu nhỏ rồi biến mất, hiện lại trên tay bà và bà ngồi xuống.
- Quân địch đang bị đóng băng nhận thêm 100% sát thương (gấp đôi) khi Bà Sương ở cấp 1.
- **Nội tại**: định kỳ bắn một tia băng vào kẻ địch gần cầu nhất, đóng băng nó.

### Tù trưởng

- Skill **Gọi chó săn**: Tù trưởng đứng dậy, chĩa gậy, đầu lâu trên gậy phun luồng khói ma thuật xuống boong. Mỗi chó săn hiện ra trong khói và là một lính bình thường: tự tiến lên, tự đánh, còn máu thì còn ở lại trận. Chó săn chạy rất nhanh, sát thương to.
- **Nội tại**: định kỳ thả một đám mây mù xuống chỗ đông quân địch nhất. Quân địch trong mây bị làm chậm và mất máu mỗi giây.

### Đô đốc dự kiến

- Đô đốc năng lực trồng cây (màu chưa chọn).
- Đô đốc có skill chính tăng sức cho cả đội (chưa chọn con nào).
