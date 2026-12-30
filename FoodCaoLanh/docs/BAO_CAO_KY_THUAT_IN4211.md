# Báo Cáo Kỹ Thuật Đồ Án FoodCaoLanh — Đối Chiếu Đủ 12 Chủ Đề Roadmap IN4211

**Môn học:** Phát triển phần mềm hướng đối tượng (`IN4211`) — **Trường Đại học Đồng Tháp**  
**Dự án:** **FoodCaoLanh** — Hệ thống Đặt & Giao Đồ Ăn Địa Phương tại TP. Cao Lãnh, Đồng Tháp  
**Nền tảng:** `.NET 10` (ASP.NET Core 10 Clean Architecture 4 lớp) + `React 18` + `PostgreSQL 16` / `SQLite` + `Docker` + `GitHub Actions`

---

## 1. Bảng Đối Chiếu 12 Chủ Đề Roadmap IN4211

| # | Giai đoạn | Chủ đề Roadmap | Hiện thực thực tế trong FoodCaoLanh | Vị trí mã nguồn |
|---|---|---|---|---|
| **1** | Nền tảng | **Nền tảng OOP và C# (.NET 10)** | Nâng cấp toàn bộ 5 project lên `net10.0`; `BaseEntity` (Inheritance), `IAuditableEntity` (Abstraction), đóng gói luật nghiệp vụ trong `Order`, `Wallet`, `Coupon`, `Driver`, `User` (Encapsulation & Polymorphism), Composition over Inheritance | `backend/FoodCaoLanh.Domain/` |
| **2** | Nền tảng | **Phân tích và mô hình hoá** | 18 bảng CSDL chuẩn hoá; 4 **Value Objects** bất biến (`GeoCoordinate` kèm Haversine, `Money`, `PhoneNumber`, `OrderCode`); sơ đồ Class Diagram & Sequence Diagram | `backend/FoodCaoLanh.Domain/ValueObjects/ValueObjects.cs` |
| **3** | Nền tảng | **Git và GitHub** | `.gitignore` chuẩn .NET 10 + Vite, `.github/PULL_REQUEST_TEMPLATE.md`, `CONTRIBUTING.md` (Conventional Commits, Branching, Rebase & Code Review), lịch sử commit theo giai đoạn | `.gitignore`, `CONTRIBUTING.md`, `.github/PULL_REQUEST_TEMPLATE.md` |
| **4** | Thiết kế | **Nguyên lý SOLID** | **S** (tách mỗi service/controller/entity 1 file), **O** (`IDiscountStrategy`, `IShippingFeeStrategy`, `IPaymentStrategy`), **L** (mọi strategy/repository/observer thay thế chuẩn xác), **I** (`IReadRepository<T>`, `IWriteRepository<T>`, `IPasswordHasher`, `ISignedQrService`), **D** (Application/Domain phụ thuộc abstraction, Infrastructure implement) | `backend/FoodCaoLanh.Application/Interfaces/` |
| **5** | Thiết kế | **Design Patterns** | **Factory** (`DiscountStrategyFactory`, `PaymentStrategyFactory`), **Strategy** (`FixedDiscountStrategy`, `PercentDiscountStrategy`, `TieredDistanceShippingStrategy`, `CodPaymentStrategy`, `WalletPaymentStrategy`), **Observer** (`OrderEventPublisher`, `NotificationOrderObserver`, `StructuredLoggingOrderObserver`), **Decorator** (`LoggingOrderServiceDecorator`), **Builder** (`OrderBuilder`) | `Domain/Patterns/DomainPatterns.cs`, `Application/Patterns/ApplicationPatterns.cs` |
| **6** | Thiết kế | **Kiến trúc phần mềm** | **Clean Architecture 4 lớp** (`FoodCaoLanh.Domain` → `FoodCaoLanh.Application` → `FoodCaoLanh.Infrastructure` → `FoodCaoLanh.Api`) + DI & IoC Container (`AddApplicationLayer`, `AddInfrastructureLayer`) | `backend/FoodCaoLanh.slnx` |
| **7** | Xây dựng | **REST API với ASP.NET Core** | **Controller-based API** (`[ApiController]` với 8 controllers), **Swagger / OpenAPI** kèm XML docs & Bearer Auth, **DTO & Validation** (`DataAnnotations`), **Phân trang** (`PagedResult<T>` tại `/api/restaurants/paged` & `/api/admin/order-logs/paged`), **ProblemDetails (RFC 9457)** (`application/problem+json`) | `backend/FoodCaoLanh.Api/Controllers/`, `Middleware/ApiMiddlewares.cs` |
| **8** | Xây dựng | **Truy cập dữ liệu** | **Entity Framework Core 10**, **Migration** (`InitialCreate`) & **Seeding** tự động (6 quán, 42 món, 3 tài xế), hỗ trợ **PostgreSQL 16** (Docker) & SQLite (cục bộ), **Repository & Unit of Work** (`EfRepository<T>`, `OrderRepository`, `EfUnitOfWork`), `async/await` + `CancellationToken` | `backend/FoodCaoLanh.Infrastructure/Persistence/` |
| **9** | Bảo mật | **Bảo mật và xác thực** | **JWT Access Token + Refresh Token Rotation** (chống replay attack + thu hồi khi đăng xuất), **Mã hoá mật khẩu Argon2id** (`Konscious.Security.Cryptography.Argon2`), **QR bàn giao có chữ ký số HMAC-SHA256** (`/handover-qr` & `/verify-qr`), **OWASP Top 10** (Rate Limiting, Security Headers, CORS theo cấu hình) | `Infrastructure/Security/Argon2PasswordHasher.cs`, `JwtAndQrServices.cs`, `Api/Program.cs` |
| **10** | Chất lượng | **Kiểm thử tự động** | **xUnit (AAA)**, **Moq** (test Observer & Decorator), **Unit test lớp Domain** (Value Objects, Order, Wallet, Coupon), **Integration test Web API** (RBAC 401/403, Refresh Rotation, RFC 9457, Signed QR, Pagination, Concurrent 2-Driver Accept, Wallet Refund), **Coverage Report** (`coverlet.collector`) | `backend/FoodCaoLanh.Tests/` |
| **11** | Chất lượng | **Đóng gói và triển khai** | **Dockerfile multi-stage (.NET 10)** chạy non-root user + `HEALTHCHECK`, **docker-compose.yml** (PostgreSQL 16 + API + Nginx React), **GitHub Actions CI** (`.github/workflows/ci.yml`), **Structured Logging** với **Serilog** | `backend/Dockerfile`, `docker-compose.yml`, `.github/workflows/ci.yml` |
| **12** | Đích đến | **Bài tập lớn hoàn chỉnh** | 4 phân hệ đầy đủ (Khách hàng, Chủ quán, **Tài xế Cao Lãnh** màu xanh lá + Google Maps, Admin), bản xem trước HTML độc lập, báo cáo kỹ thuật & roadmap trực quan | `frontend/`, `preview-all-ui.html`, `roadmap-in4211-foodcaolanh.html` |

---

## 2. Sơ Đồ Kiến Trúc Clean Architecture 4 Lớp

```mermaid
flowchart TB
    Api["FoodCaoLanh.Api<br/>(Controllers, RFC 9457 Middleware, Serilog, Swagger, JWT)"]
    App["FoodCaoLanh.Application<br/>(DTOs, Services, Interfaces, Observer, Decorator, Payment Strategy)"]
    Infra["FoodCaoLanh.Infrastructure<br/>(EF Core 10, PostgreSQL/SQLite, Migrations, Repos, UoW, Argon2id, Signed QR)"]
    Domain["FoodCaoLanh.Domain<br/>(Entities, Value Objects, Domain Rules, Discount/Shipping Strategy, OrderBuilder)"]

    Api --> App
    Api --> Infra
    Infra --> App
    Infra --> Domain
    App --> Domain
```

---

## 3. Sơ Đồ Lớp Domain Cốt Lõi (Class Diagram)

```mermaid
classDiagram
    class BaseEntity {
        <<abstract>>
        +Guid Id
    }
    class GeoCoordinate {
        <<ValueObject>>
        +double Lat
        +double Lng
        +DistanceToKm(other) double
    }
    class Money {
        <<ValueObject>>
        +decimal Amount
        +Add(other) Money
        +SubtractFloorZero(other) Money
    }
    class Order {
        +string Code
        +OrderStatus Status
        +decimal Total
        +TransitionByRestaurant()
        +TransitionByDriver()
        +CancelByCustomer()
        +CancelByDriver()
        +AddReview()
    }
    class Wallet {
        +decimal Balance
        +TopUp()
        +PayForOrder()
        +RefundOrder()
    }
    class Coupon {
        +string Code
        +DiscountType DiscountType
        +EnsureApplicable()
        +Consume()
    }
    class IDiscountStrategy {
        <<interface>>
        +Calculate(subtotal, coupon) Money
    }

    BaseEntity <|-- Order
    BaseEntity <|-- Coupon
    Order ..> GeoCoordinate : uses
    Order ..> Money : uses
    IDiscountStrategy ..> Coupon : evaluates
    Wallet "1" --> "*" Order : pays / refunds
```

---

## 4. Luồng Bảo Mật & Xác Thực QR Bàn Giao (Sequence Diagram)

```mermaid
sequenceDiagram
    participant C as Khách hàng
    participant R as Chủ quán
    participant API as FoodCaoLanh API (.NET 10)
    participant D as Tài xế Cao Lãnh

    C->>API: POST /api/auth/login (Argon2id verify)
    API-->>C: JWT Access Token + Refresh Token
    C->>API: POST /api/orders (OrderBuilder + Strategy + Observer)
    API-->>R: Observer phát thông báo đơn mới
    R->>API: PATCH /api/orders/{id}/status (WaitingForDriver)
    D->>API: POST /api/driver/orders/{id}/accept (Atomic SQL Lock)
    R->>API: GET /api/orders/{id}/handover-qr
    API-->>R: SignedPayload (Base64Url JSON + HMAC-SHA256)
    D->>API: POST /api/orders/{id}/verify-qr
    API-->>D: 200 OK (Xác thực chữ ký & hạn dùng thành công)
    D->>API: PATCH /api/orders/{id}/status (Delivered + codCollected=true)
```
