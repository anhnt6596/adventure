# Trận đánh

Luật trong trận. Vì sao luật như vậy: [GAME.md](GAME.md). Các con số chỉ để playtest, sẽ cân bằng lại.

## Mở trận

- Đầu trận nào tàu cũng cập bến: camera đứng yên ở góc đánh trận, tàu từ ngoài khung hình tiến thẳng vào. Tàu tới nơi, cuốn buồm hạ ván thì tới lúc dàn trận.
- Riêng trận đầu của game có camera bám theo tàu ([FTUE.md](FTUE.md#3-trận-tutorial)).

## Dàn trận

- Quân địch đã xếp sẵn trên bờ và cuối cầu phía bên nó, người chơi thấy hết trước khi xếp quân mình. Mỗi con địch có thể được đặt để đứng chờ: lớp trước gục hết, hoặc có con đang chờ bị đánh trúng, thì những con chờ mới tiến lên.
- Người chơi xếp quân lên boong trước của tàu rồi bấm **Đánh**. Hai bên cùng lao lên từ đúng chỗ đã xếp và tự đánh; từ lúc đó không điều khiển quân.
- Mình hết quân trước thì thua. Thua là **rút quân**, không phải mất hết: Đô đốc và tàu vẫn còn, về nhà rồi đánh lại. Thua trận thường thì camera quay lại Đô đốc, Đô đốc nói một câu gọi quân về; mỗi Đô đốc có mấy câu riêng xoay vòng, thêm một câu cho lúc địch chỉ còn đúng một con. Nói xong thì phần thưởng, gợi ý nâng cấp và hai nút Về đảo, Đánh lại hiện ngay trên cảnh trận. Trận boss giữ màn hình thua riêng. Hạ hết quân địch thì thắng: quân mình đứng yên tại chỗ, camera tự chuyển sang nhà chính địch, nhà nổ tung. Không có đợt quân.
- Sân là 5 cột × 12 hàng ô vuông: boong 3 hàng, mũi tàu và ván chung 1, cầu 5, bờ 3. Mỗi con chiếm một ô. Mình xếp trên 3 hàng boong; địch xếp trên 2 hàng cuối cầu và 3 hàng bờ. Giữa hai bên trống 4 hàng; trận đầu của game có một con đứng lên trước, giữa cầu.
- Cảnh dựng khớp theo ô: mỗi ô một tấm ván trên boong, một viên đá trên cầu và trên bờ ([hình sân](../ui-mockups/img/battle-board.png)). Cầu và nền đá trước nhà địch giống nhau ở mọi đảo.
- Lan can mũi tàu đổ xuống thành ván nối với cầu ([hình mũi tàu lúc dựng](../ui-mockups/img/battle-bow-gate.png)).
- Trong lúc đánh, mỗi con cũng luôn giữ một ô riêng và giữ trước ô kế tiếp rồi mới bước sang, nên không con nào đè hay đẩy con nào. Người chơi không thấy ô, chỉ thấy quân chạy liền mạch. Gặp con khác chắn thì đi vòng.
- Cận chiến đánh được 8 ô quanh mình. Quanh một con địch hết chỗ thì đi đánh con khác, không còn con nào thì đứng sau chờ.
- Quân chỉ đi trong làn từ boong tàu qua cầu tới nhà địch, rộng bằng cầu.
- Tàu có **sức chứa**: mỗi loại quân chiếm một phần, tổng không vượt quá sức chứa. Ban đầu sức chứa là 3. Địch không có giới hạn sức chứa.
- Danh sách thẻ khi dàn trận là mọi thẻ quân đang có. Mỗi thẻ là một con: xếp lên boong thì thẻ rời danh sách, cất lại thì thẻ trở về.
- Lúc dàn trận camera lại sát khu xếp quân, xoay nhẹ để boong nằm bên trái, địch đứng đầu cầu nằm bên phải, không bị dãy thẻ che. Vẫn kéo màn hình để xem quân địch được. Có nút **Đổi cam**, đổi qua lại giữa góc này và góc nhìn từ trên thấy cả hai bên; ở góc nào cũng xếp quân được. Trận đầu của game không có nút này. Bấm Đánh thì camera chuyển sang nhìn vào cầu, vừa đủ gần để thấy trọn cả hai bên.
- Hai cách xếp, dùng cách nào cũng được: kéo thẻ vào ô; hoặc bấm thẻ rồi bấm ô.
- Quân đã xếp kéo được sang ô khác, hoặc kéo về dãy thẻ để thành thẻ lại. Trong lúc kéo, chỗ cũ còn hình con quân trong suốt.
- Có những trận chia thành 2 đến 5 **hiệp**, mỗi hiệp một đội địch riêng:
  - Hạ hết địch của một hiệp thì quay về màn xếp quân. Quân còn đứng được hồi đầy máu, đứng sẵn ở chỗ cũ và xếp lại được. Quân đã gục thì nghỉ hết trận, người chơi thế thẻ khác vào.
  - Gục hết quân trong một hiệp là thua cả trận. Không còn thẻ nào để thế vào cũng là thua.
  - Vào hiệp mới, camera nhìn từ trên để thấy đội địch mới.
  - Giữa hai hiệp có cảnh hai thủy thủ khiêng cáng đưa con bị thương về đuôi tàu. Chỉ có một cái cáng, đứa thứ hai trở đi bị nắm chân lôi về. Hiệp nào không ai gục thì không có cảnh này. Chạm màn hình để bỏ qua.
  - Trận nhiều hiệp đầu tiên: trước khi đánh hai bên gào qua cầu rủ nhau đánh hai hiệp; hết hiệp đầu hoa tiêu giải thích luật. Chỉ một lần.
- Mỗi hiệp, mỗi Đô đốc chỉ tung kĩ năng **một lần**. Trận không chia hiệp thì một lần cả trận.
- Giữa nền đội hình hiện sức chứa đang dùng trên tổng, ví dụ 4/5.
- Lần xếp gần nhất được nhớ: trận sau quân đứng sẵn như vậy, khỏi xếp lại.
- Ở sảnh, bấm **Đánh** là vào thẳng trận lớn nhất đang mở. Muốn đánh lại trận cũ thì mở bản đồ, chọn trận rồi bấm **Vào trận**.

## Đòn đánh, kĩ năng, nội tại của quân

- Mỗi loại quân có đánh thường, một kĩ năng và một nội tại. Kĩ năng hoặc nội tại có thể trống.
- Kĩ năng dùng **mana**. Đánh trúng được mana, có loại dính đòn cũng được mana. Đầy thì tự tung kĩ năng, mana về 0.
- Được bao nhiêu mana tùy loại thẻ: **Đấu sĩ, Đỡ đòn, Xạ thủ, Pháp sư**.
- Chưa mở khóa kĩ năng thì không hiện thanh mana.
- Kĩ năng và nội tại chỉ mở khi quân lên màu **Xanh lá**. Luật này cho mọi con, cả hai phe. Chưa tới Xanh lá thì chỉ có đánh thường.
- Quân mèo cũng có kĩ năng, theo cùng luật mana. Mèo Liều và Mèo Bóng Bay không có kĩ năng.

### Cún Phang Xương

- Đấu sĩ. Đánh thường: phang một con trước mặt.
- Nội tại: trống.
- Kĩ năng: phang một phát nặng hơn, không kèm hiệu ứng gì khác. Giơ xương quá đầu, khựng lại một nhịp rồi giáng xuống, chỗ trúng tóe tia và rung nhẹ.

### Cún Liệng Xương

- Xạ thủ. Đánh thường: ném xương từ xa.
- Kĩ năng: ném một cú đau hơn, xương nảy tiếp vào đầu tối đa 2 con bên cạnh. Bên cạnh không có con nào thì xương nảy xuống đất trống.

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

Sẽ có nhiều con cùng chức năng nhưng lệch nhau về chỉ số, kĩ năng, nội tại; quân mình còn lệch cả số slot tốn.

Quân mình:

| Quân | Đặc điểm | Sức chứa |
| --- | --- | --- |
| **Đập xương** | Cơ bản, chỉ số tốt | 1 |
| **Ném xương** | Tầm vừa, chỉ số ổn | |
| **Nỏ** | Bắn xa, chậm | 2 |
| **Pháo vồng** | Bắn xa, sát thương to, lan; không nhắm được địch ở gần | |
| **Độc Cô Cầu Bại** | Di chuyển nhanh, đánh nhanh, sát thương to, máu ít | |
| **Chó jelly** | Chết thì tách thành 2 chó jelly nhỏ. Con nhỏ chết là hết, không tách nữa; hình dáng con nhỏ phải cho thấy ngay là nó không tách thêm được | |
| **Chó bác sĩ cục** | Kĩ năng: tự tiêm vào tay, tăng kích cỡ, máu tối đa và sát thương trong một thời gian. Máu tối đa tăng bao nhiêu thì máu hiện tại tăng thêm bấy nhiêu; hết thời gian, máu hiện tại không bị giảm | |
| **Chó đầu bếp** | Hai tay hai dao. Kĩ năng: chém liên tiếp, văng đồ ăn ra vài chỗ quanh đó, ưu tiên chỗ có đồng minh; đồ ăn rơi trúng đồng minh nào thì hồi máu cho con đó. Trong lúc đó đầu bếp cũng tự hồi máu | |
| **Chó thợ gặt** | Một lưỡi hái dài, đánh lan phía trước. Kĩ năng: xoáy lưỡi hái nhiều vòng, chém mọi địch xung quanh | |

**Chó sát thủ** có nhiều con, chia nhiều đẳng cấp và cách chơi. Nội tại của sát thủ đều hỗ trợ di chuyển và sát thương dồn. Khác nhau ở chỗ: con mạnh ở đánh thường, con ở kĩ năng, con đánh lan, con liều chết. Cách tiếp cận địch cũng tùy con.

Quân địch:

| Quân | Đặc điểm |
| --- | --- |
| **Khiên** | Giảm sát thương từ phía trước, với đòn có hướng: đòn cận chiến đánh từ phía trước, đạn bay thẳng như nỏ. Có 2 loại: khiên gỗ (yếu) và khiên thép (mạnh) |
| **Mèo Thoát Xác** (sát thủ) | Chạy nhanh. Kĩ năng: khi đầy mana, đòn kế tiếp trúng nó chỉ gây 1 sát thương; nó tiêu hết mana và hiện ra ngay ở chỗ mới trong một làn khói, về phía kẻ vừa đánh nó, không quá một khoảng cách tối đa. Chỗ cũ để lại một hình nộm rơm đứng yên tại chỗ, máu bằng một phần máu của con mèo; ai đang nhắm con mèo thì chuyển sang nhắm hình nộm |
| **Mèo Liều** | Lính đảo đầu, không có kĩ năng |
| **Mèo Gậy** | Cận chiến. Kĩ năng: đập một phát nặng hơn, như Cún Phang Xương |
| **Mèo Xiêm** | Phóng lao xương cá từ xa. Kĩ năng: lấy đà lâu hơn, ném một phát mạnh hơn vào kẻ địch, xuyên qua và trúng cả những con phía sau |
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

- Mỗi màn đặt một **màu** cho cả phe địch, cạnh cấp của chúng. Màu chỉ mở kĩ năng và nội tại; máu và sát thương do cấp quyết định. Mấy màn đầu địch màu Trắng.
- Quân địch lên cấp dần theo màn: màn sau cao cấp hơn màn trước. Cùng cấp thì cùng một loại quân mạnh như nhau.
- Độ khó lên xuống chứ không tăng đều. Năm màn đầu: màn 1 thắng dễ; màn 2 thắng nhưng mất quân; màn 3 dễ thua lần đầu, xếp lại hoặc nâng cấp thì qua; màn 4 dễ thở hơn và có quân mới; màn 5 khó nhất, đánh hai hiệp.
- Địch đứng thành hai nhóm cách xa nhau, nhóm sau tới sau.

### Hành vi và mục tiêu

- Mỗi thẻ quân có một thứ tự ưu tiên mục tiêu khi có nhiều mục tiêu gần. Người chơi điều khiển kết quả qua việc chọn thẻ, vị trí và thời điểm, không qua điều khiển lính.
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

- Mỗi deck mang **1–3** Đô đốc khác nhau, ở các slot riêng. Deck không có Đô đốc là không hợp lệ. Đầu game người chơi chọn 1 trong 3 Đô đốc khởi đầu (xem [FTUE.md](FTUE.md)).
- Các Đô đốc ngang nhau, không ai là chính. Mỗi con cho một kĩ năng để bấm, có thời gian hồi riêng. Ban đầu có một ghế; ghế thứ hai và thứ ba mở bằng bảng nâng cấp (xem [GAME.md](GAME.md#bảng-nâng-cấp)). Nội tại phải mở khóa mới có.
- Trong bảng kĩ năng, dùng hai nhãn **Nội tại** và **Kĩ năng**.
- Skill không tốn thịt, số lần dùng theo [luật dàn trận](#dàn-trận). Ngoài trận dàn quân thì dùng lại được, chỉ có thời gian init và cooldown.
- Mỗi lần Đô đốc ra chiêu có cảnh quay cận Đô đốc. Người chơi bật tắt được bằng cài đặt "Camera theo chiêu", mặc định bật; riêng trận mở đầu của game thì luôn có. Trong lúc camera theo chiêu, cả trận tua chậm cùng nhịp. Khi tắt thì camera giữ nguyên góc nhìn trận, tốc độ bình thường. Chiêu xong thì camera về thẳng góc nhìn trận, không quay lại chỗ Đô đốc. Chỗ nổ nằm ngoài khung hình thì góc nhìn trận dời tới cho thấy được. Với chiêu của cả ba Đô đốc, camera nhìn thấp và sát Đô đốc lúc bật dậy ra chiêu, nhích nhẹ quanh Đô đốc chứ không đứng im, thấy chiêu vừa bay ra một chút (rồng ra khoảng một phần ba con) thì cắt thẳng về góc nhìn trận, không lướt.
- Skill không nằm trong danh sách thẻ đánh mà ở riêng góc phải màn hình.

### 3 Đô đốc khởi đầu

Mỗi con một hướng chơi. Chi tiết skill chốt khi thiết kế tướng. Mỗi Đô đốc một màu riêng, không trùng nhau. Màu đỏ để dành cho Đô đốc sau.

| Hướng | Đô đốc | Màu | Skill |
| --- | --- | --- | --- |
| Gây sát thương | Bang chủ | Chưa chọn | **Chưởng Rồng** (xem dưới) |
| Khống chế | Bà Sương | Xanh nhạt | **Mưa băng** (xem dưới) |
| Gọi quân | Tù trưởng | Xanh xám | Gọi chó săn đi bốn chân, ban đầu mỗi lần gọi ra 2 con. Mở khóa nâng cấp kỹ năng thì mỗi lần gọi thêm được 1 con. |

### Bang chủ

- Con chó trong vai bang chủ một bang võ hiệp. Tên trong game là tên của mình, không dùng tên Kim Dung.
- Skill **Chưởng Rồng**: nhắm một vị trí trên bản đồ. Bang chủ vừa nhảy vọt lên khỏi ghế vừa vận công, từ trên không vỗ chưởng xuống, rồng lao thẳng từ tay xuống điểm đã chọn, gây sát thương tại đó, không đẩy lùi. Từ tâm ra 2/3 bán kính ăn đủ sát thương, ra tới rìa giảm dần còn một nửa.
  Chạm vào thẻ thì tự nhắm chỗ đông quân địch nhất, tính theo vị trí chúng sẽ đứng lúc rồng tới nơi. Kéo thẻ thì rơi đúng chỗ thả.
- **Nội tại 1**: khi Chưởng Rồng chạm đất, rồng lớn vỡ thành 5 rồng con văng ngẫu nhiên ra xung quanh điểm rơi.
- **Nội tại 2**: định kỳ bắn một rồng nhỏ từ chỗ Bang chủ ngồi về nhà chính đối thủ. Vừa qua mép mái khoang, rồng chọn làn ngẫu nhiên và liệng xuống làn đó. Khi xuống ngang tầm lính, rồng bay thẳng dọc bản đồ. Mỗi khi chạm mục tiêu, rồng gây sát thương. Nếu đòn đó kết liễu mục tiêu, rồng bay tiếp. Nếu mục tiêu sống sót, rồng phát nổ tại chỗ.

### Bà Sương

- Skill **Mưa băng**: Bà Sương vừa đứng dậy vừa xoay một vòng rồi tung chiếc ô lên trời. Ô bung to ra và bay từ phía mình sang phía đối thủ, mưa băng rơi dưới tán ô suốt đường bay, dừng khi mưa chạm nhà chính đối thủ. Quân địch dính mưa bị đóng băng vài giây, số giây tăng theo nâng cấp. Tới nơi, ô thu nhỏ rồi biến mất, hiện lại trên tay bà và bà ngồi xuống.
- Quân địch đang bị đóng băng nhận thêm 100% sát thương (gấp đôi) khi Bà Sương ở cấp 1.
- **Nội tại**: định kỳ bắn một tia băng vào kẻ địch gần cầu nhất, đóng băng nó.

### Tù trưởng

- Skill **Gọi chó săn**: Tù trưởng vừa đứng dậy vừa múa gậy một vòng bên hông, đưa qua đầu rồi quật chĩa xuống gọi luôn (không nhảy), đầu lâu trên gậy phun luồng khói ma thuật xuống hàng ô đầu trên boong. Mỗi chó săn hiện ra trong khói, mỗi con một ô, và là một lính bình thường: tự tiến lên, tự đánh, còn máu thì còn ở lại trận. Chó săn chạy rất nhanh, sát thương to.
- **Nội tại**: định kỳ thả một đám mây mù xuống chỗ đông quân địch nhất. Quân địch trong mây bị làm chậm và mất máu mỗi giây.

### Đô đốc dự kiến

- Đô đốc năng lực trồng cây (màu chưa chọn).
- Đô đốc có skill chính tăng sức cho cả đội (chưa chọn con nào).
