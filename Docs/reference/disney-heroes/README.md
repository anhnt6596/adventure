# Đồ của Disney Heroes: Battle Mode

Dữ liệu tham khảo, không phải luật của game mình. Nguồn: [bảng dữ liệu người chơi làm](https://wakkatu.github.io/dhero/en/item_list.htm), bản 02/2023, lấy ngày 26/12/2026.
Chỉ học cấu trúc và tỉ lệ. Tên và hình là của Disney, không đưa vào game.

- `items.csv`: 1.735 dòng (1.247 món, 77 bản vẽ, 411 loại mảnh): màu, công thức, số tầng ghép, màn rơi, số nhân vật dùng, chỉ số.
  Món không có chỉ số là món không nhân vật nào lắp trực tiếp, chỉ dùng để ghép.
- `hero-steps.csv`: 199 nhân vật, vai trò, và 6 món của từng bậc từ Trắng tới Tím +4.

Điều rút ra:

- Mỗi món cộng khoảng 2 chỉ số, không phải mọi chỉ số.
- Thăng bậc: đồ bị tiêu đi nhưng chỉ số của mọi món đã lắp được giữ nguyên vĩnh viễn. Khớp ở cả 199 nhân vật.
- Tổng chỉ số từ đồ, Trắng tới Dương +2: Tank hơn Damage 35% máu, gấp 2,5 lần hồi máu, thêm 19% giáp, kém 27% sát thương đánh thường.
- Đồ không chia theo vai trò tuyệt đối: ai cũng có cả công lẫn thủ, chỉ khác tỉ lệ.

## Game mình học gì

| Ở Disney Heroes | Ở game mình |
|---|---|
| Lên bậc thì đồ mất, chỉ số giữ lại hết | Làm y như vậy |
| Mỗi món khoảng 2 chỉ số, 16 loại chỉ số | Mỗi món 1–2 chỉ số, 5 loại: máu, sát thương, giáp, tốc đánh, mana nhận |
| Đồ nghiêng theo vai trò, ai cũng có cả công lẫn thủ | Làm y như vậy |
| Mỗi bậc 6 ô | 4 ô, vì mình ít đồ hơn |
| Số bậc: Lá 2, Dương 3, Tím 5, Cam 9 | Lá 2, Dương 3, Tím 5, Cam 5 |
| Trắng tới Tím có 249 món | 4 bậc × 8 món |
| Ghép nhiều tầng, bấm vào thành phần để đi tiếp | Món bậc 4 ghép qua 3 tầng; cũng đi tiếp theo chuỗi |
| Mảnh đồ và bản vẽ (từ Dương trở lên) | Không có, món bậc thấp là nguyên liệu luôn |
| Mỗi loại đồ rơi ở nhiều màn (thường khoảng 6) | Món bậc 1 rơi ở 2–4 màn, vì mới có 10 màn |

## Khi cần mở rộng

- **Thêm món:** lọc `items.csv` theo màu, xem món đó cộng cặp chỉ số nào mà mình chưa có (hồi máu, kháng phép, chí mạng, xuyên giáp).
- **Thêm quân mới:** tìm nhân vật cùng vai trò trong `hero-steps.csv`, xem tỉ lệ công thủ qua từng bậc rồi chọn món tương ứng bên mình.
- **Thêm màu Đỏ:** xem `recipe_depth` và số bậc của họ để biết độ dài.
