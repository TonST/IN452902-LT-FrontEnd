# Quy ước Git & Code Review — FoodCaoLanh (IN4211)

## 1. Quy ước nhánh (Branching Strategy)
- `main`: nhánh ổn định sẵn sàng triển khai / demo.
- `feat/<ten-tinh-nang>`: phát triển tính năng mới (vd: `feat/driver-google-maps`, `feat/jwt-refresh-token`).
- `fix/<ten-loi>`: sửa lỗi (vd: `fix/cod-validation`).
- `refactor/<mo-ta>`: tái cấu trúc kiến trúc / áp dụng SOLID & Design Patterns.

## 2. Quy ước Commit Message (Conventional Commits)
Định dạng: `<type>(<scope>): <mô tả ngắn gọn>`
- `feat`: tính năng mới (`feat(auth): add JWT refresh token rotation and Argon2id hasher`)
- `fix`: sửa lỗi (`fix(orders): require COD confirmation before Delivered`)
- `refactor`: tái cấu trúc (`refactor(backend): migrate to 4-layer Clean Architecture`)
- `test`: bổ sung kiểm thử (`test(domain): add AAA unit tests and Moq pattern tests`)
- `ci`: CI/CD & Docker (`ci: add GitHub Actions workflow and .NET 10 multi-stage Dockerfile`)
- `docs`: tài liệu kỹ thuật & sơ đồ (`docs: add IN4211 technical report and roadmap`)

## 3. Quy trình Pull Request & Rebase
1. Đồng bộ nhánh trước khi tạo PR: `git fetch origin && git rebase origin/main`.
2. Giải quyết conflict cục bộ, chạy `dotnet test` và `npm run build`.
3. Mở Pull Request điền đủ mẫu `.github/PULL_REQUEST_TEMPLATE.md` và chờ review tối thiểu 1 thành viên.
