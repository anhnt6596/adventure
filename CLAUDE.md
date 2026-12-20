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
- Mockup: `Docs/ui-mockups/` · Skill: `.claude/skills/`

## Skill

Trước khi làm, chọn skill theo bảng này và đọc nó trước (hook `.claude/hooks/skill-reminder.js` nhắc lại khi sửa file thuộc skill):

| Việc | Skill |
|---|---|
| Bất kỳ model nào (lính, boss, công trình, tàu, cảnh, đảo), đường đưa mockup vào game, `Tools/Blender/`, `Resources/Models/`, `Figures/` | `build-model` |
| Đô đốc: ngoại hình, tư thế, đồ cầm, bàn, idle, đứng lên ngồi xuống, đưa vào game (`admirals.html`, `admirals.py`, `AdmiralFigure`) | `build-admiral` (và `build-model`) |
| User đưa ảnh tham khảo để dựng hay sửa nhân vật, trang phục, đồ | `figure-from-reference` |
| Cảnh tĩnh (đảo, map, biển): tối ưu, cắt thứ không thấy (`cat-island.html`, `CatIsland.cs`) | `cut-unseen-geometry` |
| Viết hay sửa một skill | description phải nói rõ lúc nào dùng (loại việc, file, lời user hay nói); thêm một dòng vào bảng này và vào hook |

## Model

- Làm hay sửa bất kỳ model nào, hay đường nào đưa mockup vào game: đọc `.claude/skills/build-model/SKILL.md` trước. Dùng lại đường có sẵn (của tàu, `Tools/Blender/lib.py`), không tự làm đường mới, không tự suy ra hệ trục.
