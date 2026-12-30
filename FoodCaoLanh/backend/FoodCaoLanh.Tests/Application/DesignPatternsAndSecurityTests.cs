using System.Text.Json;
using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Application.Patterns;
using FoodCaoLanh.Application.Services;
using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Domain.Exceptions;
using FoodCaoLanh.Domain.Patterns;
using FoodCaoLanh.Domain.ValueObjects;
using FoodCaoLanh.Infrastructure.Caching;
using FoodCaoLanh.Infrastructure.Security;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace FoodCaoLanh.Tests.Application;

/// <summary>
/// Unit Tests với Moq cho Application Services, Design Patterns (Factory, Strategy, Observer, Decorator, Builder),
/// Cache-Aside, Argon2id (64MB/3/2) và Signed QR HMAC-SHA256 15 phút.
/// </summary>
public class DesignPatternsAndSecurityTests
{
    [Fact]
    public void DiscountStrategyFactory_ResolvesFixedAndPercentStrategies()
    {
        var factory = new DiscountStrategyFactory(new IDiscountStrategy[]
        {
            new FixedDiscountStrategy(),
            new PercentDiscountStrategy()
        });
        var subtotal = new Money(120000);
        var fixedCoupon = new Coupon { DiscountType = DiscountType.Fixed, DiscountValue = 15000 };
        var percentCoupon = new Coupon { DiscountType = DiscountType.Percent, DiscountValue = 10 };

        Assert.Equal(15000m, factory.Resolve(DiscountType.Fixed).Calculate(subtotal, fixedCoupon).Amount);
        Assert.Equal(12000m, factory.Resolve(DiscountType.Percent).Calculate(subtotal, percentCoupon).Amount);
    }

    [Fact]
    public void ShippingStrategy_MatchesTieredDistanceRule()
    {
        var strategy = new TieredDistanceShippingStrategy();
        var rules = new List<ShippingRule>
        {
            new() { MinKm = 0, MaxKm = 2, Fee = 12000 },
            new() { MinKm = 2, MaxKm = 5, Fee = 18000 }
        };

        Assert.Equal(12000m, strategy.Calculate(1.5, rules).Amount);
        Assert.Equal(18000m, strategy.Calculate(3.8, rules).Amount);
    }

    [Fact]
    public void OrderBuilder_BuildsValidOrderWithInitialLogAndSixDigitCode()
    {
        var restId = Guid.NewGuid();
        var addr = new CustomerAddress { Id = Guid.NewGuid(), AddressText = "P.1, TP. Cao Lãnh", Lat = 10.4565, Lng = 105.6319 };

        var order = new OrderBuilder()
            .ForCustomer(Guid.NewGuid())
            .AtRestaurant(restId)
            .DeliverTo(addr, 2.5)
            .WithPaymentMethod(PaymentMethod.COD)
            .WithPricing(new Money(80000), new Money(18000), new Money(15000), "CAOLANH15K")
            .AddItem(restId, new OrderItem { MenuItemId = Guid.NewGuid(), ItemName = "Phở Bò", UnitPrice = 40000, Quantity = 2 })
            .Build();

        Assert.StartsWith("FCL-", order.Code);
        Assert.Equal(83000m, order.Total);
        Assert.Equal(6, order.DeliveryConfirmCode.Length);
        Assert.True(order.DeliveryConfirmCode.All(char.IsAsciiDigit));
        Assert.Single(order.StatusLogs);
        Assert.Equal("Pending", order.StatusLogs[0].ToStatus);
    }

    [Fact]
    public void OrderMapper_ShowsSixDigitCodeToCustomerAndAdmin_HidesFromDriverAndRestaurant()
    {
        var order = new Order { Code = "FCL-MAP-01", DeliveryConfirmCode = "778899" };

        static string? ExtractCode(object mapped)
        {
            var json = JsonSerializer.Serialize(mapped);
            using var doc = JsonDocument.Parse(json);
            var prop = doc.RootElement.GetProperty("deliveryConfirmCode");
            return prop.ValueKind == JsonValueKind.Null ? null : prop.GetString();
        }

        Assert.Equal("778899", ExtractCode(OrderMapper.MapOrder(order, UserRole.Customer)));
        Assert.Equal("778899", ExtractCode(OrderMapper.MapOrder(order, UserRole.Admin)));
        Assert.Null(ExtractCode(OrderMapper.MapOrder(order, UserRole.Driver)));
        Assert.Null(ExtractCode(OrderMapper.MapOrder(order, UserRole.Restaurant)));
    }

    [Fact]
    public async Task DriverService_AcceptOrder_WhenAlreadyHoldingTwoOrders_Throws409UsingMoq()
    {
        // Arrange (QT02 Application-layer Moq test)
        var driverId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var driverRepo = new Mock<IDriverRepository>();
        driverRepo.Setup(r => r.GetByUserIdAsync(driverId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Driver { UserId = driverId, FullName = "Shipper Test", ApprovalStatus = ApprovalStatus.Approved, IsOnline = true });

        var orderRepo = new Mock<IOrderRepository>();
        orderRepo.Setup(r => r.CountActiveOrdersForDriverAsync(driverId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(u => u.Drivers).Returns(driverRepo.Object);
        uow.SetupGet(u => u.Orders).Returns(orderRepo.Object);

        var events = new Mock<IOrderEventPublisher>();
        var service = new DriverService(uow.Object, events.Object);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<DomainException>(() => service.AcceptOrderAsync(driverId, orderId));
        Assert.Equal(409, ex.StatusCode);
        Assert.Equal("max_concurrent_orders_reached", ex.ErrorCode);
        orderRepo.Verify(r => r.TryAcceptOrderAtomicAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MemoryCacheService_CachesAndInvalidatesByPrefix()
    {
        using var mem = new MemoryCache(new MemoryCacheOptions());
        var cache = new MemoryCacheService(mem);
        var calls = 0;

        var first = await cache.GetOrCreateAsync("restaurants:public:catalog", TimeSpan.FromMinutes(1), _ => Task.FromResult(++calls));
        var second = await cache.GetOrCreateAsync("restaurants:public:catalog", TimeSpan.FromMinutes(1), _ => Task.FromResult(++calls));
        Assert.Equal(1, first);
        Assert.Equal(1, second);

        cache.RemoveByPrefix("restaurants:");
        var third = await cache.GetOrCreateAsync("restaurants:public:catalog", TimeSpan.FromMinutes(1), _ => Task.FromResult(++calls));
        Assert.Equal(2, third);
    }

    [Fact]
    public async Task OrderEventPublisher_NotifiesAllRegisteredObservers_UsingMoq()
    {
        var obs1 = new Mock<IOrderStatusObserver>();
        var obs2 = new Mock<IOrderStatusObserver>();
        var publisher = new OrderEventPublisher(new[] { obs1.Object, obs2.Object });
        var evt = new OrderDomainEvent(OrderEventType.Created, new Order { Code = "FCL-OBS-01" });

        await publisher.PublishAsync(evt);

        obs1.Verify(o => o.HandleAsync(evt, It.IsAny<CancellationToken>()), Times.Once);
        obs2.Verify(o => o.HandleAsync(evt, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LoggingOrderServiceDecorator_DelegatesConfirmDelivery_UsingMoq()
    {
        var inner = new Mock<IOrderService>();
        var logger = new Mock<ILogger<LoggingOrderServiceDecorator>>();
        var driverId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var req = new ConfirmDeliveryRequest("482916", true);
        var expected = new { status = "Delivered" };

        inner.Setup(s => s.ConfirmDeliveryAsync(driverId, orderId, req, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var decorator = new LoggingOrderServiceDecorator(inner.Object, logger.Object);
        var actual = await decorator.ConfirmDeliveryAsync(driverId, orderId, req);

        Assert.Same(expected, actual);
        inner.Verify(s => s.ConfirmDeliveryAsync(driverId, orderId, req, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void Argon2PasswordHasher_UsesCodeLab64MbParametersAndVerifiesCorrectly()
    {
        var hasher = new Argon2PasswordHasher();

        var hash1 = hasher.Hash("FoodCL#123");
        var hash2 = hasher.Hash("FoodCL#123");

        Assert.StartsWith("$argon2id$v=19$m=65536,t=3,p=2$", hash1);
        Assert.NotEqual(hash1, hash2);
        Assert.True(hasher.Verify("FoodCL#123", hash1));
        Assert.False(hasher.Verify("WrongPass#1", hash1));
    }

    [Fact]
    public void SignedQrService_GeneratesVerifiesAndRejectsTamperedOrExpiredQr()
    {
        var qrService = new SignedQrService(new JwtSettings
        {
            Key = "FoodCaoLanh_Test_Key_AtLeast_32_Chars_Long!",
            QrSigningKey = "FoodCaoLanh_QR_Test_Secret_Key_32Chars!"
        });
        var orderId = Guid.NewGuid();

        var qr = qrService.GenerateOrderQr(orderId, "FCL-QR-001", "PICKUP_HANDOVER", validMinutes: 15);
        var verifyOk = qrService.VerifyOrderQr(orderId, qr.SignedPayload);
        Assert.True(verifyOk.IsValid);
        Assert.Equal("FCL-QR-001", verifyOk.OrderCode);

        // Giả mạo chữ ký -> 400
        var tampered = qr.SignedPayload[..^2] + "XX";
        var tamperEx = Assert.Throws<DomainException>(() => qrService.VerifyOrderQr(orderId, tampered));
        Assert.Equal(400, tamperEx.StatusCode);
        Assert.Equal("qr_signature_invalid", tamperEx.ErrorCode);

        // Sai đơn hàng -> 400
        var mismatchEx = Assert.Throws<DomainException>(() => qrService.VerifyOrderQr(Guid.NewGuid(), qr.SignedPayload));
        Assert.Equal(400, mismatchEx.StatusCode);
        Assert.Equal("qr_order_mismatch", mismatchEx.ErrorCode);

        // Hết hạn -> 400
        var expiredQr = qrService.GenerateOrderQr(orderId, "FCL-QR-001", "PICKUP_HANDOVER", validMinutes: -1);
        var expEx = Assert.Throws<DomainException>(() => qrService.VerifyOrderQr(orderId, expiredQr.SignedPayload));
        Assert.Equal(400, expEx.StatusCode);
        Assert.Equal("qr_expired", expEx.ErrorCode);
    }
}
