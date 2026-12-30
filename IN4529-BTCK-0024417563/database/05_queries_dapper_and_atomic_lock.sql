-- =============================================================================
-- ĐT18 – FOODCAOLANH (IN4211 - ĐH Đồng Tháp | Nhóm 03)
-- Tệp 05: TRUY VẤN SQL THUẦN (DAPPER ANALYTICS, ATOMIC SQL LOCK & KIỂM CHỨNG)
-- Tương thích song song: PostgreSQL 16 & SQLite 3
-- Nguồn trích xuất:
--   1. FoodCaoLanh.Infrastructure/Persistence/Analytics/DapperAnalyticsRepository.cs
--   2. FoodCaoLanh.Infrastructure/Persistence/Repositories/EfRepositories.cs
-- =============================================================================

-- -----------------------------------------------------------------------------
-- 1. TRUY VẤN DAPPER #1: TOP 10 QUÁN ĂN THEO DOANH THU & ĐÁNH GIÁ TRUNG BÌNH
--    (API: GET /api/v1/admin/analytics - DapperAnalyticsRepository)
-- -----------------------------------------------------------------------------
SELECT
    CAST(r."Id" AS TEXT) AS "RestaurantId",
    r."Name" AS "RestaurantName",
    COUNT(DISTINCT o."Id") AS "TotalOrders",
    COALESCE(SUM(CASE WHEN o."Status" = 'Delivered' THEN 1 ELSE 0 END), 0) AS "DeliveredOrders",
    CAST(COALESCE(SUM(CASE WHEN o."Status" = 'Delivered' THEN o."Total" ELSE 0 END), 0) AS DOUBLE PRECISION) AS "Revenue",
    CAST(COALESCE((
        SELECT ROUND(AVG(rv."RestaurantRating"), 2)
        FROM "Reviews" rv
        WHERE rv."RestaurantId" = r."Id"
    ), 5.0) AS DOUBLE PRECISION) AS "AvgRating"
FROM "Restaurants" r
LEFT JOIN "Orders" o ON o."RestaurantId" = r."Id"
WHERE r."ApprovalStatus" = 'Approved'
GROUP BY r."Id", r."Name"
ORDER BY "Revenue" DESC, "TotalOrders" DESC
LIMIT 10;

-- -----------------------------------------------------------------------------
-- 2. TRUY VẤN DAPPER #2: TOP 10 TÀI XẾ THEO SỐ CHUYẾN GIAO, ĐƠN ĐANG GIỮ & THU NHẬP
--    (Phục vụ giám sát hiệu suất và quy tắc QT02 tối đa 2 đơn đồng thời)
-- -----------------------------------------------------------------------------
SELECT
    CAST(d."UserId" AS TEXT) AS "DriverId",
    d."FullName" AS "DriverName",
    d."PlateNumber" AS "PlateNumber",
    COALESCE(SUM(CASE WHEN o."Status" = 'Delivered' THEN 1 ELSE 0 END), 0) AS "CompletedTrips",
    COALESCE(SUM(CASE WHEN o."Id" IS NOT NULL AND o."Status" <> 'Delivered' AND o."Status" <> 'Cancelled' THEN 1 ELSE 0 END), 0) AS "ActiveOrders",
    CAST(COALESCE(SUM(CASE WHEN o."Status" = 'Delivered' THEN o."ShippingFee" ELSE 0 END), 0) AS DOUBLE PRECISION) AS "TotalShippingEarnings",
    CAST(COALESCE((
        SELECT ROUND(AVG(rv."DriverRating"), 2)
        FROM "Reviews" rv
        WHERE rv."DriverId" = d."UserId"
    ), 5.0) AS DOUBLE PRECISION) AS "AvgRating"
FROM "Drivers" d
LEFT JOIN "Orders" o ON o."DriverId" = d."UserId"
WHERE d."ApprovalStatus" = 'Approved'
GROUP BY d."UserId", d."FullName", d."PlateNumber"
ORDER BY "CompletedTrips" DESC, "TotalShippingEarnings" DESC
LIMIT 10;

-- -----------------------------------------------------------------------------
-- 3. TRUY VẤN DAPPER #3: THỐNG KÊ ĐƠN HÀNG & GIÁ TRỊ THEO TRẠNG THÁI VÒNG ĐỜI
-- -----------------------------------------------------------------------------
SELECT
    o."Status" AS "Key",
    COUNT(*) AS "OrderCount",
    CAST(COALESCE(SUM(o."Total"), 0) AS DOUBLE PRECISION) AS "TotalAmount"
FROM "Orders" o
GROUP BY o."Status"
ORDER BY "OrderCount" DESC;

-- -----------------------------------------------------------------------------
-- 4. TRUY VẤN DAPPER #4: THỐNG KÊ ĐƠN HÀNG THEO PHƯƠNG THỨC THANH TOÁN (COD / Wallet)
-- -----------------------------------------------------------------------------
SELECT
    o."PaymentMethod" AS "Key",
    COUNT(*) AS "OrderCount",
    CAST(COALESCE(SUM(o."Total"), 0) AS DOUBLE PRECISION) AS "TotalAmount"
FROM "Orders" o
GROUP BY o."PaymentMethod"
ORDER BY "OrderCount" DESC;

-- -----------------------------------------------------------------------------
-- 5. ATOMIC SQL LOCK: CHỐNG TRANH CHẤP NHẬN ĐƠN TRÙNG GIỮA NHIỀU TÀI XẾ (QT02)
--    (OrderRepository.TryAcceptOrderAtomicAsync - chỉ 1 tài xế nhận được rowsAffected = 1)
--    Lưu ý: Ví dụ minh họa bên dưới dùng tham số mẫu (@OrderId, @DriverId),
--    khi chạy kiểm thử thực tế thay bằng UUID cụ thể.
-- -----------------------------------------------------------------------------
-- Mẫu câu lệnh tham số hóa trong ứng dụng:
-- UPDATE "Orders"
-- SET "DriverId" = @DriverId,
--     "Status"   = 'DriverAccepted'
-- WHERE "Id" = @OrderId
--   AND "Status" = 'WaitingForDriver'
--   AND "DriverId" IS NULL;

-- -----------------------------------------------------------------------------
-- 6. TRUY VẤN KIỂM CHỨNG NHANH 18 BẢNG CSDL & QUY TẮC QT02 / QT03
-- -----------------------------------------------------------------------------
SELECT 'Users' AS "TableName", COUNT(*) AS "RowCount" FROM "Users"
UNION ALL SELECT 'Customers', COUNT(*) FROM "Customers"
UNION ALL SELECT 'CustomerAddresses', COUNT(*) FROM "CustomerAddresses"
UNION ALL SELECT 'Drivers', COUNT(*) FROM "Drivers"
UNION ALL SELECT 'Restaurants', COUNT(*) FROM "Restaurants"
UNION ALL SELECT 'MenuCategories', COUNT(*) FROM "MenuCategories"
UNION ALL SELECT 'MenuItems', COUNT(*) FROM "MenuItems"
UNION ALL SELECT 'ShippingRules', COUNT(*) FROM "ShippingRules"
UNION ALL SELECT 'Coupons', COUNT(*) FROM "Coupons"
UNION ALL SELECT 'Wallets', COUNT(*) FROM "Wallets"
UNION ALL SELECT 'WalletTransactions', COUNT(*) FROM "WalletTransactions"
UNION ALL SELECT 'Orders', COUNT(*) FROM "Orders"
UNION ALL SELECT 'OrderItems', COUNT(*) FROM "OrderItems"
UNION ALL SELECT 'OrderStatusLogs', COUNT(*) FROM "OrderStatusLogs"
UNION ALL SELECT 'Reviews', COUNT(*) FROM "Reviews"
UNION ALL SELECT 'Notifications', COUNT(*) FROM "Notifications"
UNION ALL SELECT 'RefreshTokens', COUNT(*) FROM "RefreshTokens"
UNION ALL SELECT 'RevokedTokens', COUNT(*) FROM "RevokedTokens";

-- Kiểm chứng QT03: Mọi đơn hàng đều có mã xác nhận nhận hàng 6 chữ số hợp lệ
SELECT
    o."Code",
    o."Status",
    o."PaymentMethod",
    o."Total",
    o."DeliveryConfirmCode",
    o."PickupQrVerifiedAt",
    o."DeliveryCodeConfirmedAt"
FROM "Orders" o
ORDER BY o."CreatedAt";
