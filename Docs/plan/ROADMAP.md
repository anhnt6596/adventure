# Kế hoạch

Việc sắp làm và câu hỏi còn mở. Xong việc nào thì **xóa** khỏi đây (git giữ lịch sử), luật đã chốt thì ghi vào design doc.

## Đang làm / làm tiếp

1. **Thiết kế và cân bằng đoạn đầu game** ([FTUE.md](../design/FTUE.md)). Dựng cảnh theo [danh sách bên dưới](#cảnh-cần-dựng).
   - **Thống nhất lưu tiến độ FTUE.** Rà soát các cờ hoàn thành trong `CardCollection` và cơ chế lưu từng bước của `TutorialService` để mỗi mốc chỉ có một nơi quản lý. Kiểm tra với save cũ và khi thoát giữa chừng rồi vào lại để tránh lặp hướng dẫn đã xong, bỏ sót bước hoặc nhận thưởng trùng.
2. **Gọi quân, quân trên chòi, câu cá**: làm và cân bằng theo [BATTLE.md](../design/BATTLE.md) (Gọi quân, Quân thủ thành trên chòi, Câu cá).
3. **Skill Đô đốc đầu tiên** theo [BATTLE.md](../design/BATTLE.md#đô-đốc). Chờ người dùng ra lệnh bắt đầu.
4. **UI**: theo [UI_PLAN.html](../UI_PLAN.html), mỗi buổi một nhóm nhỏ.
   - Màn hình game chính: lobby với đảo vương quốc chó xoay, khuôn trang (tiêu đề trang, tiền tệ).
   - Mockup bấm được cho chuỗi lên màu, có nút quay lại.
5. Xóa thẻ Giant Bone, thành skill 2 của chó ném xương ([PROGRESSION.md](../design/PROGRESSION.md)).
6. **Thiết kế lại hệ thẻ**: thẻ Setup đã bỏ; thẻ xây tháp cần chức năng mới (câu hỏi mở 2).
7. **Thiết kế màn hình chọn thẻ trước trận** (mở từ nút Đánh). Lúc đó xem luôn quan hệ với trang Cards trong [UI_DESIGN.md](../design/UI_DESIGN.md).

## Cảnh cần dựng

Theo [STORY.md](../design/STORY.md). Mỗi dòng là một đoạn người chơi nhìn thấy, không bắt buộc tách thành Unity Scene riêng.

| Đợt | Cảnh | Hình ảnh và điểm chuyển cần kiểm tra |
| --- | --- | --- |
| Đầu game | 01 · Tàu trên biển | Boong tàu, người dẫn chuyện, thủy thủ, đạn pháo rơi cạnh tàu. Chuyển camera về mũi tàu, chưa lộ đảo nhà. |
| Đầu game | 02 · Chọn Đô đốc | Ba Đô đốc trên vòng xoay, chọn thử, xác nhận, phản ứng của người được chọn. Skip thoại vẫn phải chọn. |
| Đầu game | 03 · Cập đảo mèo | Nối vào cảnh cập bến có sẵn, chuyển từ thoại sang hướng dẫn gọi quân và dùng skill. Thắng trận thì về cảng. |
| Đầu game | 04 · Lần đầu về nhà | Cảng, camera kéo ra toàn đảo, bô lão, nhà sát nước, bãi đá ngập và bệ trống. Kết thúc tại hướng dẫn rương đầu tiên. |
| Hành trình | 05 · Thu hồi mảnh | Dùng lại cảnh căn cứ có mảnh phía sau, trao mảnh, cập nhật bệ ở nhà và thay đổi đường bờ. Có trạng thái trước và sau để so sánh. |
| Hành trình | 06 · Tuyến biển quen | Dùng cùng góc máy và mốc nhận diện cho những lần đi qua sương và lúc sương tan. |
| Kết | 07 · Phát hiện đảo thần | Tàu chó chở riêng mảnh 12. Dựng đền, phù điêu và vị trí đặt bảo vật. Dùng lại cảnh cho góc nhìn Miêu Vương. |
| Kết | 08 · Quyết định tại đảo chó | Đoàn trở về gặp bô lão, đưa đủ 12 mảnh lên tàu. Xen cảnh hạm đội mèo xuất quân và tìm thấy đảo thần. |
| Kết | 09 · Hòa giải | Hai đoàn gặp nhau, ôm nhau khóc, trả bảo vật. Cho thấy biến đổi nhanh trên cả hai phía, đối chiếu với nhà bô lão ở cảnh 04. |

Trước khi dựng chi tiết, chạy thử chuỗi 01–04 theo hai đường xem hết và Skip. Cả hai phải đến đúng bước chơi, không bỏ qua lựa chọn, không cấp thưởng hai lần.

## Thứ tự prototype

- **P0:** thịt thay vàng, Action tiêu thịt, deck chung, chạy thử ba mode.
- **P1:** hòm, mảnh thẻ, nâng cấp; mèo khiên, mèo hóa thú; animation chèo tàu, skin.

## Câu hỏi mở (mâu thuẫn giữa các bản cũ, chờ chốt)

1. **Tiền tích vô hạn** (nguyên nhân (2) trong [GAME.md](../design/GAME.md)): thịt không tự hồi nữa thì nguyên nhân này giờ gỡ bằng gì, hay không cần gỡ?
2. **Thẻ xây tháp** đổi sang chức năng gì? Luật "tối đa 2 thẻ thủ thành trong deck" còn giữ không?
3. **Deck**: baseline 10 thẻ, nhưng ô deck có sẵn 4 rồi mở dần. 10 là mức tối đa hay mức baseline để playtest?
4. **Chưởng Rồng của Bang chủ** thay Đô đốc hỏa lực: còn giữ luật cũ của hỏa lực không (bấm nhắm địch đi xa nhất, kéo tay chọn chỗ, không có địch thì đánh nhà chính, thay thẻ thả bom)? Bang chủ màu gì? Đô đốc hỏa lực (cam) và boss mèo Cái Bang còn trong game không?
