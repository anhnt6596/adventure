# Docs

Mỗi chủ đề có đúng **một** file. Quy tắc giữ docs: xem [CLAUDE.md](../CLAUDE.md).

## design/ — game là gì (luật hiện tại)

| Doc | Nội dung |
| --- | --- |
| [GAME.md](design/GAME.md) | Tổng quan: mục tiêu thiết kế, con tàu, mode chơi, meta |
| [STORY.md](design/STORY.md) | Cốt truyện và các chi tiết gợi mở |
| [BATTLE.md](design/BATTLE.md) | Luật trong trận: dàn trận, kĩ năng quân, thịt, deck, dùng thẻ, chòi, Đô đốc |
| [PROGRESSION.md](design/PROGRESSION.md) | Nâng cấp thẻ (level, sao, màu, tiến hóa), mở khóa, phần thưởng |
| [ITEMS.md](design/ITEMS.md) | Đồ: chỉ số từng món, đồ cho từng vai trò, ghép, công thức xếp đồ rơi cho màn |
| [LEVELS.md](design/LEVELS.md) | Khung một chapter, từng màn: địch, điều mới, truyện |
| [FTUE.md](design/FTUE.md) | Đầu game: kịch bản mở đầu và các trigger |
| [UI_DESIGN.md](design/UI_DESIGN.md) | Giao diện đã chốt |

## plan/ — sắp làm gì

| Doc | Nội dung |
| --- | --- |
| [ROADMAP.md](plan/ROADMAP.md) | Việc tiếp theo, thứ tự prototype, câu hỏi còn mở |
| [UI_PLAN.html](UI_PLAN.html) | Kế hoạch thiết kế UI theo buổi |

## art/ và tech/ — làm thế nào

| Doc | Nội dung |
| --- | --- |
| [RENDER.md](art/RENDER.md) | Render 3D: toon shader, bóng, sương, ngày đêm, thời tiết, nước |
| [MODELS.md](art/MODELS.md) | Quy tắc model 3D, pipeline Blender |
| [ADMIRALS.md](art/ADMIRALS.md) | Đô đốc: ngoại hình, tư thế ngồi/đứng, bàn, idle, đứng lên ngồi xuống, model trong game |
| [MAP_SCENE.md](art/MAP_SCENE.md) | Khung cảnh sau bánh lái ở bản đồ: cách vẽ, chuyển động, công thức màu, thêm cảnh mới, màn hình dài ngắn, đưa vào game |
| [ARCHITECTURE.md](tech/ARCHITECTURE.md) | Boot flow, DI scopes, modules, conventions |

## Khác

- [DECISIONS.md](DECISIONS.md): nhật ký vì sao chọn vậy, có ngày. Không phải luật; luật nằm trong design/.
- `ui-mockups/`, [UI_HUB.html](UI_HUB.html): mockup trình duyệt.
- [reference/disney-heroes/](reference/disney-heroes/README.md): dữ liệu đồ của Disney Heroes, những gì game mình học và cách dùng để mở rộng.
- `archive/`: docs lỗi thời (game phiêu lưu 2D cũ, prototype card đầu tiên). Không dùng làm tham chiếu.

## Skill (`.claude/skills/`)

- `work-at-system-level`: bắt buộc trước khi viết hay sửa code game: tìm hệ thống có sẵn và làm ở đó.
- `build-model`: làm hoặc sửa model 3D, mockup web.
- `figure-from-reference`: từ ảnh tham khảo ra nhân vật khối hoàn chỉnh, tự đối chiếu ảnh trước khi báo.
- `build-admiral`: từ yêu cầu ra đô đốc hoàn chỉnh: sửa mockup, kiểm hai tư thế, xuất model vào game.
- `cut-unseen-geometry`: cắt hình không ai thấy để giảm tam giác.
