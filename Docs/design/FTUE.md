# Đầu game (FTUE)

Kịch bản trải nghiệm đầu game của người chơi. Tham khảo: đoạn đầu của Disney Heroes rất mượt.

Quy ước chung:
- Hội thoại của người hướng dẫn có thể chen vào bất kỳ đoạn nào, kịch bản không ghi từng câu.
- Khi tutorial chỉ một thao tác, thế giới trong trận **dừng lại** cho tới khi người chơi làm đúng. Mọi thứ bị làm mờ trừ thứ cần bấm. Với thứ kéo thả lên bản đồ, nhấc lên thì bỏ lớp mờ và chuyển sang hỏi chỗ thả; đặt lại thì quay về bước bấm.

## Kịch bản đầu game

### 1. Con tàu trên nước

- Cảnh mở đầu: con tàu đang đi trên mặt nước. Giới thiệu con tàu, chưa giới thiệu đảo (giới thiệu đảo ngay sẽ ngợp).
- Camera đi xuống qua các lớp mây dạt sang hai bên. Lần đầu, hiện lựa chọn English / Tiếng Việt khi mây tách ra. Nhớ lựa chọn và dùng ngôn ngữ đó từ câu thoại đầu tiên.
- Vụ pháo kích mở đường cho cảnh chọn Đô đốc. Xem [mở đầu và lời hứa với bô lão](STORY.md#mở-đầu-và-lời-hứa-với-bô-lão).

### 2. Chọn Đô đốc đầu tiên

Tàu đã có người chỉ huy. Khi thủy thủ hỏi “Đô đốc! Xin hãy ra lệnh!”, người chơi chọn vị chỉ huy ấy là ai. Bỏ qua thoại vẫn phải chọn. Các Đô đốc khác mở như thẻ thông thường, không cần một nhánh truyện chính riêng.

- 3 Đô đốc đứng trên một vòng tròn ở đầu tàu.
- Bấm vào Đô đốc nào thì vòng xoay đưa Đô đốc đó ra trước, thông tin hiện trên đầu.
- Mỗi Đô đốc có **một dòng mô tả**, ví dụ: "tấn công kẻ địch bằng hỏa lực mạnh", "có sức mạnh ma thuật ghê gớm", "thủ lĩnh tinh thần và kỹ năng chỉ huy vượt trội".
- Hình Đô đốc phải gợi được lối chơi để người chơi tự phán đoán. Không nói rõ hết: người chơi biết còn nhiều thứ để khám phá.
- Nút **Chọn**, rồi **Xác nhận**. Đô đốc được chọn unlock luôn.
- Xác nhận xong, lưu ngay lựa chọn. Đô đốc đáp một câu riêng rồi tàu cập bến. Nếu thoát sau khi chọn, vào lại từ trận đầu.

### 3. Trận tutorial

- Tàu cập bến đảo mèo (cảnh mở trận đã có).
- Giữ màn hình sạch khi camera theo tàu cập bến. Trận đầu không hiện Ready/Go. Khi camera ổn định, phát lời hướng dẫn. Đọc xong hoặc bỏ qua thoại thì thanh máu và dãy thẻ trượt vào, đợi thẻ đứng yên mới chỉ thao tác gọi quân.
- Hướng dẫn gọi quân và bấm skill Đô đốc.
- Một kịch bản chung cho cả 3 Đô đốc: chỉ dạy bấm skill. Cả 3 skill đều được thiết kế để dùng được ngay lúc tutorial chỉ tới.
- Phá nhà địch: UI chiến thắng.

### 4. Về đảo

- Cảnh tàu cập cảng đảo vương quốc chó.
- Camera lùi lại để thấy cả hòn đảo to. Đây là lần đầu người chơi thấy đảo.
- Gặp bô lão, thấy nhà sát mép nước và bệ bảo vật trống. Thủy thủ hỏi thăm Đốm và biết nhiều gia đình đã phải rời đảo. Xem hết hoặc bỏ qua lời kể đều lưu mốc `story.homecoming` rồi dẫn tới rương đầu tiên.

### 5. Rương đầu tiên

- Hướng dẫn bấm vào model trên đảo là nơi mở rương (model sẽ design sau).
- Mua rương thường miễn phí. Mở ra thẻ **chó câu cá**, lần này mở là unlock luôn.
- UI chúc mừng unlock thẻ mới. Thẻ mới tự vào deck.

### 6. Trận thứ hai

- Hướng dẫn bấm vào đánh.
- Trong trận: hướng dẫn xây thẻ câu cá trước. Camera focus vào chó câu cá cho tới khi câu được cá.
- Có thịt từ cá thì chỉ dẫn mua chó melee.

### Ghi chú

- Người chơi phải có chó ném xương sớm. Trao qua quà achievement (đạt cấp hoặc hoàn thành stage), chỉ cần cân bằng quà, không thêm tính năng.

## Trigger

Những thứ xảy ra khi đạt điều kiện.

### Lần đầu mang quân tay dài vào trận

- Hiện tutorial kéo quân tay dài thả lên chòi để thành quân thủ thành (luật: [BATTLE.md](BATTLE.md#quân-thủ-thành-trên-chòi)).

### Lần đầu sở hữu nhiều thẻ hơn số ô deck

- Bấm Đánh thì trước trận là màn hình thẻ bài: deck thực chất được chọn ở đây. Trước lúc này người chơi chưa cần quan tâm, thẻ mới tự vào deck.
- Lần đầu số thẻ sở hữu lớn hơn số thẻ được mang: có tutorial chọn thẻ mang vào ở màn này, một lần duy nhất.

### Bấm Đánh mà không đủ năng lượng

- Mũi tên chỉ vào nút cộng ở thanh năng lượng.

### Thua: chỉ điểm nâng cấp

Tính năng cứng, luôn chạy mỗi lần thua, không chỉ lần đầu.

- Màn hình tổng kết khi thua tìm một điểm nâng cấp đội hình **dùng được luôn**, ví dụ:
  - Thẻ đang có trong deck mà chưa lên level max.
  - Có sẵn đồ mà chưa lắp.
  - Đã lắp đủ đồ mà chưa lên màu.
  - Đủ mảnh mà chưa nâng sao (xem [PROGRESSION.md](PROGRESSION.md)).
- Có điểm nâng cấp thì mũi tên chỉ vào nút dẫn tới đó. Không ép bấm.
- Bấm theo thì tới màn nâng cấp, mũi tên chỉ tiếp vào đúng nút (nâng level, lắp đồ, nâng sao). Không ép bấm. Làm xong thì mũi tên tắt.
- Các loại điểm nâng cấp có độ ưu tiên riêng để chọn cái nào. Thứ tự ưu tiên sẽ chốt khi làm thật.
