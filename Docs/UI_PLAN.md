# Kế hoạch làm UI

Mục tiêu: không bỏ sót màn nào, làm đều tay, không có ngày nào quá sức.

Cách làm mỗi buổi:
- Mỗi buổi chỉ nhận **một nhóm nhỏ** trong bảng dưới. Xong sớm thì dừng, không kéo thêm nhóm sau.
- Chốt màn nào thì ghi vào `UI_DESIGN.md` và đánh dấu ở đây. Buổi sau mở file này ra là biết làm gì tiếp.
- Màn nào cần nghiên cứu thêm mà chưa chốt được thì ghi lại câu hỏi rồi đi tiếp, không đứng chờ.

## Đã xong

- [x] Font, màu chữ
- [x] Thẻ ngoài sảnh, thẻ trên tay, tay bài 1920×1080
- [x] Ô phần thưởng, popup phần thưởng, nút OK / X
- [x] Màn lên cấp người chơi

## Lịch

Thứ tự: khung dùng chung trước, rồi theo luồng người chơi mới gặp (FTUE), cuối cùng là các màn chiều sâu.

| Buổi | Nhóm | Màn |
|---|---|---|
| 1 | Khung dùng chung | Mẫu trang full màn (back, tên trang, tiền tệ); các loại nút; tab; chấm than / badge; thanh tiến trình |
| 2 | Lobby | Chốt lobby đảo + HUD (Shop đặt đâu, object nào không cần nút HUD) |
| 3 | Rương | Mở rương; UI ăn mừng unlock thẻ mới; rương đang cất ở lobby |
| 4 | Bản đồ màn | Bản đồ màn, mũi tên chỉ màn; chọn màn có focus màn rơi item |
| 5 | Trong trận | HUD trận (vàng, máu nhà); pause |
| 6 | Kết thúc trận | Thắng; thua + combat tip; skip |
| 7 | Thẻ (1) | Trang Thẻ: bộ sưu tập + deck; đưa thẻ vào deck |
| 8 | Thẻ (2) | Chi tiết thẻ: lên level, lên sao |
| 9 | Thẻ (3) | Nâng màu; ghép item; thiếu item → đi lấy (mockup bấm được cả chuỗi, có back) |
| 10 | Quest | Quest |
| 11 | Achievement | Achievement |
| 12 | Shop | Shop |
| 13 | Phụ | Daily login; vòng quay may mắn; popup năng lượng; gem quảng cáo |

Buổi nào thấy nặng thì tách đôi, đẩy lịch lùi một buổi. Bảng này chỉnh thoải mái.

## Câu hỏi còn treo

- Điều hướng: màn nào là trang full màn, màn nào là popup; có load trận additive không (xem `UI_DESIGN.md`, mục
  Navigation).
