# Trận đánh

Luật trong trận. Vì sao luật như vậy: [GAME.md](GAME.md). Các con số chỉ để playtest, sẽ cân bằng lại.

## Tài nguyên trong trận

- Mana tự hồi theo thời gian, có giới hạn. Giết địch không ra mana.
- Nhà chính có tốc độ hồi cơ bản; thẻ hỗ trợ tăng tốc độ hồi.
- Thẻ Action tiêu mana.
- Nguồn cộng thêm: rương trên cầu (xem [FTUE.md](FTUE.md)), cá do chó câu cá câu được.

## Deck

| Nhóm | Hoạt động | Ví dụ |
| --- | --- | --- |
| Setup | Có sẵn trên đảo từ đầu trận, cần vị trí | Doanh trại, trụ mana |
| Passive | Nội tại, không cần vị trí | Tự sinh quân, cung độc, mana đầu trận, buff theo mana |
| Action | Người chơi chủ động dùng bằng mana | Viện binh, triệu hồi tức thời, hỏa cầu, hồi máu, cuồng nộ |

- Deck baseline 10 thẻ / 10 slot xây dựng. Action 0–6.
- Ô deck mở dần: có sẵn 4, mở thêm ở level người chơi 5, 10, 20, 30... bằng Dog Coin.
- Tối đa 2 thẻ thủ thành trong một deck.
- Không trùng thẻ trong một deck.
- Mọi thẻ trong deck luôn nằm trên thanh thẻ: không draw, không shuffle.
- Action tiêu mana, có thể có cooldown riêng.
- Có cả thẻ sản xuất quân định kỳ lẫn thẻ spawn ngay.
- Thẻ xây tháp sẽ được đổi sang chức năng khác (chưa chốt chức năng gì). Vai trò thủ thành giờ do quân đứng trên chòi đảm nhận.

## Cách dùng thẻ

- Cố gắng làm thẻ kiểu bấm thẳng là dùng được ngay.
- Một số thẻ có thể kéo để chọn vị trí, nhưng vẫn nên dùng ngay được bằng một lần bấm.
- Kiểu bấm chọn thẻ rồi bấm chỗ dùng chỉ làm cho trường hợp đặc biệt.
- Chỗ thả không hợp lệ thì báo rõ, và không mất mana.

## Gọi quân

- Mỗi lần bấm gọi chỉ ra 1 quân.
- Bấm thẻ: quân đi ra từ nhà, ở một vị trí ngẫu nhiên quanh cửa (40% ra ở chính giữa).
- Kéo thẻ vào phần thềm tàu trước cửa (không tới ván): quân spawn ngay chỗ thả.
- Lúc spawn có particle khói nhẹ.
- Quân ra rồi thì tự đánh, người chơi không điều khiển.

### Vai trò quân cơ bản

```text
cận chiến  = tiền tuyến vững
tay dài    = sát thương từ phía sau, yếu khi bị áp sát
hộ vệ      = máu trâu, giữ chân địch, đắt hơn, chậm
bầy        = nhanh, đông, yếu, quấy rối và chiếm chỗ
```

Thẻ sau có thể cùng vai trò nhưng phải đổi lấy một điểm yếu hay khả năng mới, không làm thẻ khởi đầu thành vô dụng.

### Hành vi và mục tiêu

- Mỗi thẻ quân có một thứ tự ưu tiên mục tiêu khi có nhiều mục tiêu gần. Người chơi điều khiển kết quả qua việc chọn thẻ, vị trí và thời điểm, không qua điều khiển lính.
- Quân địch có hai loại:
  - **Thủ**: đứng quanh công trình được giao, đánh ai vào tầm, không bỏ khu vực đi xa.
  - **Công**: ra khỏi doanh trại, đi đánh mục tiêu theo hành vi riêng. Hành vi phải đủ rõ để người chơi đoán và lợi dụng được.

## Quân thủ thành trên chòi

- Quân tay dài (trừ quân bay) có thể kéo lên chòi. Quân đó biến ngay thành quân thủ thành.
- Quân thủ thành tăng 50% tầm đánh, chỉ đứng trên chòi đánh xuống.
- Mỗi chòi có tối đa 2 con đứng.
- Quân trên chòi vẫn có thể bị quân tay dài khác đánh.

## Câu cá

- Thẻ câu cá có thể xây, vào slot xây cố định của riêng nó: dãy bên phải tàu là dãy câu cá, có 4 slot câu.
- Càng nhiều người câu, sản lượng cá câu được càng giảm.
- Khi thêm người câu, mức giảm áp cho cả các con đã có, nhưng từ lượt câu mới: lượt đang câu dở giữ nguyên.
- Dãy câu cá để trống. Ghế và xô không có sẵn: đánh thẻ câu cá vào slot thì mới có, đi theo thẻ (thẻ khác vào slot có thể mang thứ khác).
- Lúc xây, các slot đặt được sáng lên; thả thẻ vào slot thì có particle khói (dùng chung với khói spawn quân).
- Thẻ tương tác với câu cá:
  - **Cần thủ biển sâu**: câu được kho báu; mở ra được vàng/kim cương, đôi khi câu được mảnh thẻ.
  - **Thợ câu hấp tấp**: cơ bắp, câu nhanh nhưng ngẫu nhiên hơn. Có thể ra cá to, cá bé, đôi ủng (0 đồng), đôi khi câu ra lính (melee). Lính câu được đi bộ ra chiến trường đánh nhau luôn. Câu được hộ pháp là trúng số.

## Đô đốc

Đô đốc là con chó ngồi trên ngai của tàu.

- Mỗi deck có đúng **một** Đô đốc, ở slot riêng. Deck không có Đô đốc là không hợp lệ. Người chơi mới có sẵn Đô đốc mặc định trong deck.
- Mỗi Đô đốc có đúng **một skill**, là tác dụng duy nhất của nó trong trận.
- Skill không tốn mana, dùng lại được, chỉ có thời gian init và cooldown.
- Skill không nằm trong danh sách thẻ đánh mà ở riêng góc phải màn hình.
- Đổi Đô đốc là đổi skill. Về sau một deck có thể mang tối đa 3 Đô đốc, mỗi skill một ô.

### Đô đốc đầu tiên (mặc định): hỏa lực

- Bắn hỏa lực vào một vùng.
- Bấm skill: hỏa lực nhắm vào kẻ địch đi xa nhất.
- Kéo tay: chọn được vị trí bắn.
- Bấm mà không có địch: bắn thẳng vào nhà chính địch.
- Skill này thay thẻ thả bom; thẻ thả bom bị xóa.
- Hoạt ảnh (đang nghiên cứu): có thể là đô đốc ngồi trên ghế ném hỏa lực xuống dưới.

### Đô đốc dự kiến

- Hạ boss mèo Bang chủ Cái Bang (boss võ hiệp, chưa làm) thì được Đô đốc chó Bang chủ, skill **Chưởng Rồng**: chiêu của boss quay ngược lại, luồng rồng chạy dọc đường chính từ tàu về phía mèo, gây sát thương và đẩy lùi. Tên trong game là tên của mình, không dùng tên Kim Dung.
