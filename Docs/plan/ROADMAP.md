# Kế hoạch

Việc sắp làm và câu hỏi còn mở. Xong việc nào thì **xóa** khỏi đây (git giữ lịch sử), luật đã chốt thì ghi vào design doc.

## Đang làm / làm tiếp

1. **Thiết kế và cân bằng đoạn đầu game** ([FTUE.md](../design/FTUE.md)). Logic FTUE đã làm, UI còn tạm.
2. **Gọi quân, quân trên chòi, câu cá**: làm và cân bằng theo [BATTLE.md](../design/BATTLE.md) (Gọi quân, Quân thủ thành trên chòi, Câu cá).
3. **Skill Đô đốc đầu tiên** theo [BATTLE.md](../design/BATTLE.md#đô-đốc). Chờ người dùng ra lệnh bắt đầu.
4. **UI**: theo [UI_PLAN.html](../UI_PLAN.html), mỗi buổi một nhóm nhỏ.
   - Màn hình game chính: lobby với đảo vương quốc chó xoay, khuôn trang (tiêu đề trang, tiền tệ).
   - Mockup bấm được cho chuỗi lên màu, có nút quay lại.
5. Xóa thẻ Giant Bone, thành skill 2 của chó ném xương ([PROGRESSION.md](../design/PROGRESSION.md)).
6. **Thiết kế lại hệ thẻ**: thẻ Setup đã bỏ; thẻ xây tháp cần chức năng mới (câu hỏi mở 2).
7. **Thiết kế màn hình chọn thẻ trước trận** (mở từ nút Đánh). Lúc đó xem luôn quan hệ với trang Cards trong [UI_DESIGN.md](../design/UI_DESIGN.md).

## Thứ tự prototype

- **P0:** thịt thay vàng, Action tiêu thịt, deck chung, chạy thử ba mode.
- **P1:** hòm, mảnh thẻ, nâng cấp; mèo khiên, mèo hóa thú; animation chèo tàu, skin.

## Câu hỏi mở (mâu thuẫn giữa các bản cũ, chờ chốt)

1. **Tiền tích vô hạn** (nguyên nhân (2) trong [GAME.md](../design/GAME.md)): thịt không tự hồi nữa thì nguyên nhân này giờ gỡ bằng gì, hay không cần gỡ?
2. **Thẻ xây tháp** đổi sang chức năng gì? Luật "tối đa 2 thẻ thủ thành trong deck" còn giữ không?
3. **Deck**: baseline 10 thẻ, nhưng ô deck có sẵn 4 rồi mở dần. 10 là mức tối đa hay mức baseline để playtest?
4. **Chưởng Rồng của Bang chủ** thay Đô đốc hỏa lực: còn giữ luật cũ của hỏa lực không (bấm nhắm địch đi xa nhất, kéo tay chọn chỗ, không có địch thì đánh nhà chính, thay thẻ thả bom)? Bang chủ màu gì? Đô đốc hỏa lực (cam) và boss mèo Cái Bang còn trong game không?
