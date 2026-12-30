# ĐT18 – FoodHub – Giao đồ ăn (FoodCaoLanh)

[![FoodCaoLanh CI](https://github.com/OWNER/REPO/actions/workflows/ci.yml/badge.svg)](https://github.com/OWNER/REPO/actions/workflows/ci.yml)

Hệ thống đặt đồ ăn trực tuyến và giao hàng địa phương tại TP. Cao Lãnh, Đồng Tháp — Bài tập lớn học phần **Phát triển phần mềm hướng đối tượng (IN4211)**, Khoa Công nghệ và Kỹ thuật, Trường Đại học Đồng Tháp.

- **Giảng viên hướng dẫn:** ThS. Nguyễn Tuấn Kiệt
- **Kiến trúc:** Clean Architecture 4 lớp (`.NET 10`) + React Clean API (`Axios`, `Zod`, `Vitest`) + PostgreSQL 16 / SQLite + Docker Compose + GitHub Actions CI/CD.

## Quy tắc nghiệp vụ cốt lõi (ĐT18)
- **QT01 (Một quán/đơn):** Mỗi đơn hàng chỉ gồm các món từ một quán ăn duy nhất (`Order.EnsureSingleRestaurant`, `OrderBuilder`).
- **QT02 (Shipper tối đa 2 đơn):** Mỗi tài xế chỉ được giữ tối đa 2 đơn hàng đang xử lý cùng lúc (`Driver.EnsureCanAcceptOrder` + Atomic SQL Lock).
- **QT03 (Mã xác nhận 6 số):** Mỗi đơn tự sinh mã 6 chữ số bảo mật (`DeliveryCode`), chỉ hiển thị cho Khách hàng/Admin; shipper phải hỏi khách và nhập đúng mã 6 số mới được chốt `Delivered` (khóa sau 5 lần nhập sai).
- **QR bàn giao ký số HMAC-SHA256 (15 phút):** Chủ quán xuất mã QR có chữ ký số (`CanIssueQr` policy), shipper quét xác thực tại quán và chặn quét trùng (`409 Conflict`).

## Chạy bằng Docker Compose (khuyến nghị)
```bash
cp .env.example .env
docker compose up --build
```
- **Giao diện Web (4 phân hệ):** http://localhost:5173
- **Backend REST API:** http://localhost:5200
- **Tài liệu Swagger / OpenAPI:** http://localhost:5200/swagger
- **Health Check:** http://localhost:5200/health

## Chạy cục bộ (.NET 10 + Node 20+)
```powershell
# 1. Backend API (cổng 5200 — tự động Migrate & Seed dữ liệu TP. Cao Lãnh)
dotnet run --project backend/FoodCaoLanh.Api

# 2. Frontend React + Vite (cổng 5173)
cd frontend
npm install
npm run dev
```

## Tài khoản mẫu cho từng vai trò
Mật khẩu chung cho toàn bộ tài khoản mẫu (mã hoá Argon2id `64 MB / 3 vòng / 2 luồng`): **`FoodCL#123`**

| Vai trò | Số điện thoại | Tên hiển thị | Ghi chú |
|---|---|---|---|
| **Admin** | `0900000001` | Quản trị viên FoodCaoLanh | Toàn quyền duyệt hồ sơ, Dapper Analytics, khóa TK |
| **Customer** | `0901000001` | Nguyễn Minh Khang | Có sẵn 500.000đ ví nội bộ, 2 địa chỉ tại Cao Lãnh |
| **Restaurant** | `0902000001` | Chủ hệ thống 6 quán Cao Lãnh | Quản lý 6 quán, 42 món, tạo QR bàn giao 15 phút |
| **Driver 1** | `0903000001` | Bùi Trung Tín (`66B1-452.18`) | Đang Online, nhận tối đa 2 đơn cùng lúc |
| **Driver 2** | `0903000002` | Lê Quốc Bảo (`66P1-789.32`) | Đang Online, dùng kiểm thử tranh chấp nhận đơn |
| **Driver (Chờ duyệt)** | `0903000099` | Đặng Hữu Tài | Trạng thái `Pending` — dùng kiểm thử duyệt & chặn `403` |

## Chạy kiểm thử tự động & Độ bao phủ mã (Coverage)
```powershell
# Backend: 47 ca kiểm thử xUnit + Moq + WebApplicationFactory (72.5% Line Coverage)
cd backend
dotnet test FoodCaoLanh.slnx --settings FoodCaoLanh.Tests/coverage.runsettings --collect:"XPlat Code Coverage"

# Frontend: Vitest + React Testing Library
cd ../frontend
npm test
```

## Phân công nhiệm vụ nhóm (3 thành viên)

| STT | MSSV | Họ và tên | Vai trò & Nhiệm vụ phụ trách | Chức năng mở rộng phụ trách |
|---|---|---|---|---|
| 1 | `0024416184` | **Bùi Trung Tín** *(Nhóm trưởng)* | Domain Entities/ValueObjects (`OrderAggregate`, `DeliveryCode`, `OrderBuilder`), Bảo mật JWT/Argon2id/Policy (`AuthService`, `Argon2PasswordHasher`, `JwtTokenService`, `SignedQrService`, `CorrelationIdMiddleware`), Docker & GitHub Actions CI, kiểm thử bảo mật & QT01/QT03 | **MR1:** Xác thực bàn giao 2 lớp (Mã 6 số QT03 + QR ký số HMAC-SHA256 15 phút chống quét trùng) & bảo mật OWASP |
| 2 | `0024417563` | **Võ Văn Toàn** | EF Core `AppDbContext`, Migrations, `EfRepositories`, `EfUnitOfWork`, `AdminService`, `RestaurantService`, `AdminController`, `RestaurantsController`, kiểm thử phân trang & Dapper/Cache | **MR2:** Báo cáo phân tích Dapper Raw SQL tham số hóa (`DapperAnalyticsRepository`) & Cache-Aside (`MemoryCacheService`) |
| 3 | `0024419416` | **Thái Văn Toàn** | `DriverService`, `CustomerService`, `NotificationService`, `WalletPaymentStrategy`, `OrderEventPublisher` (Observer), `LoggingOrderServiceDecorator`, toàn bộ Frontend React (`httpClient` Axios + Auto Refresh + Zod + `DriverAppShell` 2 đơn + `OrderTrackingScreen`), Vitest & kiểm thử QT02 | **MR3:** Frontend Clean API Architecture (Axios Interceptor + RFC 9457 `ApiError` + Zod + Vitest) & App Tài xế ghép tối đa 2 đơn đồng thời + Ví nội bộ hoàn tiền tự động |
