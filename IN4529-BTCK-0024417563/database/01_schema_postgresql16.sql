-- =============================================================================
-- ĐT18 – FOODCAOLANH (IN4211 - ĐH Đồng Tháp | Nhóm 03)
-- Tệp 01: LƯỢC ĐỒ CƠ SỞ DỮ LIỆU CHUẨN POSTGRESQL 16 (18 BẢNG NGHIỆP VỤ)
-- Trích xuất trực tiếp từ EF Core 10 Model (FoodCaoLanh.Infrastructure.AppDbContext)
-- =============================================================================
CREATE TABLE "Coupons" (
    "Id" uuid NOT NULL,
    "Code" text NOT NULL,
    "DiscountType" text NOT NULL,
    "DiscountValue" numeric(18,2) NOT NULL,
    "MinOrder" numeric(18,2) NOT NULL,
    "ExpiresAt" timestamp with time zone NOT NULL,
    "UsageLimit" integer NOT NULL,
    "UsedCount" integer NOT NULL,
    "IsActive" boolean NOT NULL,
    CONSTRAINT "PK_Coupons" PRIMARY KEY ("Id")
);


CREATE TABLE "Notifications" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Title" text NOT NULL,
    "Body" text NOT NULL,
    "IsRead" boolean NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Notifications" PRIMARY KEY ("Id")
);


CREATE TABLE "RevokedTokens" (
    "Jti" text NOT NULL,
    "ExpiresAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_RevokedTokens" PRIMARY KEY ("Jti")
);


CREATE TABLE "ShippingRules" (
    "Id" uuid NOT NULL,
    "MinKm" double precision NOT NULL,
    "MaxKm" double precision NOT NULL,
    "Fee" numeric(18,2) NOT NULL,
    CONSTRAINT "PK_ShippingRules" PRIMARY KEY ("Id")
);


CREATE TABLE "Users" (
    "Id" uuid NOT NULL,
    "Phone" text NOT NULL,
    "PasswordHash" text NOT NULL,
    "Role" text NOT NULL,
    "Status" text NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Users" PRIMARY KEY ("Id")
);


CREATE TABLE "Customers" (
    "UserId" uuid NOT NULL,
    "FullName" text NOT NULL,
    "Avatar" text,
    CONSTRAINT "PK_Customers" PRIMARY KEY ("UserId"),
    CONSTRAINT "FK_Customers_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);


CREATE TABLE "Drivers" (
    "UserId" uuid NOT NULL,
    "FullName" text NOT NULL,
    "VehicleType" text NOT NULL,
    "PlateNumber" text NOT NULL,
    "ApprovalStatus" text NOT NULL,
    "IsOnline" boolean NOT NULL,
    "CurrentLat" double precision NOT NULL,
    "CurrentLng" double precision NOT NULL,
    CONSTRAINT "PK_Drivers" PRIMARY KEY ("UserId"),
    CONSTRAINT "FK_Drivers_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);


CREATE TABLE "RefreshTokens" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "TokenHash" text NOT NULL,
    "ExpiresAtUtc" timestamp with time zone NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "RevokedAtUtc" timestamp with time zone,
    "ReplacedByTokenHash" text,
    CONSTRAINT "PK_RefreshTokens" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_RefreshTokens_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);


CREATE TABLE "Restaurants" (
    "Id" uuid NOT NULL,
    "OwnerUserId" uuid NOT NULL,
    "Name" text NOT NULL,
    "Description" text NOT NULL,
    "Address" text NOT NULL,
    "Lat" double precision NOT NULL,
    "Lng" double precision NOT NULL,
    "CoverImage" text NOT NULL,
    "OpenTime" text NOT NULL,
    "CloseTime" text NOT NULL,
    "IsAccepting" boolean NOT NULL,
    "ApprovalStatus" text NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Restaurants" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Restaurants_Users_OwnerUserId" FOREIGN KEY ("OwnerUserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);


CREATE TABLE "Wallets" (
    "UserId" uuid NOT NULL,
    "Balance" numeric(18,2) NOT NULL,
    CONSTRAINT "PK_Wallets" PRIMARY KEY ("UserId"),
    CONSTRAINT "FK_Wallets_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);


CREATE TABLE "CustomerAddresses" (
    "Id" uuid NOT NULL,
    "CustomerId" uuid NOT NULL,
    "Label" text NOT NULL,
    "AddressText" text NOT NULL,
    "Lat" double precision NOT NULL,
    "Lng" double precision NOT NULL,
    "IsDefault" boolean NOT NULL,
    CONSTRAINT "PK_CustomerAddresses" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CustomerAddresses_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("UserId") ON DELETE CASCADE
);


CREATE TABLE "MenuCategories" (
    "Id" uuid NOT NULL,
    "RestaurantId" uuid NOT NULL,
    "Name" text NOT NULL,
    CONSTRAINT "PK_MenuCategories" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_MenuCategories_Restaurants_RestaurantId" FOREIGN KEY ("RestaurantId") REFERENCES "Restaurants" ("Id") ON DELETE CASCADE
);


CREATE TABLE "Orders" (
    "Id" uuid NOT NULL,
    "Code" text NOT NULL,
    "CustomerId" uuid NOT NULL,
    "RestaurantId" uuid NOT NULL,
    "DriverId" uuid,
    "Status" text NOT NULL,
    "Subtotal" numeric(18,2) NOT NULL,
    "ShippingFee" numeric(18,2) NOT NULL,
    "Discount" numeric(18,2) NOT NULL,
    "Total" numeric(18,2) NOT NULL,
    "CouponCode" text,
    "PaymentMethod" text NOT NULL,
    "PaymentStatus" text NOT NULL,
    "CodCollected" boolean NOT NULL,
    "DeliveryAddressId" uuid NOT NULL,
    "DeliveryAddressText" text NOT NULL,
    "DeliveryLat" double precision NOT NULL,
    "DeliveryLng" double precision NOT NULL,
    "DistanceKm" double precision NOT NULL,
    "Note" text,
    "DeliveryConfirmCode" character varying(6) NOT NULL,
    "DeliveryCodeFailedAttempts" integer NOT NULL,
    "DeliveryCodeConfirmedAt" timestamp with time zone,
    "PickupQrVerifiedAt" timestamp with time zone,
    "CreatedAt" timestamp with time zone NOT NULL,
    "DeliveredAt" timestamp with time zone,
    CONSTRAINT "PK_Orders" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Orders_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("UserId") ON DELETE RESTRICT,
    CONSTRAINT "FK_Orders_Drivers_DriverId" FOREIGN KEY ("DriverId") REFERENCES "Drivers" ("UserId") ON DELETE RESTRICT,
    CONSTRAINT "FK_Orders_Restaurants_RestaurantId" FOREIGN KEY ("RestaurantId") REFERENCES "Restaurants" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "WalletTransactions" (
    "Id" uuid NOT NULL,
    "WalletId" uuid NOT NULL,
    "Amount" numeric(18,2) NOT NULL,
    "Type" text NOT NULL,
    "OrderId" uuid,
    "Note" text NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_WalletTransactions" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_WalletTransactions_Wallets_WalletId" FOREIGN KEY ("WalletId") REFERENCES "Wallets" ("UserId") ON DELETE CASCADE
);


CREATE TABLE "MenuItems" (
    "Id" uuid NOT NULL,
    "RestaurantId" uuid NOT NULL,
    "CategoryId" uuid NOT NULL,
    "Name" text NOT NULL,
    "Description" text NOT NULL,
    "Price" numeric(18,2) NOT NULL,
    "Image" text NOT NULL,
    "IsAvailable" boolean NOT NULL,
    CONSTRAINT "PK_MenuItems" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_MenuItems_MenuCategories_CategoryId" FOREIGN KEY ("CategoryId") REFERENCES "MenuCategories" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_MenuItems_Restaurants_RestaurantId" FOREIGN KEY ("RestaurantId") REFERENCES "Restaurants" ("Id") ON DELETE CASCADE
);


CREATE TABLE "OrderItems" (
    "Id" uuid NOT NULL,
    "OrderId" uuid NOT NULL,
    "MenuItemId" uuid NOT NULL,
    "ItemName" text NOT NULL,
    "UnitPrice" numeric(18,2) NOT NULL,
    "Quantity" integer NOT NULL,
    "Note" text,
    CONSTRAINT "PK_OrderItems" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_OrderItems_Orders_OrderId" FOREIGN KEY ("OrderId") REFERENCES "Orders" ("Id") ON DELETE CASCADE
);


CREATE TABLE "OrderStatusLogs" (
    "Id" uuid NOT NULL,
    "OrderId" uuid NOT NULL,
    "FromStatus" text NOT NULL,
    "ToStatus" text NOT NULL,
    "ActorUserId" uuid NOT NULL,
    "ActorRole" text NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "Reason" text,
    CONSTRAINT "PK_OrderStatusLogs" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_OrderStatusLogs_Orders_OrderId" FOREIGN KEY ("OrderId") REFERENCES "Orders" ("Id") ON DELETE CASCADE
);


CREATE TABLE "Reviews" (
    "Id" uuid NOT NULL,
    "OrderId" uuid NOT NULL,
    "CustomerId" uuid NOT NULL,
    "RestaurantId" uuid NOT NULL,
    "DriverId" uuid,
    "RestaurantRating" integer NOT NULL,
    "DriverRating" integer NOT NULL,
    "Comment" text NOT NULL,
    "RestaurantReply" text,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Reviews" PRIMARY KEY ("Id"),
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
