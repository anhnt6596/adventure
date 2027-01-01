# Kế hoạch

Việc sắp làm và câu hỏi còn mở. Xong việc nào thì **xóa** khỏi đây (git giữ lịch sử), luật đã chốt thì ghi vào design doc.

## Đang làm / làm tiếp

0. **Lối đánh dàn trận** ([BATTLE.md](../design/BATTLE.md#dàn-trận)). Còn lại:
   - **Tối 01/01/2027: xếp lại quân.**
   - **03/01/2027: chỉnh các ô tài nguyên (năng lượng, vàng, kim cương) ở header**, đang bé quá.
   - **03/01/2027: nghiên cứu bố cục sảnh**: đưa cụm thông tin người chơi từ góc dưới trái lên góc trên trái, chỗ bên dưới làm bộ điều khiển làng.
   - **03/01/2027: bỏ sao của màn, đổi sang trận Perfect** ([PROGRESSION.md](../design/PROGRESSION.md)). Code đang chạy tạm 3 sao theo số quân gục, phần đếm quân gục dùng lại được. Phải sửa:
     - Màn thắng: bỏ 3 ngôi sao, trận Perfect thì đóng dấu HOÀN HẢO.
     - Bản đồ, bánh lái và popup trận: màn đã Perfect có huy hiệu nhỏ; chapter đếm số màn Perfect (ví dụ 5/9) thay cho số sao.
     - Skip: điều kiện và câu nhắc "Cần 3 sao để skip".
     - Lưu tiến độ: save cũ đang giữ số sao của từng màn. Nút cheat "3 stars on every won level".
     - [UI_DESIGN.md](../design/UI_DESIGN.md): các mục bản đồ, popup trận, màn thắng còn ghi sao.
   - **28/12/2026: cân bằng chapter 2**, đang chạy cấp địch 6 / 8 / 10.
   - **28/12/2026: chơi lại từ đầu, xem tiến trình vàng và kinh nghiệm** theo mức mới ([PROGRESSION.md](../design/PROGRESSION.md)): vàng có còn thừa không, có đủ mua rương khi giá rương tăng dần không, lên cấp có đều không.
   - **27/12/2026: màn 1-9, trận trùm.** Hiệp ba với lãnh chúa Mun và Bang chủ đã vào game ([LEVELS.md](../design/LEVELS.md)), chưa chơi thử trong Unity. Còn lại: dáng đánh của Tù trưởng và Bà Sương (chọn họ thì hiện vẫn ngồi ghế); đảo hai, ba chúa đấu một Đô đốc; câu 17 bên dưới.
   - Chơi thử sân mới và camera mới ở trận đầu, màn 1 đến 5; chỉnh góc camera bằng mắt.
   - **Chỉnh từng đảo mèo theo sân mới**, làm sau khi chốt cỡ và vị trí nhà chính (chờ tới vòng có boss): chừa chỗ cho cầu to ra (bờ, đá, cây sát cầu) và chỗ cho nhà chính. Rà mọi đảo.
   - Gỡ nốt phần vật lý va chạm mà trận dàn quân không cần nữa.
   - Làm các quân trong [danh sách bản nháp](../design/BATTLE.md#danh-sách-quân-bản-nháp).
   - Bộ [icon mô tả](../design/BATTLE.md#icon-mô-tả) cho chỉ số và nội tại chung.
   - Kĩ năng và nội tại của Cún Giật Cần, Cún Phù Thủy; nội tại của Cún Liệng Xương.
   - Bậc màu cho các thẻ (mới có Cún Phang Xương). Thẻ chưa có bậc màu thì kĩ năng tạm mở sẵn; có rồi thì mở theo màu.
   - Màn hình thua trận boss dùng hình lui quân thay cho hình con tàu tả tơi. Cảnh rút quân trong trận chưa chốt cách làm.
   - **Đo tổng lực một trận** của hai bên, vẽ đường cong sức mạnh qua các màn, chọn màn nào làm tường khó. Dùng để cân bằng cho nhanh.
   - Đo thời gian vào trận trên điện thoại.
   - **Ánh sáng trận theo chapter**: xem trong Unity, nhất là quân có nổi rõ trong mưa đêm không. Còn thiếu ánh sáng trận cho hoàng hôn, cực quang, núi lửa.
   - **Chơi thử màn 1-1 tới 1-8 mới và chapter 2** trong Unity: độ khó, ghế trống, góc camera nhìn ngai. Thoại chapter 2 chưa có. Rồi thiết kế chapter 3 trở đi.
   - **27/12/2026: đánh giá lại màn 1-1 tới 1-8 và chỉnh quà từng màn**, để tăng tiến của chapter đầu hấp dẫn và rõ. Làm cùng màn 1-9. Tính cả trận Perfect.
   - **27/12/2026: người dùng viết thoại chapter 1.** Hiện chỉ màn 1-9 có mấy câu tạm trước hiệp sếp, chờ bản này. Làm chau chuốt từ đầu, văn Bắc: chó tới khiêu chiến, hai bên khích nhau ("bọn tao sợ à"), mèo thua thì vẫn gân ("ghê phết, nhưng bọn tao chưa thua đâu, dám đánh tiếp không"). Cái gì nhìn thấy được thì không nói ra.
   - Xong chapter 1 thì cho vài người chưa biết game chơi thử, chỉ ngồi nhìn, không giải thích.
1. **Thiết kế và cân bằng đoạn đầu game** ([FTUE.md](../design/FTUE.md)). Dựng cảnh theo [danh sách bên dưới](#cảnh-cần-dựng).
   - **Thống nhất lưu tiến độ FTUE.** Rà soát các cờ hoàn thành trong `CardCollection` và cơ chế lưu từng bước của `TutorialService` để mỗi mốc chỉ có một nơi quản lý. Kiểm tra với save cũ và khi thoát giữa chừng rồi vào lại để tránh lặp hướng dẫn đã xong, bỏ sót bước hoặc nhận thưởng trùng.
2. **Quân trên chòi**: chờ câu hỏi mở 11. **Khu câu cá**: cho câu được mảnh trang phục, chờ câu hỏi mở 14.
3. **Skill Đô đốc đầu tiên** theo [BATTLE.md](../design/BATTLE.md#đô-đốc). Chờ người dùng ra lệnh bắt đầu.
4. **UI**: theo [UI_PLAN.html](../UI_PLAN.html), mỗi buổi một nhóm nhỏ.
   - **26/12/2026: thiết kế lại vòng quay, popup kim cương, năng lượng và tiền** (mockup trước, rồi vào game).
   - **Khung cảnh bản đồ trong game** ([MAP_SCENE.md](../art/MAP_SCENE.md)): xem 10 cảnh trong Gallery (tab "Map scenes") và so với demo ở 4:3, 16:9, 19.5:9; đo độ mượt mưa, tuyết, cực quang trên điện thoại. Chapter 8, 12 chưa chọn cảnh, đang là nắng.
   - Màn hình game chính: lobby với đảo vương quốc chó xoay, khuôn trang (tiêu đề trang, tiền tệ).
   - **Làm lại một lượt UI đánh trận**: trong trận, thắng thua. Đã muốn có:
     - Hết một trận có nút đánh ngay trận mới, không phải về đảo.
   - Đưa các đảo mèo từ Gallery vào trận, thay đảo cũ còn sàn ô xây.
   - Mockup bấm được cho chuỗi lên màu, có nút quay lại.
   - **Port lại UI từ mockup** theo luật kích thước trong [UI_DESIGN.md](../design/UI_DESIGN.md) (nút và khung có cỡ cố định, không co giãn theo nội dung). Bản port hiện tại chép máy móc từng màn, nên cùng loại nút mà mỗi màn một cỡ. **Quyết định mới đã làm trong game thì giữ nguyên**, mockup cũ hơn thì cập nhật mockup theo game, không kéo game về bản cũ. Làm lần lượt:
     0. **Lập danh sách chỗ game khác mockup**, chia hai loại: quyết định mới (giữ, cập nhật ngược vào mockup) và port lệch (sửa game).
     1. **Bộ dùng chung (Kit):** chốt vài cỡ nút và cỡ khung, bỏ kiểu nút rộng theo chữ, khung cao theo ruột. Chữ dài thì thu nhỏ chữ, danh sách dài thì cuộn. Chỗ nào theo màn hình (nền, trang full màn, thanh trên và dưới) thì ghi rõ là theo màn hình.
     2. **Bỏ cỡ nút đặt riêng ở từng màn**, chuyển về cỡ của Kit: nút gợi ý lúc thua, popup trận, sảnh, nạp năng lượng, vòng quay, cửa hàng, nhiệm vụ, chi tiết đồ, trang thẻ, trang đô đốc (danh sách còn nợ nằm trong hook `ui-check.js`).
        - Cỡ chữ cũng vậy: trang thẻ và bong bóng đã theo thang cỡ chữ chung ([UI_DESIGN.md](../design/UI_DESIGN.md), mục "Text sizes"), các màn còn lại đổi dần; số cỡ riêng còn nợ của từng file nằm trong `ui-check.js`.
     3. **Khung còn cao theo ruột:** popup chung, nạp năng lượng, vòng quay, thoại chọn, bảng bản đồ, menu thẻ.
     4. **HUD trận:** thêm tiếng "è" nhẹ lúc từ chối quân vì tàu đầy, người dùng chọn tiếng trước; đưa kích thước đang đặt trong code về stylesheet.
     5. Từng màn đặt cạnh mockup, so ở 16:9, 19.5:9 và 4:3, cả tiếng Việt lẫn tiếng Anh. Lệch thì sửa ở Kit trước, ở màn sau.
5. Xóa thẻ Giant Bone, thành skill 2 của chó ném xương ([PROGRESSION.md](../design/PROGRESSION.md)).
6. **Thiết kế lại hệ thẻ**: thẻ Setup và thẻ xây tháp đã bỏ.
7. **Dọn nốt bộ bài còn sót**: chỗ sửa bộ bài trong trang Thẻ và gợi ý "thêm thẻ vào bộ" khi thua.
8. **Design lại lính chó.** Đang có trong game: Cún Phang Xương, Cún Liệng Xương, Cún Giật Cần, Cún Phù Thủy, Cún Bắn Nỏ, Cún Đầu Bếp, Bác Sĩ Cục, Lão Chân Gỗ, Cún Thạch, Cún Pháo Vồng (có bom cháy; nội tại chưa có), Cún Thùng Gỗ (chưa có kĩ năng; Tím, Cam có gì: chưa chốt). Cún Nện Đất, Cún Thợ Gặt, Độc Cô Cầu Bại tạm khóa (không rơi trong rương), chờ design lại. Cún Thạch: về sau, màu cao thì cú dập đẩy lùi địch một chút. Các lính chó còn lại phải design lại. Thẻ cũ đã xóa; code và hình còn sót của chúng dọn dần. Xem và duyệt trên [troops.html](../ui-mockups/troops.html).
9. **Cho người chơi đổi hoa tiêu.** Đang dùng Cô Áo Mưa. Sáu mẫu để đổi: Cô Ngủ Gật, Tiểu Thư Xù, Cụ Râu Bạc, Nhóc Loa To, Thầy Gió, Lão Chột, xem trên [troops.html](../ui-mockups/troops.html).
10. **Hình trên thẻ quân: vẽ art**, thay ảnh chụp từ model. Làm sau.
11. **Chó khiên**: bản chó của Mèo Khiên Gỗ ([BATTLE.md](../design/BATTLE.md)), cùng kĩ năng chống khiên đứng yên. Người chơi xếp nó đứng hẳn phía trước để ăn đòn lấy mana rồi bật khiên. Làm sau, chưa cần sớm.
12. **28/12/2026: chế độ phụ**, sau khi cân bằng chapter 2: **trồng cây** ([GAME.md](../design/GAME.md#ruộng-và-thẻ-nông-dân), câu 19 bên dưới). Truy Quét đã vào game, còn câu 22 bên dưới.
13. **Lính chó nữ tính, kiểu hỗ trợ (buff)**: vài con trông nữ tính một chút; đội chó chưa có quân buff nào. Mỗi con một trường phái riêng. Con đầu tiên: **chó tiên cá đánh đàn hạc thiên thần**, kĩ năng: tiếng đàn buff cả vùng tròn bán kính 1,5 ô quanh cô, đồng đội trong vùng được cộng tốc độ đánh trong một lúc và hồi chút máu; không cộng mana. Ngoại hình: nửa trên là chó, nửa dưới đuôi cá, tóc dài, một tay ôm đàn một tay gảy. Lơ lửng hơi cao, đuôi cuộn dưới thân: bản nháp đang đặt thế, chưa chốt. Bản nháp xem ở troops.html; lượng tốc độ đánh, lượng máu và số giây: để lúc cân bằng.

## Cảnh cần dựng

Theo [STORY.md](../design/STORY.md). Mỗi dòng là một đoạn người chơi nhìn thấy, không bắt buộc tách thành Unity Scene riêng.

| Đợt | Cảnh | Hình ảnh và điểm chuyển cần kiểm tra |
| --- | --- | --- |
| Đầu game | 03 · Cập đảo mèo | Nối vào cảnh cập bến có sẵn, chuyển từ thoại sang hướng dẫn dàn trận và dùng skill. Thắng trận thì về cảng. |
| Đầu game | 04 · Lần đầu về nhà | Từ ngoài khơi vào, bay quanh đảo, về cảng. Bô lão, nhà sát nước, bãi đá ngập, chuyện lãnh chúa Mun. Bệ trống chỉ lướt qua. Kết thúc tại hướng dẫn rương đầu tiên. |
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
2. **Thứ tự gợi ý khi thua** ([FTUE.md](../design/FTUE.md)): đang chạy thử theo thứ tự mở thẻ, lắp đồ, lên màu, nâng sao, ghép đồ, nâng level, thêm thẻ vào bộ. Giữ hay đổi?
3. **Deck**: baseline 10 thẻ, nhưng ô deck có sẵn 4 rồi mở dần. 10 là mức tối đa hay mức baseline để playtest?
4. **Chưởng Rồng của Bang chủ** thay Đô đốc hỏa lực: còn giữ luật cũ của hỏa lực không (bấm nhắm địch đi xa nhất, kéo tay chọn chỗ, không có địch thì đánh nhà chính, thay thẻ thả bom)? Bang chủ màu gì? Đô đốc hỏa lực (cam) và boss mèo Cái Bang còn trong game không?
5. **Mini game trên đảo**: phần nào của đảo có trò gì, làm phần nào trước? Quà xịn lần đầu trong ngày tính riêng từng trò hay chung cả đảo, mỗi lần bao nhiêu?
6. **Sát thương lên địch bị đóng băng**, chọn một: (a) tỉ lệ thuộc về từng Đô đốc hay kỹ năng, nhiều nguồn cùng đóng băng một con thì lấy tỉ lệ cao nhất; (b) đóng băng luôn nhận gấp đôi sát thương, tăng cấp chỉ tăng thời gian đóng băng.
7. **Nội tại Đô đốc**: điều kiện mở khóa là gì?
8. **Khi nào kể chuyện bảo vật**: bô lão nói về ngày mèo cướp bảo vật và 12 mảnh ở mốc nào? Giai đoạn 1 (lãnh chúa Mun) gồm bao nhiêu màn, thắng Mun có lấy được mảnh nào không?
9. **Chó săn của Tù trưởng**: từ 2 con ban đầu, con tiếp theo mở khóa bằng gì: cấp Đô đốc, màu thẻ, hay cách khác?
10. **Bảng nâng cấp** ([GAME.md](../design/GAME.md#bảng-nâng-cấp)): hình cây (đề xuất: vài trục thẳng, rẽ đôi rồi gộp, chỗ rẽ chọn 1 và đổi lại được; hay nâng được hết)? Trận lớn (thắng lần đầu cho điểm nâng cấp) là trận nào: trận boss, hay cứ mỗi mấy màn một trận? Ô deck mở dần (câu 3) mở bằng bảng này hay cách khác? Node khác: số thịt nhảy lên boong mỗi phút, nhà tự hồi máu, nhà bắn trả, thêm chỗ đứng chòi, thêm chòi, thẻ đầu trận miễn phí.
11. **Dàn trận và phần cũ**: thịt, thẻ Action, chòi, các mode Tử thủ, Phá trước hạn còn vai trò gì? [BATTLE.md](../design/BATTLE.md) và [GAME.md](../design/GAME.md) vẫn ghi luật cũ của các phần này. Cá tự nhảy lên boong cho thịt còn giữ không?
12. **Dàn trận, luật nhỏ**: Mỗi loại quân chiếm bao nhiêu sức chứa, sau cấp 5 thì tăng sức chứa bằng cách nào? Thẻ bầy ra mấy con một ô? Boss chiếm mấy ô? Có cần 4 hàng để quân sau lên tiếp không? Hai bên đánh mãi không xong thì sao?
13. **Mở khóa kĩ năng của quân** bằng gì? Đang chạy thử: lên màu xanh lá.
14. **Khu câu cá** ([GAME.md](../design/GAME.md#khu-câu-cá)): "Mảnh trang phục" là đồ lắp cho thẻ hay trang phục đổi hình?
15. **Quân động vật** ([BATTLE.md](../design/BATTLE.md#danh-sách-quân-bản-nháp)): **Voi** và **Lười** chơi thế nào cho vui (voi sợ quân tí hon, lười đánh chậm mà đau: chưa đủ vui)? **Hải ly**: rìu bay tới mép cầu hay mép khu chiến đấu thì dừng và cắm lại ở đó (bản nháp đang làm vậy), hay cách khác?
16. **Mèo Áo Đen** ([BATTLE.md](../design/BATTLE.md#danh-sách-quân-bản-nháp)): hình nộm rơm có tự mất đi không (đang chạy thử: mất theo khi con mèo chết), có được đứng nhiều hình nộm cùng lúc không (đang chạy thử: được)?
17. **Trận trùm 1-9**: Đô đốc hay mèo trùm gục thì có xong trận luôn không (đang làm: không, bên nào hết quân mới thua)?
18. **Bộ ba chó rô bốt**: một con tay dài bắn laze, một con tay ngắn siêu trâu, một con đấu sĩ. Lối đánh chưa chốt, đang đề xuất: **Laze** chiếu càng lâu vào một con càng đau, đổi mục tiêu thì tính lại, kĩ năng quét tia đốt cả hàng, yếu khi bị bầy vây; **con trâu** đấm chậm và nhẹ, kĩ năng dậm chân kéo địch xung quanh sang đánh mình, lúc đó giáp dày lên; **đấu sĩ** đấm liên hoàn, kĩ năng phóng nắm đấm đẩy lùi địch rồi thu về, không tự hồi máu. Dáng đề xuất: rô bốt chắp vá từ đồ trên tàu, chết thì rã ra ốc vít; làm con Laze trước. Có đủ ba thì ghép thành rô bốt khổng lồ không?
19. **Thẻ Nông Dân** ([GAME.md](../design/GAME.md#ruộng-và-thẻ-nông-dân)): thẻ mấy sao, rương ra từ cấp nào, có phải thẻ Hậu phương không? Nâng thẻ thì được gì? Có mấy ô ruộng trồng cùng lúc? Danh sách hạt: mỗi loại lớn bao lâu, ra bao nhiêu, rơi ở màn nào? Chín mà chưa thu thì có hỏng không?
20. **Thẻ mở vòng quay may mắn** ([GAME.md](../design/GAME.md#vòng-quay-may-mắn)): đang để tạm 2★, rương ra từ cấp người chơi 7, có chịu không? Nâng sao thì được gì (đang chưa được gì)? Chưa có thẻ thì chỗ vòng quay trên đảo trông thế nào (đang để vòng quay đứng không, bấm vào ra thẻ)?
21. **Hiệu ứng xé đất** (rãnh mở ra, hai mép lật lên, đất văng) đã làm sẵn, để dành cho một con cầm rìu: con nào?
22. **Truy Quét** ([GAME.md](../design/GAME.md#truy-quét)): mỗi lần đánh bắt đầu từ round 1 hay từ round cao nhất đã qua? Thua một round là hết lần đó? Xem quảng cáo một lần được cả 2 lượt, hay mỗi quảng cáo một lượt? Bỏ qua có tốn lượt không, quà bằng đánh lại cả 10 round không? Mỗi round mới cho bao nhiêu mảnh, đồ bậc mấy, bao nhiêu kim cương? Game đang làm: đánh từ round 1, thua là hết lần đó, mỗi quảng cáo một lượt, Bỏ qua tốn một lượt và cho như đánh lại cả 10 round; quà mỗi round và cấp mèo mỗi vòng là số đặt tạm trong config.
23. **Khí cầu trên đảo nhà** sẽ dẫn đến tính năng nào? Hiện bấm vào không mở gì.
