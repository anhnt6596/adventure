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

- Xong màn giới thiệu thì về **lobby**.
- Tutorial hướng dẫn **mở hộp free đầu tiên**.

Câu hỏi mở: 2 con địch ở bước 2 là mèo hay chó.

Hiện tại chưa có màn giới thiệu. Level 1 (`Level1Script`) đang dạy gọi thẻ Melee. Thẻ Pháo đã có (`Artillery.cs`).
Việc dừng thế giới đã có sẵn trong `TapCardGuide`: đặt `Time.timeScale = 0`, làm mờ mọi thứ trừ thẻ cần bấm. Với thẻ thả lên
bản đồ như Pháo, nhấc thẻ lên thì bỏ lớp mờ và chuyển sang hỏi chỗ thả.
