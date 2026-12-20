# Docs

Mỗi chủ đề có đúng **một** file. Quy tắc giữ docs: xem [CLAUDE.md](../CLAUDE.md).

## design/ — game là gì (luật hiện tại)

| Doc | Nội dung |
| --- | --- |
| [GAME.md](design/GAME.md) | Tổng quan: mục tiêu thiết kế, đảo-tàu, mode chơi, meta |
| [BATTLE.md](design/BATTLE.md) | Luật trong trận: mana, deck, dùng thẻ, gọi quân, chòi, câu cá, Đô đốc |
| [PROGRESSION.md](design/PROGRESSION.md) | Nâng cấp thẻ (level, sao, màu, tiến hóa), mở khóa, phần thưởng |
| [FTUE.md](design/FTUE.md) | Đoạn đầu game: màn giới thiệu, hộp đầu tiên, Level 1, màn thua |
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
| [ARCHITECTURE.md](tech/ARCHITECTURE.md) | Boot flow, DI scopes, modules, conventions |
| `Assets/_Project/Script/Config/CONFIG.md` | Hệ config/ScriptableObject |

## Khác

- [DECISIONS.md](DECISIONS.md): nhật ký vì sao chọn vậy, có ngày. Không phải luật; luật nằm trong design/.
- `ui-mockups/`, [UI_HUB.html](UI_HUB.html): mockup trình duyệt.
- `archive/`: docs lỗi thời (game phiêu lưu 2D cũ, prototype card đầu tiên). Không dùng làm tham chiếu.

## Skill (`.claude/skills/`)

- `build-model`: làm hoặc sửa model 3D, mockup web.
- `cut-unseen-geometry`: cắt hình không ai thấy để giảm tam giác.
