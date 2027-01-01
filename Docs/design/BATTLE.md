# Trận đánh

Luật trong trận. Vì sao luật như vậy: [GAME.md](GAME.md). Các con số chỉ để playtest, sẽ cân bằng lại.

## Mở trận

- Đầu trận nào tàu cũng cập bến: camera đứng yên ở góc đánh trận, tàu từ ngoài khung hình tiến thẳng vào. Tàu tới nơi, cuốn buồm hạ ván xong thì quân và thẻ mới hiện, cùng lúc xếp được quân.
- Riêng trận đầu của game có camera bám theo tàu ([FTUE.md](FTUE.md#3-trận-tutorial)).

## Dàn trận

- Quân địch đã xếp sẵn trên cầu, người chơi thấy hết trước khi xếp quân mình. Vào trận là cả đội địch cùng xông lên. Riêng trận mở đầu của game thì địch đứng chờ: lớp trước gục hết, hoặc có con đang chờ bị đánh trúng, thì những con chờ mới tiến lên.
- Người chơi xếp quân lên boong trước của tàu rồi bấm **Đánh**. Hai bên cùng lao lên từ đúng chỗ đã xếp và tự đánh; từ lúc đó không điều khiển quân.
- Mình hết quân trước thì thua. Riêng lúc Đô đốc đang tung kĩ năng thì chưa thua: đợi kĩ năng xong, nếu nó hạ nốt hết địch thì vẫn thắng dù mình không còn con nào. Thua là **rút quân**, không phải mất hết: Đô đốc và tàu vẫn còn, về nhà rồi đánh lại. Thua trận thường thì camera giữ nguyên chỗ đang đứng một nhịp cho ngấm, rồi lướt về Đô đốc, Đô đốc nói một câu gọi quân về; mỗi Đô đốc có mấy câu riêng xoay vòng, thêm một câu cho lúc địch chỉ còn đúng một con. Nói xong thì phần thưởng, gợi ý nâng cấp và hai nút Về đảo, Đánh lại hiện ngay trên cảnh trận. Trận boss giữ màn hình thua riêng. Hạ hết quân địch thì thắng: quân mình đứng yên tại chỗ, camera giữ nguyên chỗ đang đứng cho tới lúc hiện kết quả. Không có đợt quân.
- Sân là 5 cột × 8 hàng ô vuông: boong tàu 3 hàng, ván 2 hàng, cầu 3 hàng. Mỗi con chiếm một ô. Mình xếp trên 3 hàng boong; địch xếp trên 3 hàng cầu. Hai hàng ván là chỗ chuyển tiếp không chắc chắn, không bên nào xếp quân ở đó; riêng trận đầu của game có một con đứng lên trước, trên ván.
- Cảnh dựng khớp theo ô: mỗi ô một tấm ván trên boong, một viên đá trên cầu, và một ô sân bằng một ô đất của đảo. Cầu 3 hàng thì 1 hàng nằm trên đất, 2 hàng trên nước; đầu cầu có gờ 1/3 ô để kê ván. Nhà địch cách hàng mèo cuối đúng 1 ô, chừa chỗ cho mèo trùm bước ra. Cầu giống nhau ở mọi đảo.
- Lan can mũi tàu đổ xuống thành ván nối với cầu ([hình mũi tàu lúc dựng](../ui-mockups/img/battle-bow-gate.png)).
- Trong lúc đánh, mỗi con cũng luôn giữ một ô riêng và giữ trước ô kế tiếp rồi mới bước sang, nên không con nào đè hay đẩy con nào. Người chơi không thấy ô, chỉ thấy quân chạy liền mạch. Gặp con khác chắn thì đi vòng.
- Thanh máu của quân, và thanh mana nếu con đó có kĩ năng, hiện cố định từ lúc đứng trên sân tới lúc gục.
- Mỗi con chọn sẵn ô nó sẽ đứng đánh. Đồng đội tới sau thấy ô đó có chủ thì chọn ô khác và đi vòng từ xa; hai con cùng muốn một ô thì con tới trước được. Con trước vừa bước ra khỏi ô là con sau bước theo luôn.
- Cận chiến đánh được 8 ô quanh mình. Quanh một con địch hết chỗ thì đi đánh con khác, không còn con nào thì đứng sau chờ.
- Quân chỉ đi trong làn từ boong tàu qua cầu tới nhà địch, rộng bằng cầu.
- Tàu có **sức chứa**: mỗi loại quân chiếm một phần (tạm thời con nào cũng chiếm 1), tổng không vượt quá sức chứa. Ban đầu sức chứa là 3, tới cấp người chơi 5 thì thêm 1. Địch không có giới hạn sức chứa.
- Danh sách thẻ khi dàn trận là mọi thẻ quân đang có. Mỗi thẻ là một con: xếp lên boong thì thẻ rời danh sách, cất lại thì thẻ trở về.
- Lúc dàn trận camera đứng yên ở một góc thấy rõ cả hai bên, boong nằm bên trái, địch nằm bên phải, không bị dãy thẻ che. Người chơi không kéo, không phóng to thu nhỏ được. Bấm Đánh thì camera chuyển sang nhìn vào cầu, vừa đủ gần để thấy trọn cả hai bên.
- Hai cách xếp, dùng cách nào cũng được: kéo thẻ vào ô; hoặc bấm thẻ rồi bấm ô. Ô đã có quân thì thế chỗ: con cũ về lại dãy thẻ.
- Dãy thẻ dài hơn màn hình thì vuốt ngang để xem. Mới vuốt mà hướng lên, lệch không quá 60 độ so với thẳng đứng, là nhấc quân và dãy thẻ đứng yên; các hướng khác là vuốt dãy thẻ. Đang vuốt dở mà ngón tay ra khỏi mép trên dãy thẻ thì nhấc luôn con đang nằm dưới tay.
- Quân đã xếp kéo được sang ô khác, hoặc kéo về dãy thẻ để thành thẻ lại: vừa chạm vùng thẻ là hiện thành thẻ.
- Lúc cầm một con, các ô nó vào được hiện lên. Hàng hợp với loại của nó sáng hơn: đỡ đòn hàng trước, đấu sĩ hàng giữa, xạ thủ và pháp sư hàng sau. Đó chỉ là gợi ý, ô nào cũng thả được. Ô đang trỏ tới sáng vàng.
- Trỏ tới ô trống thì con quân vẫn theo tay. Trỏ tới ô có quân thì thấy trước kết quả: kéo quân trên boong thì con kia hiện ở ô cũ của nó, kéo thẻ lên thì ô đó chỉ còn quân của thẻ. Thả tay mới đổi thật.
- Tàu đầy vẫn kéo thẻ mới lên được, lúc đó chỉ các ô có quân hiện lên. Thả vào ô có quân thì thế chỗ con đó. Thả vào ô trống thì bị từ chối: số sức chứa chuyển đỏ, rung nhẹ tại chỗ rồi tan.
- Có những trận chia thành 2 đến 5 **hiệp**, mỗi hiệp một đội địch riêng:
  - Hạ hết địch của một hiệp thì quay về màn xếp quân. Quân còn đứng được hồi đầy máu, đứng sẵn ở chỗ cũ và xếp lại được. Quân đã gục thì nghỉ hết trận, thẻ của nó không hiện ở màn xếp quân nữa, người chơi thế thẻ khác vào.
  - Đô đốc hay mèo trùm bị hạ thì quỳ lại tại chỗ và vẫn chiếm ô đó: quân đi bộ hai bên phải đi vòng, quân bay thì bay qua được.
  - **Hết quân là thua, trừ khi sếp còn ra trận được.** Hai bên cùng gục hết một lúc: ở hiệp chót thì mình thắng; còn hiệp sau thì mình thua; hiệp sau là hiệp sếp đánh nhau thì chưa thua, Đô đốc xuống đánh tiếp. Sếp bên nào còn đang đi xuống thì bên đó chưa tính là hết quân.
  - Vào hiệp mới, camera nhìn từ trên để thấy đội địch mới.
  - Giữa hai hiệp có cảnh hai thủy thủ khiêng cáng đưa con bị thương về đuôi tàu. Chỉ có một cái cáng, đứa thứ hai trở đi bị nắm chân lôi về. Hiệp nào không ai gục thì không có cảnh này. Cảnh chỉ để trang trí: chạy bên mép boong trong lúc người chơi xếp quân, không ai phải chờ.
  - Trận nhiều hiệp đầu tiên: hết hiệp đầu hoa tiêu giải thích luật. Chỉ một lần.
- Đô đốc chỉ tung kĩ năng **một lần cả trận**, trận nhiều hiệp cũng vậy: đã dùng ở hiệp trước thì hiệp sau không còn, chưa dùng thì còn nguyên.
- Giữa nền đội hình có số sức chứa đang dùng trên tổng, ví dụ 4/5: chữ to, mờ, như vẽ trên mặt boong, quân đứng đè lên. Tàu đầy và không cầm con nào thì số ẩn đi.
- Lần xếp gần nhất được nhớ: trận sau quân đứng sẵn như vậy, khỏi xếp lại.
- Ở sảnh, bấm **Đánh** thì hiện popup thông tin của trận lớn nhất đang mở, bấm **Đánh** trong đó mới vào trận. Muốn đánh lại trận cũ thì mở bản đồ, chọn trận rồi bấm **Đánh**.

## Đòn đánh, kĩ năng, nội tại của quân

- Mỗi loại quân có đánh thường, một kĩ năng và một nội tại. Kĩ năng hoặc nội tại có thể trống.
- **Tốc đánh** là số đòn đánh thường trong một giây. Tốc đánh thay đổi được giữa trận; khi đổi thì động tác và lúc đòn trúng nhanh chậm theo.
- Kĩ năng dùng **mana**. Đánh trúng được mana, có loại mất máu cũng được mana. Mana khi mất máu tính theo phần máu mất trên cả cây máu, không theo số đòn, nên đòn rả rích không làm đầy nhanh hơn; mỗi đòn có mức tối đa. Đầy thì tung kĩ năng ngay, chỉ chờ nốt động tác đang dở, không chờ tới nhịp đánh kế tiếp. Kĩ năng nào không cần đánh trúng ai (ăn bánh, to lên, dựng khiên) thì đang đi cũng tung luôn, chưa có địch ở gần cũng được, miễn trận còn địch; kĩ năng cần tầm thì đợi địch vào tầm. Mana nhận thêm từ lúc đầy tới lúc dùng xong kĩ năng, và phần thừa của lần nhận làm đầy cây, được để dành, dùng xong kĩ năng mới cộng vào và hiện lên.
- Mỗi đòn đánh thường trúng được **10 mana**, con nào cũng vậy. Mất hết cả cây máu thì **Đấu sĩ** được **70 mana**, **Đỡ đòn** được **100**, mất ít thì được theo phần; **Xạ thủ, Pháp sư** không được mana khi mất máu. Đây là số quy ước cho con mới, con nào cần thì đặt mức riêng. Bác Sĩ Cục tính là Đỡ đòn; Bang chủ và lãnh chúa Mun tính là Đấu sĩ.
- **Mana chỉ bị trừ khi kĩ năng có tác dụng** (nhát đầu trúng, đạn bay ra), không trừ lúc lấy đà. Cún Phang Xương và Mèo Gậy: xương, gậy to ra là kĩ năng đã tung, mana trừ ngay lúc đó; bị khống chế thì xương, gậy vẫn to, hết khống chế đập tiếp. Mèo Áo Đen: mana trừ ngay lúc vào trạng thái chờ đỡ đòn.
- **Khống chế làm mất kĩ năng**: kĩ năng đã có tác dụng mà bị đóng băng hay choáng thì đứt giữa chừng, phần còn lại mất, mana tích lại từ đầu. Mới đang lấy đà thì chưa tính là đã dùng: đứng khựng ở tư thế đó, mana còn nguyên, hết khống chế thì tung tiếp. Bị đẩy lùi thì không mất. Ngoại lệ:
  - Khiên đã dựng thì vẫn đứng nguyên, không bị mất (Mèo Khiên Gỗ).
  - Bác Sĩ Cục từ lúc thuốc có tác dụng, to lên, tới hết hiệp thì không bị khống chế, không bị đẩy. Trước đó, lúc chuẩn bị tiêm, vẫn bị như mọi con.
- **Chí mạng**: con nào cũng có thể có. Đòn đánh thường trúng tỉ lệ thì đau hơn; kĩ năng không chí mạng, trừ phát bắn xuyên của Cún Bắn Nỏ và Mèo Nỏ. Đòn chí mạng nào cũng lóe sáng và tóe tia vàng ở chỗ trúng; đạn chí mạng to hơn và kéo vệt vàng.
- Chưa mở khóa kĩ năng thì không hiện thanh mana.
- Kĩ năng và nội tại chỉ mở khi quân lên màu **Xanh lá**. Luật này cho mọi con, cả hai phe. Chưa tới Xanh lá thì chỉ có đánh thường. Có kĩ năng, nội tại mở muộn hơn, ở màu ghi riêng cho con đó.
- Quân mèo cũng có kĩ năng, theo cùng luật mana. Mèo Liều và Mèo Bóng Bay không có kĩ năng.

### Cún Phang Xương

- Đấu sĩ. Đánh thường: phang một con trước mặt.
- Nội tại (Xanh dương): trận ban ngày thì tốc đánh +25%.
- Kĩ năng: phang một phát nặng hơn xuống một hình chữ nhật ngay trước mặt, rộng 1 ô, dài 2 ô; địch nào chạm vào đó đều ăn đủ sát thương. Lúc giơ lên tự xoay lệch một chút nếu nhờ vậy trúng thêm được địch, nhưng vẫn phải trúng con đang đánh. Đập trượt thì thôi. Đầy mana là cây xương to ra ngay, dài gấp đôi người, đang đi cũng vậy; đòn kế tiếp là đập đất: giơ xương quá đầu, khựng lại một nhịp rồi nhảy lên đập xuống, xương nằm ngang trên mặt đất một lúc mới nhỏ lại. Bụi và đất tung ra hai bên dọc cây xương, chỗ trúng tóe tia, đất nứt một mảng nhỏ và rung nhẹ.

### Cún Liệng Xương

- Xạ thủ. Đánh thường: ném xương từ xa.
- Kĩ năng: ném một cú đau hơn, xương nảy tiếp vào đầu tối đa 2 con khác, mỗi lần chọn con gần nhất chưa trúng, xa mấy cũng tới, con sau chịu ít hơn con trước 20%. Từ Xanh dương nảy thêm 1 con nữa. Không còn con nào khác thì xương nảy xuống đất trống.

### Cún Bắn Nỏ

- Xạ thủ. Đánh thường: bắn nỏ từ rất xa, chậm mà đau.
- Nội tại: đòn đánh thường có tỉ lệ **chí mạng**.
- Kĩ năng (Xanh dương): bắn một phát mạnh hơn, có thể chí mạng. Mũi tên như bắn thường nhưng kéo vệt dài và bay xuyên qua địch tới hết sân; cứ trúng một con thì con sau chịu ít đi 30%, giảm tới 60% thì không giảm nữa.

## Tài nguyên trong trận

- Tiền trong trận luôn là **thịt**. Thịt không tự hồi; giết địch không ra thịt.
- Thẻ Action tiêu thịt.
- Nguồn thịt: các thẻ cho thịt.

## Deck

| Nhóm | Hoạt động | Ví dụ |
| --- | --- | --- | --- |
| Passive | Nội tại, không cần vị trí | Tự sinh quân, cung độc, thịt đầu trận, buff theo thịt |
| Action | Người chơi chủ động dùng bằng thịt | Viện binh, triệu hồi tức thời, hỏa cầu, hồi máu, cuồng nộ |

- Nhóm thẻ đang thiết kế lại.
- Số thẻ hành động mang theo có giới hạn. Thẻ passive cũ vẫn giữ trong save, không đưa vào bộ bài mới. Nội tại của Đô đốc vẫn hoạt động.
- Cún Giật Cần không dùng trong trận (xem [Khu câu cá](GAME.md#khu-câu-cá)).
- Không trùng thẻ trong một deck.
- Mọi thẻ trong deck luôn nằm trên thanh thẻ: không draw, không shuffle.
- Action tiêu thịt, có thể có cooldown riêng.
- Có cả thẻ sản xuất quân định kỳ lẫn thẻ spawn ngay.
- Không có thẻ xây tháp. Thủ thành bằng quân tay dài kéo lên chòi (xem [Quân thủ thành trên chòi](#quân-thủ-thành-trên-chòi)).

## Cách dùng thẻ

- Cố gắng làm thẻ kiểu bấm thẳng là dùng được ngay.
- Một số thẻ có thể kéo để chọn vị trí, nhưng vẫn nên dùng ngay được bằng một lần bấm.
- Kiểu bấm chọn thẻ rồi bấm chỗ dùng chỉ làm cho trường hợp đặc biệt.
- Chỗ thả không hợp lệ thì báo rõ, và không mất thịt.

## Quân

### Vai trò quân cơ bản

```text
cận chiến  = tiền tuyến vững
tay dài    = sát thương từ phía sau, yếu khi bị áp sát
hộ vệ      = máu trâu, giữ chân địch, đắt hơn, chậm
bầy        = nhanh, đông, yếu, quấy rối và chiếm chỗ
```

Thẻ sau có thể cùng vai trò nhưng phải đổi lấy một điểm yếu hay khả năng mới, không làm thẻ khởi đầu thành vô dụng.

### Danh sách quân (bản nháp)

Các loại cơ bản sẽ có đầy đủ: quân lấy thịt đè người, quân tầm xa, quân đỡ đòn. Bảng dưới chỉ kể những con có nét riêng.

Mỗi quân có một chỉ số sát thương; đánh thường gây đúng 100% số đó, theo loại của quân: vật lý (giáp cản) hoặc phép (kháng phép cản). Kĩ năng tính riêng. Không tách sức mạnh vật lý và sức mạnh phép.

Quân đỡ đòn, của cả hai phe, có sẵn một ít kháng phép (15, tức bớt khoảng 13% sát thương phép); các quân khác không có.

Cái hay của đội hình là các quân hợp nhau: sẽ có những con tăng tốc đánh cho đồng minh, hồi máu, giảm kháng phép của địch... Con nào đánh nhanh quá thì phá game (như con mỗi đòn gây % máu tối đa của địch) thì đồ của nó không cộng tốc đánh.

Một số thẻ có nội tại mạnh lên theo **cảnh của trận**: về đêm, khi mưa, khi nắng, khi có tuyết. Cảnh của trận là cảnh của chapter ([UI_DESIGN.md](UI_DESIGN.md#stage-map)).

Sẽ có nhiều con cùng chức năng nhưng lệch nhau về chỉ số, kĩ năng, nội tại; quân mình còn lệch cả số slot tốn.

Quân mình:

| Quân | Đặc điểm | Sức chứa |
| --- | --- | --- |
| **Đập xương** | Cơ bản, chỉ số tốt | 1 |
| **Ném xương** | Tầm vừa, đánh xa 3 ô, chỉ số ổn | |
| **Nỏ** | Bắn xa, chậm | 1 |
| **Cún Pháo Vồng** | Bắn xa nhất, sát thương to, lan quanh chỗ đạn rơi, bắn chậm. Có địch lại gần trong 3 ô thì ôm đầu trốn, không bắn nữa cho tới khi hết địch ở gần. Xanh lá có kĩ năng bom cháy: đầy mana thì phát bắn kế tiếp nổ như thường rồi để lại một vùng đất nứt cháy vài giây, địch đứng trong mất máu theo nhịp; quân bay và công trình không bị cháy. Xanh dương: đạn thường và bom cháy nổ rộng hơn | |
| **Độc Cô Cầu Bại** | Di chuyển nhanh, đánh nhanh, sát thương to, máu ít | |
| **Cún Thạch** | Đỡ đòn. Kĩ năng: nhún nhảy lên rồi dập cả thân xuống, gây sát thương quanh chỗ dập. Chết thì nổ, văng ra 2 con nhỏ. Con nhỏ chết là hết, không tách nữa; con nhỏ không có kĩ năng, nhìn là biết không tách thêm được | |
| **Chó bác sĩ cục** | Kĩ năng: tự tiêm vào tay, tăng kích cỡ, máu tối đa và sát thương tới hết trận, qua cả các hiệp sau. Kim vừa cắm là có tác dụng ngay. Máu tối đa tăng bao nhiêu thì máu hiện tại tăng thêm bấy nhiêu. Tiêm rồi thì không tích mana nữa, thanh mana ẩn đi. Từ Xanh dương, lúc to thêm 20 giáp và 10 kháng phép | |
| **Chó đầu bếp** | Hai tay hai dao. Kĩ năng: chém liên tiếp 9 nhát, mỗi nhát bằng 0,35 đòn thường, và tự hồi máu. Đầy mana là vào chiêu ngay: chưa có ai trong tầm chém thì lướt nhanh tới địch gần nhất, xa mấy cũng tới. Đang chém dở mà mục tiêu không còn thì cũng lướt như vậy, chém nốt các nhát còn lại. Từ Xanh dương, trong lúc đó còn văng 5 miếng đồ ăn ra xung quanh, nằm lại trên đất 4 giây; đồng minh đang mất máu nào bị bay trúng hoặc đi vào thì ăn, hồi 25% máu đã mất | |
| **Cún Ăn Vặt** | Đỡ đòn cơ bản, máu nhiều, đánh nhẹ và chậm. Tay phải ôm gói bánh trước bụng, tay trái đấm. Kĩ năng: đầy mana là đứng lại ăn ngay, không đợi tới gần địch; dốc gói bánh vào mồm, diễn hơi chậm nhưng hồi rất nhiều máu, máu lên dần suốt lúc ăn; đòn đánh thường ngay sau đó chắc chắn chí mạng. Từ Xanh dương, đang ăn thì chịu ít hơn 50% sát thương | |
| **Cún Thùng Gỗ** | Đỡ đòn, thủ khá, đánh xa 3 ô, đánh nhanh, mỗi phát sát thương nhỏ. Chưa có kĩ năng. Nhút nhát, vào trận là trốn kín trong thùng, thò ống tre qua lỗ thùng thổi phi tiêu; chỉ lúc dàn trận và trên trang thẻ mới đội nắp ngó ra. Đi thì thò chân qua đáy thùng. Thùng cho thêm giáp. Mất 3/4 cây máu thì vỡ thùng. Mốc 3/4 là mốc chặn: còn thùng thì không đòn nào đánh tụt máu quá mốc đó, đòn to mấy cũng chỉ dừng ở mốc. Thùng vỡ thì địch đang nhắm nó mất mục tiêu, phải chọn lại; con chó bên trong đánh tiếp ngay, không còn thùng, mất phần giáp đó tới hết hiệp, có hồi máu cũng không có lại thùng. Xanh lá: phi tiêu trúng ai thì kẻ đó dính độc một số giây; trúng lại chỉ đặt lại thời gian độc về đủ số giây, không cộng dồn. Mỗi phát đánh thường xong thì chọn lại mục tiêu trong tầm, ưu tiên con chưa dính độc (gần nhất); dính hết rồi thì giữ mục tiêu cũ. Xanh dương: còn thùng thì thêm cả giáp lẫn kháng phép | |
| **Lão Chân Gỗ** | Thủy thủ già chân gỗ, vác mỏ neo. Càng gần chết càng dữ. Xanh lá: mất càng nhiều máu đánh càng nhanh, máu dưới một nửa thì thở dốc, phì khói. Xanh dương: bị hạ thì gục xuống một lúc rồi đứng dậy với một phần máu, mỗi hiệp một lần; lúc đang gục không ai đánh được nó. Tím có kĩ năng: bổ mỏ neo xuống đất, rẽ đất thành một đường thẳng 3 ô phía trước, ai đứng trên đường đó đều trúng, như đòn đánh thường của lãnh chúa Mun. Đầy mana thì tầm đánh thành 3 ô cho cú bổ đó; không trúng quân bay | |
| **Chó thợ gặt** | Một lưỡi hái dài, đánh lan phía trước. Kĩ năng: xoáy lưỡi hái nhiều vòng, chém mọi địch xung quanh | |

**Chó sát thủ** có nhiều con, chia nhiều đẳng cấp và cách chơi. Nội tại của sát thủ đều hỗ trợ di chuyển và sát thương dồn. Khác nhau ở chỗ: con mạnh ở đánh thường, con ở kĩ năng, con đánh lan, con liều chết. Cách tiếp cận địch cũng tùy con. Trong phe chó chỉ vài con mang dáng ninja, còn lại là chó làm nghề.

Quân địch:

| Quân | Đặc điểm |
| --- | --- |
| **Mèo Khiên Thép** | Bản mạnh của Mèo Khiên Gỗ |
| **Mèo Khiên Gỗ** | Đỡ đòn: máu trâu, đánh yếu. Nội tại (Xanh lá): thêm giáp. Kĩ năng (Xanh dương): chống khiên. Trong một lúc nó đứng yên, không di chuyển và không đánh thường, trước mặt hiện một tấm khiên ảo trong suốt, là bản phóng to của khiên nó cầm, rộng đúng bằng chỗ nó che. Đòn của quân địch từ phía bên kia đánh qua khiên bị giảm một phần sát thương, che cho cả đồng đội đứng sau |
| **Mèo Áo Đen** (sát thủ) | Chạy nhanh. Vào trận còn thiếu 30 mana nữa là đầy, nhưng cây mana dài hơn con khác. Kĩ năng: đầy mana là sẵn sàng nhảy, đòn kế tiếp trúng nó chỉ gây 1 sát thương; nó biến trong một đám khói rồi lướt vụt thẳng theo hướng đang quay mặt một quãng cố định, để lại vệt khói dọc đường (chỗ đó có quân đứng thì dừng ngắn hơn), rồi tìm mục tiêu mới gần nhất. Chỗ cũ để lại một hình nộm rơm đứng yên tại chỗ, máu bằng 45% máu tối đa của con mèo; ai đang nhắm con mèo thì chuyển sang nhắm hình nộm. Nội tại (Xanh dương): trận ban đêm thì sát thương +25%. Nội tại (Tím): kẻ địch cứ mất 1% máu thì đánh vào đau thêm 1%, không giới hạn |
| **Mèo Liều** | Lính đảo đầu, không có kĩ năng |
| **Mèo Gậy** | Cận chiến. Kĩ năng: đập một phát nặng hơn trúng cả hàng trước mặt, như Cún Phang Xương. Nội tại (Xanh dương): trận ban đêm thì tốc đánh +25% |
| **Mèo Xiêm** | Phóng lao xương cá từ xa. Kĩ năng: xương to lên ngay lúc lấy đà, ném một phát mạnh hơn vào kẻ địch, xuyên qua và trúng cả những con phía sau. Tự ném lệch một chút nếu nhờ vậy xuyên thêm được địch, vẫn phải trúng con đang nhắm. Nội tại (Xanh dương): tốc đánh +15% |
| **Mèo Nỏ** | Bắn nỏ từ rất xa. Nội tại chí mạng và kĩ năng bắn xuyên (Xanh dương), như Cún Bắn Nỏ |
| **Mèo Săn Cá Voi** | Vào trận là đầy mana. Kĩ năng: bắn một móc sắt vào kẻ địch gần nhất, kéo nó về ô ngay trước mặt mình. Trong lúc bị kéo, con đó bất động. Đủ mana mới thấy móc nằm trong nòng súng, chưa đủ thì nòng trống |
| **Mèo bom** | Chết thì nổ |
| **Mèo bóng bay** | Bay, ném xương cá từ xa, không có kĩ năng |

Quân dùng được cho cả hai phe, là động vật không phải chó mèo, kĩ năng dựa theo đặc điểm của con vật:

| Quân | Đặc điểm |
| --- | --- |
| **Chuột chũi** | Đi dưới lòng đất, tới khi có địch trong tầm đánh mới chồi lên đánh. Chọn mục tiêu như quân thường. Ở dưới đất thì miễn nhiễm |
| **Tổ ong** | Đứng yên một chỗ, liên tục thả ong ra đánh. Phải phá tổ thì ong mới hết ra; ong đã ra thì vẫn đánh tiếp |
| **Rùa** | Đi rất chậm, đỡ đòn. Máu thấp thì rụt vào mai: gần như không mất máu nhưng thôi đánh, hồi một ít rồi chui ra |
| **Nhím** | Ai đánh gần thì bị gai đâm lại. Kĩ năng: bắn gai ra xung quanh |
| **Tê giác** | Chiếm 2 ô dọc. Nội tại: đầu trận lao thẳng lên với tốc độ cao, hất văng mọi con cản lối. Lao trượt thì choáng một lúc |
| **Chồn hôi** | Đánh yếu. Kĩ năng: xả đám khói thối, địch đứng trong đó đánh chậm hẳn |
| **Tắc kè hoa** | Đánh bằng lưỡi từ xa. Kĩ năng: tàng hình, địch đang nhắm nó bị mất mục tiêu; một lát sau hiện ra bằng một đòn mạnh |
| **Ếch** | Di chuyển như quân thường, dáng đi là nhảy. Kĩ năng: phóng lưỡi to; địch dính đòn mà máu còn lại dưới một mức % thì bị nuốt luôn. Boss không bị nuốt, chỉ nhận sát thương. Kĩ năng kết liễu được địch thì ếch hồi máu |
| **Hải ly** | Ném rìu về phía trước, rìu trúng mọi địch trên đường bay. Rìu bay xa hơn tầm đánh. Hết rìu thì không đánh được, phải đi tới chỗ rìu rơi nhặt lên mới đánh tiếp. Rìu không bao giờ rơi khỏi cầu hay ra ngoài khu chiến đấu |

### Icon mô tả

- Mô tả quân dùng bộ icon chung. Nội tại nào nhiều con cùng có thì là một nội tại chung, chỉ cần một icon.
- Chỉ số nào cũng có icon, đi kèm con số. Ví dụ tầm đánh 4 ô: icon tầm đánh và số 4.

### Sức mạnh quân địch

- Mỗi màn đặt một **màu** cho cả phe địch, cạnh cấp của chúng. Màu chỉ mở kĩ năng và nội tại; máu và sát thương do cấp quyết định. Ba màn đầu địch màu Trắng, từ màn 4 địch màu Xanh lá.
- Cả chapter 1 địch đều cấp 1, khó dần nhờ đội hình. Cùng cấp thì cùng một loại quân mạnh như nhau.
- Độ khó lên xuống chứ không tăng đều: mỗi chặng ba màn mở nhẹ, chốt khó. Từng màn: [LEVELS.md](LEVELS.md).
- Địch đứng thành hai nhóm cách xa nhau, nhóm sau tới sau.

### Hành vi và mục tiêu

- Mỗi thẻ quân có một thứ tự ưu tiên mục tiêu khi có nhiều mục tiêu gần. Người chơi điều khiển kết quả qua việc chọn thẻ, vị trí và thời điểm, không qua điều khiển lính.
- Trên sân dàn trận, quân thấy cả sân và chọn con **gần nhất**. Chỉ khi hai con xa gần ngang nhau mới chọn con **cùng cột** trước.
- Quân dính độc mất máu đều theo thời gian. Ai dính độc cũng thấy được như nhau: người ngả màu xanh độc, bong bóng xanh bốc lên mỗi lần mất máu vì độc, cạnh thanh máu có biểu tượng giọt độc. Hết độc thì về màu cũ.
- **Tầm đánh tính bằng ô sân**, đếm từ ô mình đứng tới ô địch đứng theo đường thẳng, làm tròn về số ô gần nhất: lên 5 hàng, lệch 2 cột vẫn là 5 ô. Mọi quân cận chiến tầm 1 ô.
- Quân đánh xa dừng ở đúng tầm của nó. Địch đang tự đi tới và bước thêm một ô là vào tầm thì nó đứng chờ, không bước tới nữa.
- Quân địch có hai loại:
  - **Thủ**: đứng quanh công trình được giao, đánh ai vào tầm, không bỏ khu vực đi xa.
  - **Công**: ra khỏi doanh trại, đi đánh mục tiêu theo hành vi riêng. Hành vi phải đủ rõ để người chơi đoán và lợi dụng được.

## Quân thủ thành trên chòi

- Chòi là hai góc mũi tàu, chỗ sàn nâng cao có lan can.
- Quân tay dài (trừ quân bay) có thể kéo lên chòi. Quân đó biến ngay thành quân thủ thành.
- Quân thủ thành tăng 50% tầm đánh, chỉ đứng trên chòi đánh xuống.
- Mỗi chòi có tối đa 2 con đứng. Chòi chỉ có 1 con thì con đó đứng giữa; có 2 con thì đứng hai bên trái phải.
- Trên tàu, đang kéo thẻ quân thì khoảng boong thả được sáng lên; đưa tới đó thì thấy ngay con quân đứng ở chỗ sẽ thả. Thả ở đâu trên tàu cũng được, quân ra chỗ gần nhất của khoảng đó.
- Kéo quân tới chòi còn chỗ thì thấy ngay con đó đứng trên chòi, kèm vòng tầm bắn. Chỉ đúng cả thân chòi, không cần trúng đỉnh.
- Quân trên chòi vẫn có thể bị quân tay dài khác đánh.

## Đô đốc

Đô đốc là con chó ngồi trên ngai của tàu, ở đài chỉ huy thấp giữa tàu, ngay sau lưng quân.

- Mỗi trận mang đúng **một** Đô đốc. Đầu game người chơi chọn 1 trong 3 Đô đốc khởi đầu (xem [FTUE.md](FTUE.md)).
- Các Đô đốc ngang nhau, không ai là chính. Mỗi con cho một kĩ năng để bấm. Nội tại phải mở khóa mới có.
- Trong bảng kĩ năng, dùng hai nhãn **Nội tại** và **Kĩ năng**.
- Skill không tốn thịt, số lần dùng theo [luật dàn trận](#dàn-trận). Ngoài trận dàn quân thì dùng lại được, chỉ có thời gian init và cooldown.
- Mỗi lần Đô đốc ra chiêu có cảnh quay cận Đô đốc. Người chơi bật tắt được bằng cài đặt "Camera theo chiêu", mặc định tắt; riêng trận mở đầu của game thì luôn có. Trong lúc camera theo chiêu, cả trận tua chậm cùng nhịp. Khi tắt thì camera giữ nguyên góc nhìn trận, tốc độ bình thường. Chiêu xong thì camera về thẳng góc nhìn trận, không quay lại chỗ Đô đốc. Chỗ nổ nằm ngoài khung hình thì góc nhìn trận dời tới cho thấy được. Với chiêu của cả ba Đô đốc, camera nhìn thấp và sát Đô đốc lúc bật dậy ra chiêu, nhích nhẹ quanh Đô đốc chứ không đứng im, thấy chiêu vừa bay ra một chút (rồng ra khoảng một phần ba con) thì cắt thẳng về góc nhìn trận, không lướt.
- Skill không nằm trong danh sách thẻ đánh mà ở riêng góc phải màn hình.
- Đô đốc lắp đồ và lên màu như quân. Lên màu thì **cả đội** được thêm một chỉ số, mỗi Đô đốc một loại:

  | Đô đốc | Cho cả đội | Xanh lá | Xanh lá +1 |
  | --- | --- | --- | --- |
  | Tù trưởng | máu | +3% | +4% |
  | Bang chủ | sát thương | +2% | +3% |
  | Bà Sương | mana đầu trận | +3 | +4 |

### 3 Đô đốc khởi đầu

Mỗi con một hướng chơi. Chi tiết skill chốt khi thiết kế tướng. Mỗi Đô đốc một màu riêng, không trùng nhau. Màu đỏ để dành cho Đô đốc sau.

| Hướng | Đô đốc | Màu | Skill |
| --- | --- | --- | --- |
| Gây sát thương | Bang chủ | Chưa chọn | **Chưởng Rồng** (xem dưới) |
| Khống chế | Bà Sương | Xanh nhạt | **Mưa băng** (xem dưới) |
| Gọi quân | Tù trưởng | Xanh xám | Gọi chó săn đi bốn chân, ban đầu mỗi lần gọi ra 2 con. Mở khóa nâng cấp kỹ năng thì mỗi lần gọi thêm được 1 con. |

### Bang chủ

- Con chó trong vai bang chủ một bang võ hiệp. Tên trong game là tên của mình, không dùng tên Kim Dung.
- Skill **Chưởng Rồng**: nhắm một vị trí trên bản đồ. Bang chủ vừa nhảy vọt lên khỏi ghế vừa vận công, từ trên không vỗ chưởng xuống, rồng lao thẳng từ tay xuống điểm đã chọn, gây sát thương tại đó bằng 1,5 lần một đòn đánh thường của Bang chủ , không đẩy lùi. Từ tâm ra 80% bán kính ăn đủ sát thương, 20% ngoài cùng giảm dần còn một nửa. Mặt đất chỗ đó lõm tròn ở giữa, nứt vỡ quanh rìa vùng sát thương.
  Chạm vào thẻ thì tự nhắm chỗ đông quân địch nhất, tính theo vị trí chúng sẽ đứng lúc rồng tới nơi. Kéo thẻ thì rơi đúng chỗ thả.
- **Nội tại**: định kỳ bắn một rồng nhỏ từ chỗ Bang chủ ngồi về nhà chính đối thủ. Vừa qua mép mái khoang, rồng chọn làn ngẫu nhiên và liệng xuống làn đó. Khi xuống ngang tầm lính, rồng bay thẳng dọc bản đồ. Mỗi khi chạm mục tiêu, rồng gây sát thương. Nếu đòn đó kết liễu mục tiêu, rồng bay tiếp. Nếu mục tiêu sống sót, rồng phát nổ tại chỗ.

### Bà Sương

- Skill **Mưa băng**: Bà Sương vừa đứng dậy vừa xoay một vòng rồi tung chiếc ô lên trời. Ô bung to ra và bay từ phía mình sang phía đối thủ, mưa băng rơi dưới tán ô suốt đường bay, dừng khi mưa chạm nhà chính đối thủ. Quân địch dính mưa bị đóng băng 2,5 giây nếu cấp của nó bằng hoặc thấp hơn cấp Bà Sương; cấp nó cao hơn thì thời gian ngắn lại. Tới nơi, ô thu nhỏ rồi biến mất, hiện lại trên tay bà và bà ngồi xuống.
- Quân địch đang bị đóng băng nhận thêm 100% sát thương (gấp đôi) khi Bà Sương ở cấp 1.
- **Nội tại**: định kỳ bắn một tia băng vào kẻ địch gần cầu nhất, đóng băng nó.

### Tù trưởng

- Skill **Gọi chó săn**: Tù trưởng vừa đứng dậy vừa múa gậy một vòng bên hông, đưa qua đầu rồi quật chĩa xuống gọi luôn (không nhảy), đầu lâu trên gậy phun luồng khói ma thuật xuống hàng ô đầu trên boong. Mỗi chó săn hiện ra trong khói, mỗi con một ô, tự tiến lên, tự đánh. Chó săn chạy rất nhanh, sát thương to, máu ít, và chỉ ở lại **5 giây** rồi tan vào khói. Trên đầu nó có một hình tròn vơi dần theo thời gian còn lại; thanh máu to bằng của các quân khác.
- **Nội tại**: định kỳ thả một đám mây mù xuống chỗ đông quân địch nhất. Quân địch trong mây bị làm chậm và mất máu mỗi giây.

### Đô đốc dự kiến

- Đô đốc năng lực trồng cây (màu chưa chọn).
- Đô đốc có skill chính tăng sức cho cả đội (chưa chọn con nào).
