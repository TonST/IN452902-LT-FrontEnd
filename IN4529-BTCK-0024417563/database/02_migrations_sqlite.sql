-- =============================================================================
-- ĐT18 – FOODCAOLANH (IN4211 - ĐH Đồng Tháp | Nhóm 03)
-- Tệp 02: KỊCH BẢN EF CORE MIGRATIONS CHO SQLITE 3 (18 BẢNG + __EFMigrationsHistory)
-- Lệnh gốc: dotnet ef migrations script (InitialCreate + AddDeliveryCodeAndQrVerification)
-- =============================================================================
CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
    "ProductVersion" TEXT NOT NULL
);

BEGIN TRANSACTION;
CREATE TABLE "Coupons" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Coupons" PRIMARY KEY,
    "Code" TEXT NOT NULL,
    "DiscountType" TEXT NOT NULL,
    "DiscountValue" TEXT NOT NULL,
    "MinOrder" TEXT NOT NULL,
    "ExpiresAt" TEXT NOT NULL,
    "UsageLimit" INTEGER NOT NULL,
    "UsedCount" INTEGER NOT NULL,
    "IsActive" INTEGER NOT NULL
);

CREATE TABLE "Notifications" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Notifications" PRIMARY KEY,
    "UserId" TEXT NOT NULL,
    "Title" TEXT NOT NULL,
    "Body" TEXT NOT NULL,
    "IsRead" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL
);

CREATE TABLE "RevokedTokens" (
    "Jti" TEXT NOT NULL CONSTRAINT "PK_RevokedTokens" PRIMARY KEY,
    "ExpiresAtUtc" TEXT NOT NULL
);

CREATE TABLE "ShippingRules" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_ShippingRules" PRIMARY KEY,
    "MinKm" REAL NOT NULL,
    "MaxKm" REAL NOT NULL,
    "Fee" TEXT NOT NULL
);

CREATE TABLE "Users" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Users" PRIMARY KEY,
    "Phone" TEXT NOT NULL,
    "PasswordHash" TEXT NOT NULL,
    "Role" TEXT NOT NULL,
    "Status" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL
);

CREATE TABLE "Customers" (
    "UserId" TEXT NOT NULL CONSTRAINT "PK_Customers" PRIMARY KEY,
    "FullName" TEXT NOT NULL,
    "Avatar" TEXT NULL,
    CONSTRAINT "FK_Customers_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Drivers" (
    "UserId" TEXT NOT NULL CONSTRAINT "PK_Drivers" PRIMARY KEY,
    "FullName" TEXT NOT NULL,
    "VehicleType" TEXT NOT NULL,
    "PlateNumber" TEXT NOT NULL,
    "ApprovalStatus" TEXT NOT NULL,
    "IsOnline" INTEGER NOT NULL,
    "CurrentLat" REAL NOT NULL,
    "CurrentLng" REAL NOT NULL,
    CONSTRAINT "FK_Drivers_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "RefreshTokens" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_RefreshTokens" PRIMARY KEY,
    "UserId" TEXT NOT NULL,
    "TokenHash" TEXT NOT NULL,
    "ExpiresAtUtc" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "RevokedAtUtc" TEXT NULL,
    "ReplacedByTokenHash" TEXT NULL,
    CONSTRAINT "FK_RefreshTokens_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Restaurants" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Restaurants" PRIMARY KEY,
    "OwnerUserId" TEXT NOT NULL,
    "Name" TEXT NOT NULL,
    "Description" TEXT NOT NULL,
    "Address" TEXT NOT NULL,
    "Lat" REAL NOT NULL,
    "Lng" REAL NOT NULL,
    "CoverImage" TEXT NOT NULL,
    "OpenTime" TEXT NOT NULL,
    "CloseTime" TEXT NOT NULL,
    "IsAccepting" INTEGER NOT NULL,
    "ApprovalStatus" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Restaurants_Users_OwnerUserId" FOREIGN KEY ("OwnerUserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Wallets" (
    "UserId" TEXT NOT NULL CONSTRAINT "PK_Wallets" PRIMARY KEY,
    "Balance" TEXT NOT NULL,
    CONSTRAINT "FK_Wallets_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "CustomerAddresses" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_CustomerAddresses" PRIMARY KEY,
    "CustomerId" TEXT NOT NULL,
    "Label" TEXT NOT NULL,
    "AddressText" TEXT NOT NULL,
    "Lat" REAL NOT NULL,
    "Lng" REAL NOT NULL,
    "IsDefault" INTEGER NOT NULL,
    CONSTRAINT "FK_CustomerAddresses_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("UserId") ON DELETE CASCADE
);

CREATE TABLE "MenuCategories" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_MenuCategories" PRIMARY KEY,
    "RestaurantId" TEXT NOT NULL,
    "Name" TEXT NOT NULL,
    CONSTRAINT "FK_MenuCategories_Restaurants_RestaurantId" FOREIGN KEY ("RestaurantId") REFERENCES "Restaurants" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Orders" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Orders" PRIMARY KEY,
    "Code" TEXT NOT NULL,
    "CustomerId" TEXT NOT NULL,
    "RestaurantId" TEXT NOT NULL,
    "DriverId" TEXT NULL,
    "Status" TEXT NOT NULL,
    "Subtotal" TEXT NOT NULL,
    "ShippingFee" TEXT NOT NULL,
    "Discount" TEXT NOT NULL,
    "Total" TEXT NOT NULL,
    "CouponCode" TEXT NULL,
    "PaymentMethod" TEXT NOT NULL,
    "PaymentStatus" TEXT NOT NULL,
    "CodCollected" INTEGER NOT NULL,
    "DeliveryAddressId" TEXT NOT NULL,
    "DeliveryAddressText" TEXT NOT NULL,
    "DeliveryLat" REAL NOT NULL,
    "DeliveryLng" REAL NOT NULL,
    "DistanceKm" REAL NOT NULL,
    "Note" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    "DeliveredAt" TEXT NULL,
    CONSTRAINT "FK_Orders_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("UserId") ON DELETE RESTRICT,
    CONSTRAINT "FK_Orders_Drivers_DriverId" FOREIGN KEY ("DriverId") REFERENCES "Drivers" ("UserId") ON DELETE RESTRICT,
    CONSTRAINT "FK_Orders_Restaurants_RestaurantId" FOREIGN KEY ("RestaurantId") REFERENCES "Restaurants" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "WalletTransactions" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_WalletTransactions" PRIMARY KEY,
    "WalletId" TEXT NOT NULL,
    "Amount" TEXT NOT NULL,
    "Type" TEXT NOT NULL,
    "OrderId" TEXT NULL,
    "Note" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_WalletTransactions_Wallets_WalletId" FOREIGN KEY ("WalletId") REFERENCES "Wallets" ("UserId") ON DELETE CASCADE
);

CREATE TABLE "MenuItems" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_MenuItems" PRIMARY KEY,
    "RestaurantId" TEXT NOT NULL,
    "CategoryId" TEXT NOT NULL,
    "Name" TEXT NOT NULL,
    "Description" TEXT NOT NULL,
    "Price" TEXT NOT NULL,
    "Image" TEXT NOT NULL,
    "IsAvailable" INTEGER NOT NULL,
    CONSTRAINT "FK_MenuItems_MenuCategories_CategoryId" FOREIGN KEY ("CategoryId") REFERENCES "MenuCategories" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_MenuItems_Restaurants_RestaurantId" FOREIGN KEY ("RestaurantId") REFERENCES "Restaurants" ("Id") ON DELETE CASCADE
);

CREATE TABLE "OrderItems" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_OrderItems" PRIMARY KEY,
    "OrderId" TEXT NOT NULL,
    "MenuItemId" TEXT NOT NULL,
    "ItemName" TEXT NOT NULL,
    "UnitPrice" TEXT NOT NULL,
    "Quantity" INTEGER NOT NULL,
    "Note" TEXT NULL,
    CONSTRAINT "FK_OrderItems_Orders_OrderId" FOREIGN KEY ("OrderId") REFERENCES "Orders" ("Id") ON DELETE CASCADE
);

CREATE TABLE "OrderStatusLogs" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_OrderStatusLogs" PRIMARY KEY,
    "OrderId" TEXT NOT NULL,
    "FromStatus" TEXT NOT NULL,
    "ToStatus" TEXT NOT NULL,
    "ActorUserId" TEXT NOT NULL,
    "ActorRole" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "Reason" TEXT NULL,
    CONSTRAINT "FK_OrderStatusLogs_Orders_OrderId" FOREIGN KEY ("OrderId") REFERENCES "Orders" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Reviews" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Reviews" PRIMARY KEY,
    "OrderId" TEXT NOT NULL,
    "CustomerId" TEXT NOT NULL,
    "RestaurantId" TEXT NOT NULL,
    "DriverId" TEXT NULL,
    "RestaurantRating" INTEGER NOT NULL,
    "DriverRating" INTEGER NOT NULL,
    "Comment" TEXT NOT NULL,
    "RestaurantReply" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Reviews_Orders_OrderId" FOREIGN KEY ("OrderId") REFERENCES "Orders" ("Id") ON DELETE CASCADE
);

CREATE UNIQUE INDEX "IX_Coupons_Code" ON "Coupons" ("Code");

CREATE INDEX "IX_CustomerAddresses_CustomerId" ON "CustomerAddresses" ("CustomerId");

CREATE INDEX "IX_MenuCategories_RestaurantId" ON "MenuCategories" ("RestaurantId");

CREATE INDEX "IX_MenuItems_CategoryId" ON "MenuItems" ("CategoryId");

CREATE INDEX "IX_MenuItems_RestaurantId" ON "MenuItems" ("RestaurantId");

CREATE INDEX "IX_Notifications_UserId_IsRead" ON "Notifications" ("UserId", "IsRead");

CREATE INDEX "IX_OrderItems_OrderId" ON "OrderItems" ("OrderId");

CREATE UNIQUE INDEX "IX_Orders_Code" ON "Orders" ("Code");

CREATE INDEX "IX_Orders_CustomerId" ON "Orders" ("CustomerId");

CREATE INDEX "IX_Orders_DriverId" ON "Orders" ("DriverId");

CREATE INDEX "IX_Orders_RestaurantId" ON "Orders" ("RestaurantId");

CREATE INDEX "IX_OrderStatusLogs_OrderId" ON "OrderStatusLogs" ("OrderId");

CREATE UNIQUE INDEX "IX_RefreshTokens_TokenHash" ON "RefreshTokens" ("TokenHash");

CREATE INDEX "IX_RefreshTokens_UserId" ON "RefreshTokens" ("UserId");

CREATE INDEX "IX_Restaurants_OwnerUserId" ON "Restaurants" ("OwnerUserId");

CREATE UNIQUE INDEX "IX_Reviews_OrderId" ON "Reviews" ("OrderId");

CREATE UNIQUE INDEX "IX_Users_Phone" ON "Users" ("Phone");

CREATE INDEX "IX_WalletTransactions_WalletId" ON "WalletTransactions" ("WalletId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261210115433_InitialCreate', '10.0.16');

COMMIT;

BEGIN TRANSACTION;
ALTER TABLE "Orders" ADD "DeliveryCodeConfirmedAt" TEXT NULL;

ALTER TABLE "Orders" ADD "DeliveryCodeFailedAttempts" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "Orders" ADD "DeliveryConfirmCode" TEXT NOT NULL DEFAULT '';

ALTER TABLE "Orders" ADD "PickupQrVerifiedAt" TEXT NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261225171807_AddDeliveryCodeAndQrVerification', '10.0.16');

COMMIT;
