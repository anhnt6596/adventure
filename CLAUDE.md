# Project rules

Game card battle chó vs mèo trên đảo-tàu (Unity). Mục lục docs: [Docs/README.md](Docs/README.md).

## Docs

- **Mỗi chủ đề một file, một bản.** Không tạo bản "V2" song song với bản cũ.
- **Cập nhật = sửa tại chỗ.** Quyết định mới thay quyết định cũ thì viết đè đúng mục đó, không ghi thêm ở cuối, không để lại câu đã bị thay. Design doc viết như luật hiện tại, không kể "trước là X, giờ là Y".
- Lý do đổi (nếu đáng ghi): một mục có ngày trong `Docs/DECISIONS.md`.
- Design doc chỉ ghi điều người dùng đã chốt, không tự thêm đề xuất hay mặc định. Chưa chốt thì ghi vào "Câu hỏi mở" trong `Docs/plan/ROADMAP.md`.
- Design doc chỉ ghi thiết kế, không ghi tên class, field hay "chỗ nối vào code".
- Việc sắp làm nằm trong `Docs/plan/ROADMAP.md`; xong thì xóa khỏi đó.
- Thấy mâu thuẫn giữa các doc: hỏi người dùng bản nào đúng, rồi sửa cho còn một bản.
- `Docs/archive/` đã lỗi thời: không đọc để lấy luật, không sửa.

## Chỗ để đồ

- Design: `Docs/design/` · Kế hoạch: `Docs/plan/` · Art/kỹ thuật: `Docs/art/`, `Docs/tech/`
- Asset game: cùng loại cùng folder, tên theo quy ước, không để lẻ ở gốc `Resources`. Bảng folder và cách đặt tên: [ARCHITECTURE.md](Docs/tech/ARCHITECTURE.md), mục "Assets: folders and names".
- **Làm hay sửa màn đấu, đồ, đồ của quân:** đọc [ITEMS.md](Docs/design/ITEMS.md) trước; xếp đồ rơi theo công thức ở đó rồi chạy `node Tools/Items/check_drops.mjs`.
- Mockup: `Docs/ui-mockups/` · Skill: `.claude/skills/`

## Skill

Trước khi làm, chọn skill theo bảng này và đọc nó trước (hook `.claude/hooks/skill-reminder.js` nhắc lại khi sửa file thuộc skill):

| Việc | Skill |
|---|---|
| **Bắt buộc với mọi session:** viết hay sửa bất kỳ code game nào (`Assets/**/*.cs`): tính năng, cài đặt, sửa lỗi, lưu dữ liệu, UI | `work-at-system-level` |
| Bất kỳ model nào (lính, boss, công trình, tàu, cảnh, đảo), phối màu cho nó, đường đưa mockup vào game, `Tools/Blender/`, `Tools/Mockup/troops/`, `Resources/Models/`, `Figures/` | `build-model` |
| Đô đốc: ngoại hình, tư thế, đồ cầm, bàn, idle, đứng lên ngồi xuống, đưa vào game (`admirals.html`, `admirals.py`, `AdmiralFigure`) | `build-admiral` (và `build-model`) |
| User đưa ảnh tham khảo để dựng hay sửa nhân vật, trang phục, đồ | `figure-from-reference` |
| Cảnh tĩnh (đảo, map, biển): tối ưu, cắt thứ không thấy (`cat-island.html`, `CatIsland.cs`) | `cut-unseen-geometry` |
| Viết hay sửa một skill | description phải nói rõ lúc nào dùng (loại việc, file, lời user hay nói); thêm một dòng vào bảng này và vào hook |

## Code

Áp dụng cho mọi thứ mới vào game, kể cả một hàm nhỏ. Cách làm và bảng "việc gì thuộc hệ thống nào": skill `work-at-system-level`.

- **Không vá.** Nghiên cứu code có sẵn trước, làm ở mức hệ thống, tái sử dụng: dùng luôn → thêm tham số (mặc định giữ như cũ) → thêm phương thức mới cạnh cái cũ → mới làm hệ thống mới.
- **Thứ lặp lại nhiều** (hiệu ứng, đạn, quân) đi qua pool của hệ thống, không tạo rồi hủy liên tục.
- **Trang và popup** đều nằm trên một chồng của `UISystem`; sảnh chỉ là lớp dưới cùng. Back = đóng cái trên cùng; header, tài nguyên, menu là một cái dùng chung, đổi trang chỉ đổi nội dung. Không tự viết lịch sử, cache hay header riêng. Hook `.claude/hooks/ui-check.js` kiểm tra cuối mỗi lượt.
- **UI là khung cứng:** kích thước và vị trí mọi khung, nút, ô cố định theo loại, không đổi theo nội dung hay khi có thứ hiện ra, mất đi. Chữ dài thì co chữ. Luật: [UI_DESIGN.md](Docs/design/UI_DESIGN.md), mục "Fixed frames". Sửa UI thì so mọi trạng thái cạnh nhau trước khi báo xong.
- **UI chỉ có trong Unity Editor** (nút bỏ qua cốt truyện, nút thử) làm bằng `EditorUi`, trong `#if UNITY_EDITOR`, nhìn thô sơ để biết ngay là của editor. Cheat không đặt trên màn hình game mà nằm ở cửa sổ DogvsCat/Cheats.
- **Gặp code vá, trùng lặp, sai tầng:** dễ sửa thì sửa ngay rồi báo; phức tạp thì báo người dùng để quyết, không im lặng bỏ qua.

## Model

- Làm hay sửa bất kỳ model nào, hay đường nào đưa mockup vào game: đọc `.claude/skills/build-model/SKILL.md` trước. Dùng lại đường có sẵn (của tàu, `Tools/Blender/lib.py`), không tự làm đường mới, không tự suy ra hệ trục.
