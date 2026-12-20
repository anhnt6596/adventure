# Nâng cấp thẻ

Hệ thống nâng cấp thẻ, gom một chỗ. Mỗi mục tách rõ **đang có trong game** và **đã chốt, chưa làm**.
Doc này chỉ ghi luật; số ở đây để tham khảo, số thật nằm trong config.

Ba trục nâng cấp, mở dần cho tân thủ, không đưa hết một lúc:

| Trục | Tốn gì | Cho gì | Mở khi |
|---|---|---|---|
| Level | Dog Coin | Chỉ số | Từ đầu |
| Sao (rank) | Mảnh thẻ | Chỉ số | Từ đầu |
| Màu | Item | Chỉ số + skill | Level người chơi khoảng 8 |

## Level và sao

Hai trục riêng, không dính nhau.

- **Level**: chỉ tốn Dog Coin, chỉ cho chỉ số (perk theo level của
  thẻ). Level thẻ **không vượt level người chơi**.
- **Sao**: chỉ tốn mảnh, tối đa **6 sao**, một bảng chung cho mọi thẻ (theo Disney Heroes). Mỗi sao
  trên 1 cộng +10% (số tạm) vào chỉ số. Sao 5 là điều kiện tiến hóa.
- **Sao khởi điểm**: thẻ mở ra ở luôn mức sao đó. Mở thẻ tốn đúng số mảnh của
  mức sao khởi điểm (không cộng dồn) + Dog Coin. Ví dụ thẻ khởi điểm 3★: mở cần 50 mảnh.
- **Không còn rarity**: sao khởi điểm chính là độ hiếm. Rương roll theo sao khởi điểm,
  gói shop bảo đảm theo sao, phần thưởng thẻ ngẫu nhiên theo sao, viền thẻ màu
  theo sao. Đổi từ rarity cũ: Common → 1★, Rare → 2★, Epic → 3★.

  | Sao | Mảnh |
  |---|---|
  | 1★ (mở thẻ) | 10 |
  | 2★ | 20 |
  | 3★ | 50 |
  | 4★ | 100 |
  | 5★ | 150 |
  | 6★ | 200 |

- Mảnh thừa khi đã 6 sao: chưa chốt (nghiêng về đổi ra tiền của shop đổi item).
- Chó câu cá: theo thiết kế thì không có level, vẫn lên sao.

## Màu

Học theo Disney Heroes. Mỗi màu có **4 ô item**; lắp đủ 4 ô thì lên màu.

**Đang có:**
- Mã màu theo [UI_DESIGN.md](UI_DESIGN.md): **W** (màu gốc, chưa lên lần nào) → **G** → **B** → **P** → **O**, có nấc phụ
  (B1, B2).
- Chỉ số: mỗi item đang lắp cộng ngay theo bậc item (G +2%, B +4%, P +6%, O +8%). Lên màu thì item tiêu đi, mỗi
  màu đã lên giữ +5% vĩnh viễn. Áp cho mọi chỉ số và mọi loại thẻ, cả tháp, barrier, chó đậu.
- Skill mở theo màu. **Skill 1 là đòn đánh thường**, thẻ nào cũng có. Skill không có level riêng,
  mạnh lên theo chỉ số của thẻ.
- Mới có màu cho **chó melee** (G, B: +20 giáp mỗi bậc; P: +35% sát thương lên công trình; O chưa có skill) và
  **pháo** (G: −1 giá; B: văng 3 mảnh; P: −6s hồi chiêu; O: khói 5s).
- Item: 32 món, 4 bậc × 8. Item bậc cao ghép từ bậc thấp: 2 món cùng loại bậc dưới + 1 món bậc dưới khác + coin.
- Rơi item: mỗi màn có bảng rơi riêng, mỗi món một tỉ lệ. Mỗi trận thắng tung một lần,
  lần thắng đầu tung hai lần.
- Chặn lên màu quá nhanh: vài món bậc thấp chỉ rơi ở màn muộn, vài món bậc cao chỉ rơi chứ không ghép được, món
  quan trọng tỉ lệ thấp.
- Thiếu item: bấm ô → nút Tìm → danh sách màn rơi món đó kèm tỉ lệ → vào màn.

**Đã chốt, chưa làm:**
- Màu mở ở level người chơi khoảng 8. Không có tutorial riêng: người chơi được chỉ qua mũi tên lúc thua (xem [FTUE.md](FTUE.md)) hoặc tự tìm thấy qua icon chấm than.
- Độ hiếm của thẻ hiện bằng chữ, vì khung thẻ giờ là màu.
- Màu cho các thẻ còn lại, làm từng con.
- Xóa thẻ bị trùng khi màu thay thế được: Armor Up (thành màu của chó melee), Giant Bone (thành skill 2 của chó
  ném xương).
- Tool editor "Generate colors": điền item cho từng thẻ **một lần** theo độ hiếm, xong là chốt, sau chỉ sửa tay.
- Shop đổi item, làm đường thoát khi kẹt đồ.

- **Nấc phụ** trong một màu (B, B1, B2), như Disney Heroes: mỗi nấc là một bước như mọi bước khác, lắp đủ 4 item
  thì lên. Nấc phụ chỉ cho chỉ số; skill chỉ mở và nâng ở màu chính. Nhờ nấc phụ mà lên màu không quá nhanh.
  Số nấc theo Disney Heroes: G +1, B +2, P +4, O +4. Mỗi bước ghi nó thuộc màu chính nào.
  Item nấc phụ lấy cùng bậc với màu chính. +5% vĩnh viễn tính theo mỗi bước, kể cả nấc phụ.

**Còn mở:**
- Màu Đỏ sau Cam: mới là ý, chưa chốt.

## Tiến hóa

Đã chốt là muốn có, kiểu Clash Royale. Cần sao 5. Chi tiết chưa chốt.

## Mở khóa và phần thưởng

- Hòm cho mảnh thẻ. Tiền meta dễ kiếm, mảnh thẻ là nút thắt chính.
- Thẻ cần để hiểu cách giải một màn phải được bảo đảm có trước hoặc trong màn đó; không màn nào bắt phải trúng
  một lần rơi ngẫu nhiên tỉ lệ thấp.
- Hòm có bảo hiểm: sau một số lần mở không ra thẻ cao sao thì chắc chắn ra.
- Hòm trả tiền phải hiện danh sách và tỉ lệ trước khi mở. Lần mở nào cũng cho tiến độ có ích.
- Thua vẫn có phần thưởng nhỏ, trừ khi bỏ trận.

## Liên quan

- Ô deck: xem [BATTLE.md](BATTLE.md#deck).
- Lên cấp người chơi: quà chủ yếu là năng lượng. Cấp là mốc mở tính năng, và có achievement đạt cấp.
- Năng lượng, sao màn và skip: thắng 3 sao (nhà không mất máu) thì được skip màn đó.
