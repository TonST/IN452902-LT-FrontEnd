# Bộ Script Cơ Sở Dữ Liệu SQL — FoodCaoLanh (ĐT18 - IN4211)

Thư mục này chứa toàn bộ mã nguồn SQL đã được tách rời từ tầng `FoodCaoLanh.Infrastructure` (EF Core 10 Code-First Migrations, `DbSeeder` và `DapperAnalyticsRepository`), hỗ trợ đầy đủ cả **PostgreSQL 16** (Production / Docker Compose) và **SQLite 3** (Local Development).

## Danh mục các tệp SQL (18 bảng nghiệp vụ)

| STT | Tên tệp | Mục đích & Nội dung |
|---|---|---|
| 1 | `01_schema_postgresql16.sql` | **DDL chuẩn PostgreSQL 16**: Khởi tạo đủ 18 bảng, khóa chính (`PK_*`), khóa ngoại (`FK_*` với `ON DELETE RESTRICT/CASCADE`), chỉ mục duy nhất (`IX_*`), kiểu `uuid`, `numeric(18,2)`, `timestamp with time zone`. |
| 2 | `02_migrations_sqlite.sql` | **DDL EF Core Migrations cho SQLite**: Xuất trực tiếp từ 2 migration `20261210115433_InitialCreate` và `20261225171807_AddDeliveryCodeAndQrVerification` kèm bảng lịch sử `__EFMigrationsHistory`. |
| 3 | `03_seed_data_postgresql16.sql` | **Dữ liệu mẫu chuẩn TP. Cao Lãnh cho PostgreSQL 16**: 8 tài khoản (mật khẩu `FoodCL#123` băm bằng Argon2id), 4 bậc phí giao hàng, 7 quán ăn (6 quán đã duyệt + 1 chờ duyệt), 12 danh mục, 42 món ăn, 4 tài xế, ví nội bộ 500.000đ, 3 mã giảm giá, 4 đơn hàng mẫu có mã xác nhận 6 số (QT03), đánh giá & thông báo. |
| 4 | `04_seed_data_sqlite.sql` | **Dữ liệu mẫu chuẩn TP. Cao Lãnh cho SQLite 3**: Toàn bộ bản ghi tương đương tệp `03`, định dạng kiểu dữ liệu tương thích trực tiếp sau khi chạy `02_migrations_sqlite.sql`. |
| 5 | `05_queries_dapper_and_atomic_lock.sql` | **Truy vấn SQL thuần & Kiểm chứng**: 4 câu truy vấn thống kê `Dapper` (`JOIN`, `LEFT JOIN`, `GROUP BY`), mẫu câu lệnh `Atomic SQL Lock` chống hai tài xế nhận trùng đơn (QT02) và truy vấn đối soát số dòng 18 bảng + mã xác nhận 6 số (QT03). |

## Hướng dẫn thực thi nhanh

### 1. Trên PostgreSQL 16 (psql hoặc Docker container)
```bash
psql -h localhost -U foodcaolanh -d foodcaolanh -f 01_schema_postgresql16.sql
psql -h localhost -U foodcaolanh -d foodcaolanh -f 03_seed_data_postgresql16.sql
psql -h localhost -U foodcaolanh -d foodcaolanh -f 05_queries_dapper_and_atomic_lock.sql
```

### 2. Trên SQLite 3
```bash
sqlite3 foodcaolanh_demo.db < 02_migrations_sqlite.sql
sqlite3 foodcaolanh_demo.db < 04_seed_data_sqlite.sql
sqlite3 -header -column foodcaolanh_demo.db < 05_queries_dapper_and_atomic_lock.sql
```

### 3. Lệnh tái xuất từ mã nguồn .NET 10
```powershell
cd backend
dotnet tool restore
dotnet ef migrations script --project FoodCaoLanh.Infrastructure --startup-project FoodCaoLanh.Api --output ../database/02_migrations_sqlite.sql
```
