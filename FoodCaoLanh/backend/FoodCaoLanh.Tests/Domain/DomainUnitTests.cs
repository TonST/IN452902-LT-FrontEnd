using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Domain.Exceptions;
using FoodCaoLanh.Domain.Patterns;
using FoodCaoLanh.Domain.ValueObjects;
using Xunit;

namespace FoodCaoLanh.Tests.Domain;

/// <summary>
/// Unit Tests cho lớp Domain theo chuẩn Arrange-Act-Assert & tên tiếng Anh [Method]_[Scenario]_[Expected],
/// phủ toàn bộ quy tắc nghiệp vụ QT01..QT08 của đề tài ĐT18 (FoodHub - Giao đồ ăn).
/// </summary>
public class DomainUnitTests
{
    [Fact]
    public void Order_EnsureSingleRestaurant_MixedItems_Throws422()
    {
        // Arrange (QT01: Mỗi đơn chỉ gồm món của một quán)
        var restA = Guid.NewGuid();
        var restB = Guid.NewGuid();

        // Act & Assert
        var ex = Assert.Throws<DomainException>(() =>
            Order.EnsureSingleRestaurant(restA, new[] { restA, restB }));
        Assert.Equal(422, ex.StatusCode);
        Assert.Equal("mixed_restaurants", ex.ErrorCode);
    }

    [Fact]
    public void OrderBuilder_MixedRestaurantItems_Throws422()
    {
        // Arrange (QT01 trong Builder Pattern)
        var restA = Guid.NewGuid();
        var restB = Guid.NewGuid();
        var addr = new CustomerAddress { Id = Guid.NewGuid(), AddressText = "P.1, Cao Lãnh", Lat = 10.4565, Lng = 105.6319 };

        var builder = new OrderBuilder()
            .ForCustomer(Guid.NewGuid())
            .AtRestaurant(restA)
            .DeliverTo(addr, 2.0)
            .WithPricing(new Money(90000), new Money(12000), Money.Zero, null)
            .AddItem(restA, new OrderItem { MenuItemId = Guid.NewGuid(), ItemName = "Phở Bò", UnitPrice = 48000, Quantity = 1 })
            .AddItem(restB, new OrderItem { MenuItemId = Guid.NewGuid(), ItemName = "Cơm Tấm", UnitPrice = 42000, Quantity = 1 });

        // Act & Assert
        var ex = Assert.Throws<DomainException>(() => builder.Build());
        Assert.Equal(422, ex.StatusCode);
        Assert.Equal("mixed_restaurants", ex.ErrorCode);
    }

    [Fact]
    public void Driver_EnsureCanAcceptOrder_AllowsUpToTwoAndBlocksThirdWith409()
    {
        // Arrange (QT02: Shipper nhận tối đa 2 đơn cùng lúc)
        var driver = new Driver
        {
            UserId = Guid.NewGuid(),
            FullName = "Bùi Trung Tín",
            ApprovalStatus = ApprovalStatus.Approved,
            IsOnline = true
        };

        // Act: 0 và 1 đơn đang giữ -> được phép nhận thêm
        driver.EnsureCanAcceptOrder(0);
        driver.EnsureCanAcceptOrder(1);

        // Assert: đã đủ 2 đơn -> chặn 409 Conflict
        var ex = Assert.Throws<DomainException>(() => driver.EnsureCanAcceptOrder(2));
        Assert.Equal(409, ex.StatusCode);
        Assert.Equal("max_concurrent_orders_reached", ex.ErrorCode);
    }

    [Fact]
    public void Driver_EnsureCanAcceptOrder_WhenOfflineOrPending_ThrowsDomainException()
    {
        var offlineDriver = new Driver { ApprovalStatus = ApprovalStatus.Approved, IsOnline = false };
        var pendingDriver = new Driver { ApprovalStatus = ApprovalStatus.Pending, IsOnline = true };

        Assert.Equal("driver_offline", Assert.Throws<DomainException>(() => offlineDriver.EnsureCanAcceptOrder(0)).ErrorCode);
        Assert.Equal("driver_not_approved", Assert.Throws<DomainException>(() => pendingDriver.EnsureCanAcceptOrder(0)).ErrorCode);
    }

    [Fact]
    public void DeliveryCode_GeneratesSixDigits_AndValidatesFormat()
    {
        // Act (QT03: Mã 6 số xác nhận nhận hàng)
        var generated = DeliveryCode.Generate();

        // Assert
        Assert.Equal(6, generated.Value.Length);
        Assert.True(generated.Value.All(char.IsAsciiDigit));
        Assert.True(DeliveryCode.ConstantTimeEquals(generated.Value, generated.Value));
        Assert.False(DeliveryCode.ConstantTimeEquals(generated.Value, "00000A"));
        Assert.Throws<DomainException>(() => new DeliveryCode("12345"));
        Assert.Throws<DomainException>(() => new DeliveryCode("12345a"));
    }

    [Fact]
    public void Order_ConfirmDeliveryByDriver_ValidSixDigitCodeAndCod_MarksDelivered()
    {
        // Arrange (QT03 + QT06)
        var driverId = Guid.NewGuid();
        var order = new Order
        {
            Code = "FCL-QT03-01",
            DriverId = driverId,
            Status = OrderStatus.Delivering,
            PaymentMethod = PaymentMethod.COD,
            DeliveryConfirmCode = "482916"
        };

        // Act
        var log = order.ConfirmDeliveryByDriver(driverId, "482916", codCollected: true);

        // Assert
        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.True(order.CodCollected);
        Assert.Equal(PaymentStatus.Paid, order.PaymentStatus);
        Assert.NotNull(order.DeliveryCodeConfirmedAt);
        Assert.Equal("Delivered", log.ToStatus);
    }

    [Fact]
    public void Order_ConfirmDeliveryByDriver_WrongCodeFiveTimes_LocksCodeWith429()
    {
        // Arrange (QT03 chống đoán vét cạn mã 6 số)
        var driverId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var order = new Order
        {
            Code = "FCL-QT03-02",
            CustomerId = customerId,
            DriverId = driverId,
            Status = OrderStatus.Delivering,
            PaymentMethod = PaymentMethod.Wallet,
            DeliveryConfirmCode = "193847"
        };

        // Act: nhập sai 5 lần -> 400 invalid_delivery_code
        for (var i = 1; i <= Order.MaxDeliveryCodeAttempts; i++)
        {
            var ex = Assert.Throws<DomainException>(() => order.ConfirmDeliveryByDriver(driverId, "000000", null));
            Assert.Equal(400, ex.StatusCode);
            Assert.Equal("invalid_delivery_code", ex.ErrorCode);
            Assert.Equal(i, order.DeliveryCodeFailedAttempts);
        }

        // Lần thứ 6 dù nhập đúng mã cũ vẫn bị khóa 429
        var lockedEx = Assert.Throws<DomainException>(() => order.ConfirmDeliveryByDriver(driverId, "193847", null));
        Assert.Equal(429, lockedEx.StatusCode);
        Assert.Equal("delivery_code_locked", lockedEx.ErrorCode);

        // Khách tạo lại mã mới -> mở khóa và xác nhận thành công
        var newPin = order.RegenerateDeliveryCode(customerId);
        Assert.Equal(0, order.DeliveryCodeFailedAttempts);
        Assert.Equal(6, newPin.Length);
        order.ConfirmDeliveryByDriver(driverId, newPin, null);
        Assert.Equal(OrderStatus.Delivered, order.Status);
    }

    [Fact]
    public void Order_MarkPickupQrVerified_DuplicateScan_Throws409Conflict()
    {
        var driverId = Guid.NewGuid();
        var order = new Order { Code = "FCL-QR-01", DriverId = driverId };

        order.MarkPickupQrVerified(driverId, UserRole.Driver);
        Assert.NotNull(order.PickupQrVerifiedAt);

        var dupEx = Assert.Throws<DomainException>(() => order.MarkPickupQrVerified(driverId, UserRole.Driver));
        Assert.Equal(409, dupEx.StatusCode);
        Assert.Equal("qr_already_used", dupEx.ErrorCode);
    }

    [Fact]
    public void GeoCoordinate_DistanceBetweenCaoLanhLandmarks_ReturnsPositiveKm()
    {
        var vanMieu = new GeoCoordinate(10.4565, 105.6319);
        var dthu = new GeoCoordinate(10.4222, 105.6435);

        var km = vanMieu.DistanceToKm(dthu);
        var eta = GeoCoordinate.EstimateDeliveryMinutes(km);

        Assert.InRange(km, 3.0, 7.0);
        Assert.InRange(eta, 15, 60);
    }

    [Theory]
    [InlineData(-91, 105)]
    [InlineData(91, 105)]
    [InlineData(10, -181)]
    [InlineData(10, 181)]
    public void GeoCoordinate_OutOfRange_ThrowsDomainException(double lat, double lng)
    {
        var ex = Assert.Throws<DomainException>(() => new GeoCoordinate(lat, lng));
        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public void Money_AddAndSubtractFloorZero_EnforcesNonNegativeInvariant()
    {
        var subtotal = new Money(50000);
        var ship = new Money(15000);
        var bigDiscount = new Money(90000);

        Assert.Equal(65000m, subtotal.Add(ship).Amount);
        Assert.Equal(0m, subtotal.Add(ship).SubtractFloorZero(bigDiscount).Amount);
        Assert.Throws<DomainException>(() => new Money(-1m));
    }

    [Theory]
    [InlineData("0901000001", true)]
    [InlineData("12345", false)]
    [InlineData("0901abc001", false)]
    public void PhoneNumber_ValidatesVietnameseFormat(string raw, bool valid)
    {
        if (valid) Assert.Equal(raw, new PhoneNumber(raw).Value);
        else Assert.Throws<DomainException>(() => new PhoneNumber(raw));
    }

    [Theory]
    [InlineData("FoodCL#123", true)]
    [InlineData("short1A", false)]
    [InlineData("nouppercase1", false)]
    [InlineData("NoDigitsHere", false)]
    public void PasswordPolicy_EnforcesMinimum8CharsUpperAndDigit(string password, bool valid)
    {
        if (valid) PasswordPolicy.EnsureStrong(password);
        else Assert.Equal("weak_password", Assert.Throws<DomainException>(() => PasswordPolicy.EnsureStrong(password)).ErrorCode);
    }

    [Fact]
    public void Order_CodDeliveredWithoutConfirmation_Throws422()
    {
        var driverId = Guid.NewGuid();
        var order = new Order
        {
            Code = "FCL-TEST-001",
            DriverId = driverId,
            Status = OrderStatus.Delivering,
            PaymentMethod = PaymentMethod.COD,
            DeliveryConfirmCode = "555666"
        };

        var ex = Assert.Throws<DomainException>(() =>
            order.TransitionByDriver(driverId, OrderStatus.Delivered, codCollected: false, deliveryCode: "555666"));
        Assert.Equal(422, ex.StatusCode);
        Assert.Equal("cod_required", ex.ErrorCode);
    }

    [Fact]
    public void Order_CustomerCancelAfterPreparing_Throws422()
    {
        var customerId = Guid.NewGuid();
        var order = new Order { Code = "FCL-TEST-002", CustomerId = customerId, Status = OrderStatus.Preparing };

        var ex = Assert.Throws<DomainException>(() => order.CancelByCustomer(customerId, "Đổi ý"));
        Assert.Equal(422, ex.StatusCode);
        Assert.Equal("cannot_cancel", ex.ErrorCode);
    }

    [Fact]
    public void Order_RestaurantRejectWithoutReason_Throws422()
    {
        var ownerId = Guid.NewGuid();
        var order = new Order
        {
            Code = "FCL-TEST-003",
            Status = OrderStatus.Pending,
            Restaurant = new Restaurant { OwnerUserId = ownerId }
        };

        var ex = Assert.Throws<DomainException>(() => order.TransitionByRestaurant(ownerId, OrderStatus.Cancelled, "   "));
        Assert.Equal(422, ex.StatusCode);
        Assert.Equal("reason_required", ex.ErrorCode);
    }

    [Fact]
    public void Wallet_PayAndRefund_UpdatesBalanceAndRecordsTransactions()
    {
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var wallet = new Wallet { UserId = userId, Balance = 100000 };

        var payTx = wallet.PayForOrder(orderId, "FCL-01", 60000);
        var refundTx = wallet.RefundOrder(orderId, "FCL-01", 60000, "Khách hủy");

        Assert.Equal(100000m, wallet.Balance);
        Assert.Equal(WalletTxType.OrderPayment, payTx.Type);
        Assert.Equal(-60000m, payTx.Amount);
        Assert.Equal(WalletTxType.Refund, refundTx.Type);
        Assert.Equal(60000m, refundTx.Amount);
        Assert.Throws<DomainException>(() => wallet.PayForOrder(orderId, "FCL-02", 999999));
    }

    [Fact]
    public void Coupon_ExpiredOrBelowMinOrder_Throws422()
    {
        var expired = new Coupon { Code = "OLD", IsActive = true, ExpiresAt = DateTime.UtcNow.AddDays(-1), UsageLimit = 10, MinOrder = 50000 };
        var active = new Coupon { Code = "MIN100K", IsActive = true, ExpiresAt = DateTime.UtcNow.AddDays(10), UsageLimit = 10, MinOrder = 100000 };

        Assert.Equal("coupon_expired", Assert.Throws<DomainException>(() => expired.EnsureApplicable(100000)).ErrorCode);
        Assert.Equal("coupon_min_order", Assert.Throws<DomainException>(() => active.EnsureApplicable(50000)).ErrorCode);
    }
}
