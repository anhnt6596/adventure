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

## Thứ tự prototype

- **P0:** mana thay vàng, Action tiêu mana, deck chung, Setup spawn vào slot cố định, chạy thử ba mode.
- **P1:** Build Deck + Build Island (preview đảo, kéo thả, lưu layout theo deck).
- **P2:** hòm, mảnh thẻ, nâng cấp; mèo khiên, mèo hóa thú; animation chèo đảo, skin.

## Câu hỏi mở (mâu thuẫn giữa các bản cũ, chờ chốt)

1. **Tiền trong trận.** Thiết kế ghi mana tự hồi, có giới hạn. FTUE ghi các màn đầu "chưa có kinh tế", tiền chỉ đến từ rương vàng trên cầu. Thẻ câu cá và bản Đô đốc cũ gọi tài nguyên là thịt. Một loại tên gì, và màn đầu có hồi mana không?
2. **Thẻ xây tháp** đổi sang chức năng gì? Luật "tối đa 2 thẻ thủ thành trong deck" còn giữ không?
3. **FTUE màn giới thiệu** ghi "2 con chó ra", trong khi luật mới là mỗi lần bấm ra 1 quân.
4. **FTUE Level 1** ghi "thả Pháo" như một thẻ thường. Skill Đô đốc đã thay thẻ thả bom; thẻ Pháo còn trong game không?
5. **Deck**: baseline 10 thẻ, nhưng ô deck có sẵn 4 rồi mở dần. 10 là mức tối đa hay mức baseline để playtest?
