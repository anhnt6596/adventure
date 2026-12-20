# Lần chơi đầu (FTUE)

Thiết kế đã chốt cho đoạn đầu game. Tham khảo: đoạn đầu của Disney Heroes rất mượt.

Quy ước chung: khi tutorial chỉ một thao tác, thế giới trong trận **dừng lại** cho tới khi người chơi làm đúng.
Mọi thứ bị làm mờ trừ thẻ cần bấm. Với thẻ thả
lên bản đồ như Pháo, nhấc thẻ lên thì bỏ lớp mờ và chuyển sang hỏi chỗ thả; đặt thẻ lại thì quay về bước bấm thẻ.

## 1. Màn giới thiệu

Màn chơi đầu tiên của game. Đây là **màn riêng**, không phải Level 1 và không nằm trên bản đồ màn.

- Tay bài có sẵn **Chó và Đô đốc**, skill của Đô đốc là bắn pháo.
- Kịch bản:
  1. Tutorial chỉ gọi Chó. 2 con chó ra và đánh con mèo đầu tiên.
  2. Con mèo đầu chết thì đối thủ ra **2 con mèo**.
  3. Tutorial dạy **bắn pháo của Đô đốc** vào 2 con mèo đó để bào máu.
  4. 2 con chó gọi từ đầu đánh nốt 2 con mèo, rồi đập nổ nhà chính đối thủ.
- Máu nhà chính đối thủ chỉnh sao cho mỗi con chó đập khoảng **3-4 phát** là nhà nổ.

## 2. Về lobby, mở hộp free đầu tiên

1. Xong màn giới thiệu thì về **lobby**.
2. Tutorial hướng dẫn **mở hộp free đầu tiên**.
   - Lần mở này **chắc chắn ra thẻ chó ném xương**, và thẻ được unlock luôn. Đây là logic riêng cho
     tutorial, không theo tỉ lệ rơi thường của hộp.
   - Có một **UI riêng để ăn mừng** khi unlock thẻ mới. UI này chưa có, cần làm mới.
3. Thẻ mới được **thêm thẳng vào deck** nếu deck còn slot trống, để đoạn này không cần nhiều bước hướng dẫn. UI đưa
   thẻ vào deck sẽ nghiên cứu riêng.
4. Tutorial hướng dẫn **vào Level 1**.

## 3. Level 1

Màn chơi thứ hai người chơi gặp, và là **màn đầu tiên trên bản đồ màn**.

- Màn này **chưa có kinh tế**.
- Tutorial chỉ hướng dẫn **gọi chó ném xương**.
- Chó ném xương đi lên và **ném vỡ rương vàng** đặt trên cây cầu, phía gần nhà mình.
- Một lúc sau mèo địch xuất hiện và đánh nhau với chó ném xương. Chó ném xương thắng. Lúc nào cho mèo ra thì chơi
  thử rồi chỉnh theo cảm giác.
- Sau đó chó ném xương gặp thêm **2 con mèo**.
- Lúc này người chơi có tiền từ rương vừa phá. Biết dùng tiền đó để thả Pháo hoặc gọi thêm Chó thì thắng, không thì
  thua.
- Hướng dẫn **dừng ở đó**, không chỉ tiếp.

## 4. Sau Level 1

- Thắng Level 1 thì về màn hình bản đồ màn. Một mũi tên chỉ vào **Level 2**.
- Mũi tên biến mất khi **hoàn thành Level 2**. Người chơi không bắt buộc phải bấm. Mũi tên chỉ dựa vào tiến trình
  level (Level 1 xong, Level 2 chưa xong), không cần lưu thêm trạng thái nào.
- Từ đây **thả tự do** để người chơi tự khám phá game một chút.
- **Quest và Achievement mở luôn** từ lúc này. Không có tutorial cho hai tính năng này, chỉ có icon **chấm than** trên
  nút để kéo người chơi bấm vào.
- Vài màn tiếp theo vẫn **chưa có kinh tế**. Tiền trong trận chỉ đến từ **mấy rương vàng trên cầu**.

## Màn hình thua

- Có thể có **combat tip**, hoặc hướng dẫn trang bị item, lên level,...
- Combat tip phải đọc được tình trạng của người chơi để gợi ý đúng, ví dụ:
  - Thẻ đang có trong deck mà chưa lên level max.
  - Có sẵn mảnh trang bị mà chưa lắp.
  - Đã lắp đủ trang bị mà chưa lên màu.
  - Thừa thẻ mà chưa lên sao. Sao chưa tách khỏi level, xem [PROGRESSION.md](PROGRESSION.md).
- Các loại tip có độ ưu tiên riêng để chọn tip nào hiện. Thứ tự ưu tiên sẽ chốt khi làm thật.
