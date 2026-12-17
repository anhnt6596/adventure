# Lần chơi đầu (FTUE)

Chỉ ghi những gì đã quyết. Tham khảo: đoạn đầu của Disney Heroes rất mượt.

## Màn giới thiệu

Màn chơi đầu tiên của game. Đây là một **màn giới thiệu riêng**, không phải Level 1 và không nằm trong dãy level.

- Người chơi có sẵn **2 thẻ: Chó (melee) và Pháo**.
- Kịch bản:
  1. Tutorial hướng dẫn gọi Chó. 2 con chó ra và đánh con địch đầu tiên.
  2. Con địch đầu chết thì đối thủ ra **2 con**.
  3. Tutorial dạy **thả Pháo** để bào máu 2 con đó.
  4. 2 con chó gọi từ đầu đánh nốt 2 con địch, rồi đập nổ nhà đối thủ.
- Máu nhà chính đối thủ chỉnh sao cho mỗi con chó đập khoảng **3-4 phát** là nhà nổ.
- Khi tutorial hướng dẫn, thế giới trong trận **dừng lại** cho tới khi người chơi làm đúng thao tác.

## Sau màn giới thiệu

1. Xong màn giới thiệu thì về **lobby**.
2. Tutorial hướng dẫn **mở hộp free đầu tiên**.
   - Lần mở này **chắc chắn tặng thẻ ném xương**, và thẻ được unlock luôn. Đây là logic riêng cho tutorial,
     không theo tỉ lệ rơi thường.
   - Có một **UI riêng để ăn mừng** khi unlock thẻ mới.
3. Thẻ mới được **thêm thẳng vào deck** nếu deck còn slot trống, để đoạn này không cần nhiều bước hướng dẫn.
   (UI đưa thẻ vào deck sẽ nghiên cứu riêng.)
4. Tutorial hướng dẫn **vào Level 1**.

## Level 1

Màn chơi thứ hai người chơi gặp, và là **màn đầu tiên trên bản đồ màn** (Level 1).

- Màn này **chưa có kinh tế**.
- Tutorial chỉ hướng dẫn **gọi chó ném xương**.
- Chó ném xương đi lên và **ném vỡ rương kim cương** đặt ở cây cầu phía gần nhà mình.
- Kẻ địch xuất hiện sau đó một chút. Nó phải spawn sớm hơn, sao cho tới nơi **đúng lúc** rương vỡ, rồi đánh nhau
  với chó ném xương. Chó ném xương thắng.
- Sau đó chó ném xương gặp thêm **2 con địch**.
- Lúc này người chơi có tiền từ rương vừa phá. Nếu biết dùng tiền đó để thả Pháo hoặc gọi thêm Chó thì thắng.
  Nếu không thì thua.
- Hướng dẫn dừng ở đó, không chỉ tiếp.

Câu hỏi mở:
- 2 con địch ở bước 2 màn giới thiệu là mèo hay chó.
- Thẻ ném xương: lần đầu ghi là "mèo ném xương", các lần sau ghi là "chó ném xương". Phe nào, và có phải thẻ
  Ranged đang có không.

Hiện tại chưa có màn giới thiệu. Level 1 (`Level1Script`) đang dạy gọi thẻ Melee, sẽ phải đổi theo thiết kế trên. Thẻ Pháo đã có (`Artillery.cs`).
Việc dừng thế giới đã có sẵn trong `TapCardGuide`: đặt `Time.timeScale = 0`, làm mờ mọi thứ trừ thẻ cần bấm. Với thẻ thả lên
bản đồ như Pháo, nhấc thẻ lên thì bỏ lớp mờ và chuyển sang hỏi chỗ thả.
