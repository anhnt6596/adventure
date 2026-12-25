# Nâng cấp thẻ

Hệ thống nâng cấp thẻ, gom một chỗ. Mỗi mục tách rõ **đang có trong game** và **đã chốt, chưa làm**.
Doc này chỉ ghi luật. Con số cân bằng nằm trong config, không chép lại ở đây.

Ba trục nâng cấp, mở dần cho tân thủ, không đưa hết một lúc:

| Trục | Tốn gì | Cho gì | Mở khi |
|---|---|---|---|
| Level | Dog Coin | Chỉ số | Từ đầu |
| Sao (rank) | Mảnh thẻ | Chỉ số | Từ đầu |
| Màu | Item | Chỉ số + skill | Level người chơi khoảng 8 |

## Level và sao

Hai trục riêng, không dính nhau.

- **Level**: chỉ tốn Dog Coin, giá rẻ và tăng đều theo số cấp, chỉ cho chỉ số (perk theo level của
  thẻ). Level thẻ **không vượt level người chơi**. Mỗi level, mọi quân, cả chó lẫn mèo, tăng máu và sát thương
  cùng một tỉ lệ.
- **Sao**: chỉ tốn mảnh, tối đa **6 sao**, một bảng chung cho mọi thẻ (theo Disney Heroes). Mỗi sao
  trên 1 tăng máu và sát thương thêm một phần so với sao ngay trước. Sao 5 là điều kiện tiến hóa.
- **Sao khởi điểm**: thẻ mở ra ở luôn mức sao đó. Mở thẻ tốn đúng số mảnh của
  mức sao khởi điểm (không cộng dồn) + Dog Coin.
- **Không còn rarity**: sao khởi điểm chính là độ hiếm. Rương roll theo sao khởi điểm,
  phần thưởng thẻ ngẫu nhiên theo sao, viền thẻ màu
  theo sao. Đổi từ rarity cũ: Common → 1★, Rare → 2★, Epic → 3★.
- **Rương thường**: mua bằng vàng (Dog Coin), mỗi ngày tối đa 5 lần, mỗi lần ra **3 mảnh**. Riêng rương đầu tiên
  miễn phí ([FTUE.md](FTUE.md)).
- **Rương cao cấp**: mua bằng kim cương, mỗi ngày tối đa 5 lần, mỗi lần ra **4 mảnh**, mỗi mảnh 30% thẻ 1★, 50% thẻ 2★,
  20% thẻ 3★.
- Rương chỉ ra thẻ đã tới cấp người chơi. Năm cấp đầu chỉ có mấy con cơ bản, có từ đầu: Cún Phang Xương, Cún Liệng Xương, Cún Đầu Bếp và Cún Ăn Vặt, thêm một con 2★ là Bác Sĩ Cục. Từ cấp 6, mỗi cấp ra thêm một con 1★ mới, riêng cấp 6 có thêm Cún Giật Cần để câu cá; các thẻ 2★ và 3★ còn lại cũng mở dần theo cấp.
- **Đổi kim cương lấy vàng**: có 3 mốc, mốc càng to càng lời. Bảng đổi mở khi bấm vào chợ trên đảo, hoặc khi bấm mua thứ gì bằng vàng mà thiếu vàng. Thiếu kim cương thì sang bảng kim cương miễn phí.
- **Rương đồ**: mua bằng vàng, mỗi ngày tối đa 5 lần, rẻ hơn rương thường, mỗi lần ra **2 món đồ** cấp thấp nhất (loại dùng để lên màu Xanh lá), món nào cũng ngang tỉ lệ.
- Rương mua bằng vàng, trong ngày mua càng nhiều càng đắt: mỗi rương đã mua làm rương sau cùng loại đắt thêm một mức cố định, sang ngày mới về giá đầu. Rương mua bằng kim cương giữ một giá.
- Shop rương không ghi tỉ lệ ra thẻ.
- **Bà Mặc Cả**: thẻ hậu phương 2★, rương ra từ cấp người chơi 8, không ra trận, không có cấp và không có đồ, chỉ lên sao. Có thẻ là có tác dụng, không cần lắp:
  - 2★: mọi rương trong shop giảm giá 10%. 4★: giảm 20%, đã tính cả mức của 2★.
  - 3★, 5★ và 6★: mỗi sao thêm 1 lượt mua mỗi ngày cho mỗi loại rương.
- **Vàng vài ngày đầu thoải mái, không thừa mứa**: người chơi mới nâng được cả đội theo kịp cấp người chơi và còn dư mở rương. Về sau mới siết dần.
- **Vàng thưởng tăng theo level**: thắng lần đầu được vàng như một trận thắng thường cộng một khoản nhân theo số level, vàng lên cấp nhân theo cấp mới, vì giá nâng thẻ cũng đắt dần.
- **Quà hàng ngày**: mở ở cấp người chơi 6. Vào đảo mà quà hôm nay chưa nhận thì bảng quà tự mở. Quà là kim cương, rương cao cấp và mảnh thẻ, không tặng vàng; mảnh thẻ tặng thẳng chỉ là thẻ 2★ và 3★.
- Mảnh thừa khi đã 6 sao: chưa chốt (nghiêng về đổi ra tiền của shop đổi item).
- Thẻ cần thủ: có level và sao như mọi thẻ, nâng cấp chỉ tăng sản lượng câu và dung tích xô ([GAME.md](GAME.md#khu-câu-cá)).

## Màu

Học theo Disney Heroes. Mỗi màu có **4 ô item**; lắp đủ 4 ô thì lên màu.

**Đang có:**
- Mã màu theo [UI_DESIGN.md](UI_DESIGN.md): **W** (màu gốc, chưa lên lần nào) → **G** → **B** → **P** → **O**, có nấc phụ
  (B1, B2).
- Chỉ số: mỗi item đang lắp cộng ngay theo bậc item, bậc cao cộng nhiều hơn. Lên màu thì item tiêu đi, mỗi
  màu đã lên giữ thêm một phần chỉ số vĩnh viễn. Áp cho mọi chỉ số và mọi loại thẻ, cả barrier, chó đậu.
- Lên màu không đổi ngoại hình của quân.
- Skill mở theo màu. **Skill 1 là đòn đánh thường**, thẻ nào cũng có. Kĩ năng và nội tại cơ bản mở ở **Xanh lá**, con
  nào cũng vậy. Skill không có level riêng, mạnh lên theo chỉ số của thẻ.
- Mọi thẻ quân đang dùng đều có màu, mỗi con một bộ item riêng. Ngoài kĩ năng ở Xanh lá, **Cún Phang Xương** còn được
  thêm giáp (G, B) và thêm sát thương lên công trình (P).
- Item: 32 món, 4 bậc × 8. Item bậc cao ghép từ bậc thấp: 2 món cùng loại bậc dưới + 1 món bậc dưới khác + coin.
- Kinh nghiệm: thắng màn lần đầu được nhiều nhất. Thua màn chưa thắng bao giờ vẫn được kinh nghiệm, ngang với thắng lại màn cũ. Thua màn đã thắng rồi thì không được.
- Rơi item: mỗi màn có bảng rơi và tỉ lệ riêng, các món trong bảng ra đều như nhau. Mỗi trận thắng được
  nhiều nhất một món, một cái; màn tròn 5, 10 thì được tới hai món khác nhau. Lần thắng đầu chắc chắn được đủ số đó, lấy từ đầu bảng.
- Chặn lên màu quá nhanh: vài món bậc thấp chỉ rơi ở màn muộn, vài món bậc cao chỉ rơi chứ không ghép được.
- Thiếu item: bấm ô → nút Tìm → danh sách màn rơi món đó kèm tỉ lệ → vào màn.

**Đã chốt, chưa làm:**
- Màu mở ở level người chơi khoảng 8. Không có tutorial riêng: người chơi được chỉ qua gợi ý lúc thua (xem [FTUE.md](FTUE.md)) hoặc tự tìm thấy qua icon chấm than.
- Độ hiếm của thẻ hiện bằng chữ, vì khung thẻ giờ là màu.
- Màu cho thẻ câu cá; phần thưởng riêng ở B, P, O cho từng con quân.
- Xóa thẻ bị trùng khi màu thay thế được: Armor Up (thành màu của chó melee), Giant Bone (thành skill 2 của chó
  ném xương).
- Tool editor "Generate colors": điền item cho từng thẻ **một lần** theo độ hiếm, xong là chốt, sau chỉ sửa tay.
- Shop đổi item, làm đường thoát khi kẹt đồ.

- **Nấc phụ** trong một màu (B, B1, B2), như Disney Heroes: mỗi nấc là một bước như mọi bước khác, lắp đủ 4 item
  thì lên. Nấc phụ chỉ cho chỉ số; skill chỉ mở và nâng ở màu chính. Nhờ nấc phụ mà lên màu không quá nhanh.
  Số nấc theo Disney Heroes: G +1, B +2, P +4, O +4. Mỗi bước ghi nó thuộc màu chính nào.
  Item nấc phụ lấy cùng bậc với màu chính. Phần chỉ số vĩnh viễn tính theo mỗi bước, kể cả nấc phụ.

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
- Thắng trận không tặng rương.
- Một số màn, không phải màn nào cũng có, rơi mảnh của một thẻ 1★ riêng, chỉ lấy con mà rương đã mở ở tầm cấp đó: thắng lần đầu chắc chắn được 1 mảnh, thắng lại thì có tỉ lệ được 1 mảnh.
- Thua vẫn có phần thưởng nhỏ, trừ khi bỏ trận.

## Liên quan

- Ô deck: xem [BATTLE.md](BATTLE.md#deck).
- Lên cấp người chơi: báo lên cấp, tặng năng lượng, một ít kim cương và vàng; có cấp cho tàu thêm sức chứa thì báo luôn ở đó. Cấp là mốc mở tính năng, và có achievement đạt cấp.
- Năng lượng: bấm Đánh lúc dàn quân xong là mất, thắng hay thua cũng vậy. Bỏ ra trước lúc đó thì không mất. Trận nhiều hiệp chỉ mất một lần.
- Sao màn và skip: thắng 3 sao (nhà không mất máu) thì được skip màn đó.
