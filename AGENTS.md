# Codex trong Adventure

Đọc `CLAUDE.md` ở gốc repo trước khi bắt đầu công việc. Dùng chung quy ước dự án và bảng chọn skill trong mục **Skill** của file đó.

Trước khi sửa file, đối chiếu cả yêu cầu và đường dẫn với bảng. Đọc và áp dụng từng `.claude/skills/<tên-skill>/SKILL.md` phù hợp, kể cả khi nhiều skill cùng áp dụng. Ví dụ, khi sửa Đô đốc, đọc cả `build-admiral` và `build-model`.

Codex tự thực hiện bước này vì hook `PreToolUse` trong `.claude/settings.json` chỉ chạy với Claude. Khi skill nhắc đến công cụ riêng của Claude, dùng công cụ tương đương có sẵn trong Codex và báo rõ bước nào chưa thể kiểm tra.
