using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Application.Patterns;
using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Domain.Exceptions;
using FoodCaoLanh.Domain.Patterns;
using FoodCaoLanh.Domain.ValueObjects;

namespace FoodCaoLanh.Application.Services;

/// <summary>
/// Điều phối đặt đơn (QT01 một quán/đơn), tính phí (Strategy + Factory + Cache-Aside),
/// dựng đơn (Builder + mã 6 số QT03), thanh toán (Strategy), phát sự kiện (Observer),
/// và xác thực bàn giao 2 lớp (QR ký số HMAC-SHA256 tại quán + Mã 6 số khi giao khách).
/// </summary>
public sealed class OrderService : IOrderService
{
    public const string ShippingRulesCacheKey = "shipping:rules";

    private readonly IUnitOfWork _uow;
    private readonly IDiscountStrategyFactory _discountFactory;
    private readonly IShippingFeeStrategy _shippingStrategy;
    private readonly IPaymentStrategyFactory _paymentFactory;
    private readonly IOrderEventPublisher _events;
    private readonly ISignedQrService _qrService;
    private readonly ICacheService _cache;

    public OrderService(
        IUnitOfWork uow,
        IDiscountStrategyFactory discountFactory,
        IShippingFeeStrategy shippingStrategy,
        IPaymentStrategyFactory paymentFactory,
        IOrderEventPublisher events,
        ISignedQrService qrService,
        ICacheService cache)
    {
        _uow = uow;
        _discountFactory = discountFactory;
        _shippingStrategy = shippingStrategy;
        _paymentFactory = paymentFactory;
        _events = events;
        _qrService = qrService;
        _cache = cache;
    }

    private async Task<Money> ResolveShippingFeeAsync(double km, CancellationToken ct)
    {
        var rules = await _cache.GetOrCreateAsync(
            ShippingRulesCacheKey,
            TimeSpan.FromMinutes(5),
            token => _uow.ShippingRules.ListAsync(null, token),
            ct);
        return _shippingStrategy.Calculate(km, rules);
    }

    private async Task<(Money Discount, Coupon? Coupon)> EvaluateCouponAsync(string? code, Money subtotal, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code)) return (Money.Zero, null);
        var normalized = code.Trim().ToUpperInvariant();
        var coupon = (await _uow.Coupons.ListAsync(c => c.Code == normalized, ct)).FirstOrDefault()
            ?? throw new DomainException(404, "coupon_not_found", $"Mã giảm giá '{normalized}' không tồn tại.");

        coupon.EnsureApplicable(subtotal.Amount);
        var strategy = _discountFactory.Resolve(coupon.DiscountType);
        return (strategy.Calculate(subtotal, coupon), coupon);
    }

    public async Task<object> QuoteAsync(Guid customerId, OrderQuoteRequest req, CancellationToken ct = default)
    {
        if (req.Items == null || req.Items.Count == 0)
            throw new DomainException(422, "empty_cart", "Giỏ hàng không được trống.");

        var rest = await _uow.Restaurants.FindByIdAsync(req.RestaurantId, ct)
            ?? throw new DomainException(404, "restaurant_not_found", "Không tìm thấy quán ăn.");
        rest.EnsureAcceptingOrders();

        var addr = (await _uow.CustomerAddresses.ListAsync(a => a.Id == req.DeliveryAddressId && a.CustomerId == customerId, ct)).FirstOrDefault()
            ?? throw new DomainException(404, "address_not_found", "Không tìm thấy địa chỉ giao hàng.");

        var menuItems = await _uow.Restaurants.ListMenuItemsByIdsAsync(req.Items.Select(i => i.MenuItemId).Distinct(), ct);

        decimal subtotalRaw = 0;
        var itemRestaurantIds = new List<Guid>();
        foreach (var line in req.Items)
        {
            if (line.Quantity <= 0) throw new DomainException(422, "invalid_qty", "Số lượng món phải lớn hơn 0.");
            var mi = menuItems.FirstOrDefault(m => m.Id == line.MenuItemId)
                ?? throw new DomainException(404, "item_not_found", "Món ăn không tồn tại.");
            itemRestaurantIds.Add(mi.RestaurantId);
            if (!mi.IsAvailable)
                throw new DomainException(422, "item_unavailable", $"Món '{mi.Name}' hiện đã hết hàng.");
            subtotalRaw += mi.Price * line.Quantity;
        }

        // QT01: Kiểm tra toàn bộ món thuộc đúng một quán (Domain invariant)
        Order.EnsureSingleRestaurant(rest.Id, itemRestaurantIds);

        var subtotal = new Money(subtotalRaw);
        var km = rest.GetCoordinate().DistanceToKm(addr.ToCoordinate());
        var shippingFee = await ResolveShippingFeeAsync(km, ct);
        var (discount, _) = await EvaluateCouponAsync(req.CouponCode, subtotal, ct);
        var total = subtotal.Add(shippingFee).SubtractFloorZero(discount);

        return new
        {
            distanceKm = km,
            etaMinutes = GeoCoordinate.EstimateDeliveryMinutes(km),
            subtotal = subtotal.Amount,
            shippingFee = shippingFee.Amount,
            discount = discount.Amount,
            total = total.Amount
        };
    }

    public async Task<object> CreateAsync(Guid customerId, CreateOrderRequest req, CancellationToken ct = default)
    {
        if (req.Items == null || req.Items.Count == 0)
            throw new DomainException(422, "empty_cart", "Vui lòng chọn ít nhất một món.");

        await using var tx = await _uow.BeginTransactionAsync(ct);

        var rest = await _uow.Restaurants.FindByIdAsync(req.RestaurantId, ct)
            ?? throw new DomainException(404, "restaurant_not_found", "Quán ăn không tồn tại hoặc chưa được duyệt.");
        rest.EnsureAcceptingOrders();

        var addr = (await _uow.CustomerAddresses.ListAsync(a => a.Id == req.DeliveryAddressId && a.CustomerId == customerId, ct)).FirstOrDefault()
            ?? throw new DomainException(404, "address_not_found", "Vui lòng chọn địa chỉ giao hàng hợp lệ.");

        var menuItems = await _uow.Restaurants.ListMenuItemsByIdsAsync(req.Items.Select(i => i.MenuItemId).Distinct(), ct);

        decimal subtotalRaw = 0;
        var builder = new OrderBuilder()
            .ForCustomer(customerId)
            .AtRestaurant(rest.Id);

        foreach (var line in req.Items)
        {
            if (line.Quantity <= 0) throw new DomainException(422, "invalid_qty", "Số lượng phải lớn hơn 0.");
            var mi = menuItems.FirstOrDefault(m => m.Id == line.MenuItemId)
                ?? throw new DomainException(404, "item_not_found", "Không tìm thấy món ăn.");
            if (!mi.IsAvailable)
                throw new DomainException(422, "item_unavailable", $"Món '{mi.Name}' đã tạm hết hàng.");

            subtotalRaw += mi.Price * line.Quantity;
            builder.AddItem(mi.RestaurantId, new OrderItem
            {
                MenuItemId = mi.Id,
                ItemName = mi.Name,
                UnitPrice = mi.Price,
                Quantity = line.Quantity,
                Note = line.Note?.Trim()
            });
        }

        var subtotal = new Money(subtotalRaw);
        var km = rest.GetCoordinate().DistanceToKm(addr.ToCoordinate());
        var shippingFee = await ResolveShippingFeeAsync(km, ct);
        var (discount, coupon) = await EvaluateCouponAsync(req.CouponCode, subtotal, ct);

        // Builder Pattern kiểm tra QT01 (một quán/đơn) & tự sinh mã 6 số QT03
        var order = builder
            .DeliverTo(addr, km)
            .WithPaymentMethod(req.PaymentMethod)
            .WithPricing(subtotal, shippingFee, discount, coupon?.Code)
            .WithNote(req.Note)
            .Build();

        // Strategy + Factory Pattern xử lý thanh toán (COD / Wallet)
        var paymentStrategy = _paymentFactory.Resolve(req.PaymentMethod);
        await paymentStrategy.ProcessPaymentAsync(order, _uow, ct);

        coupon?.Consume();
        _uow.Orders.Add(order);

        await _uow.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        order.Restaurant = rest;
        await _events.PublishAsync(new OrderDomainEvent(OrderEventType.Created, order), ct);

        return await GetDetailAsync(customerId, UserRole.Customer, order.Id, ct);
    }

    public async Task<object> GetDetailAsync(Guid actorId, UserRole role, Guid orderId, CancellationToken ct = default)
    {
        var o = await _uow.Orders.GetFullDetailAsync(orderId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy đơn hàng.");

        if (!o.CanBeViewedBy(actorId, role))
            throw new DomainException(403, "forbidden", "Bạn không có quyền xem đơn hàng này.");

        return OrderMapper.MapOrder(o, role);
    }

    public async Task<List<object>> ListForCustomerAsync(Guid customerId, CancellationToken ct = default) =>
        (await _uow.Orders.ListForCustomerAsync(customerId, ct))
            .Select(o => OrderMapper.MapOrder(o, UserRole.Customer))
            .ToList();

    public async Task<List<object>> ListForRestaurantAsync(Guid ownerId, Guid? restaurantId, CancellationToken ct = default)
    {
        var ownedIds = (await _uow.Restaurants.ListAsync(r => r.OwnerUserId == ownerId, ct)).Select(r => r.Id).ToList();
        var filterIds = restaurantId.HasValue && ownedIds.Contains(restaurantId.Value) ? new List<Guid> { restaurantId.Value } : ownedIds;
        return (await _uow.Orders.ListForRestaurantsAsync(filterIds, ct))
            .Select(o => OrderMapper.MapOrder(o, UserRole.Restaurant))
            .ToList();
    }

    public async Task<object> UpdateStatusAsync(Guid actorId, UserRole role, Guid orderId, UpdateOrderStatusRequest req, CancellationToken ct = default)
    {
        if (role == UserRole.Driver && req.Status == OrderStatus.Delivered)
        {
            return await ConfirmDeliveryAsync(
                actorId,
                orderId,
                new ConfirmDeliveryRequest(req.DeliveryCode ?? string.Empty, req.CodCollected, req.Reason),
                ct);
        }

        var o = await _uow.Orders.GetWithRestaurantAsync(orderId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy đơn hàng.");

        var previousStatus = o.Status;
        OrderStatusLog log;

        if (role == UserRole.Restaurant)
        {
            log = o.TransitionByRestaurant(actorId, req.Status, req.Reason);
            if (req.Status == OrderStatus.Cancelled)
            {
                var paymentStrategy = _paymentFactory.Resolve(o.PaymentMethod);
                await paymentStrategy.RefundIfApplicableAsync(o, "Quán từ chối đơn: " + req.Reason, _uow, ct);
            }
        }
        else if (role == UserRole.Driver)
        {
            log = o.TransitionByDriver(actorId, req.Status, req.CodCollected, req.DeliveryCode, req.Reason);
        }
        else
        {
            throw new DomainException(403, "forbidden", "Vai trò này không có quyền đổi trạng thái qua endpoint này.");
        }

        _uow.Orders.AddStatusLog(log);
        await _uow.SaveChangesAsync(ct);

        await _events.PublishAsync(new OrderDomainEvent(OrderEventType.StatusChanged, o, previousStatus, req.Reason), ct);

        return await GetDetailAsync(actorId, role, o.Id, ct);
    }

    /// <summary>
    /// QT03 (ĐT18 - FoodHub): Shipper nhập mã 6 số khách đọc để xác nhận đã nhận hàng.
    /// Lưu lại số lần nhập sai vào CSDL ngay cả khi sai mã để chống đoán vét cạn.
    /// </summary>
    public async Task<object> ConfirmDeliveryAsync(Guid driverId, Guid orderId, ConfirmDeliveryRequest req, CancellationToken ct = default)
    {
        var o = await _uow.Orders.GetWithRestaurantAsync(orderId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy đơn hàng.");

        var previousStatus = o.Status;
        OrderStatusLog log;
        try
        {
            log = o.ConfirmDeliveryByDriver(driverId, req.DeliveryCode, req.CodCollected, req.Reason);
        }
        catch (DomainException ex) when (ex.ErrorCode == "invalid_delivery_code")
        {
            await _uow.SaveChangesAsync(ct);
            throw;
        }

        _uow.Orders.AddStatusLog(log);
        await _uow.SaveChangesAsync(ct);

        await _events.PublishAsync(new OrderDomainEvent(OrderEventType.StatusChanged, o, previousStatus, log.Reason), ct);
        return await GetDetailAsync(driverId, UserRole.Driver, o.Id, ct);
    }

    /// <summary>Khách hàng cấp lại mã xác nhận 6 số mới cho đơn hàng đang giao.</summary>
    public async Task<RegenerateDeliveryCodeResponse> RegenerateDeliveryCodeAsync(Guid customerId, Guid orderId, CancellationToken ct = default)
    {
        var o = await _uow.Orders.FindByIdAsync(orderId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy đơn hàng.");

        var newCode = o.RegenerateDeliveryCode(customerId);
        await _uow.SaveChangesAsync(ct);
        return new RegenerateDeliveryCodeResponse(o.Id, o.Code, newCode);
    }

    public async Task<object> CustomerCancelAsync(Guid customerId, Guid orderId, string? reason, CancellationToken ct = default)
    {
        var o = await _uow.Orders.GetWithRestaurantAsync(orderId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy đơn hàng.");

        var previous = o.Status;
        var log = o.CancelByCustomer(customerId, reason);

        var paymentStrategy = _paymentFactory.Resolve(o.PaymentMethod);
        await paymentStrategy.RefundIfApplicableAsync(o, "Khách hủy đơn", _uow, ct);

        _uow.Orders.AddStatusLog(log);
        await _uow.SaveChangesAsync(ct);

        await _events.PublishAsync(new OrderDomainEvent(OrderEventType.CancelledByCustomer, o, previous, reason), ct);
        return await GetDetailAsync(customerId, UserRole.Customer, o.Id, ct);
    }

    public async Task<object> CreateReviewAsync(Guid customerId, Guid orderId, CreateReviewRequest req, CancellationToken ct = default)
    {
        var o = await _uow.Orders.GetWithReviewAsync(orderId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy đơn hàng.");

        var rv = o.AddReview(customerId, req.RestaurantRating, req.DriverRating, req.Comment);
        _uow.Orders.AddReview(rv);
        await _uow.SaveChangesAsync(ct);
        _cache.RemoveByPrefix("restaurants:");
        return new { rv.Id, rv.OrderId, rv.RestaurantRating, rv.DriverRating, rv.Comment, rv.CreatedAt };
    }

    /// <summary>Chương 5: Tạo mã QR bàn giao tại quán có chữ ký số HMAC-SHA256 và thời hạn 15 phút.</summary>
    public async Task<HandoverQrResponse> GenerateHandoverQrAsync(Guid actorId, UserRole role, Guid orderId, CancellationToken ct = default)
    {
        var o = await _uow.Orders.GetFullDetailAsync(orderId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy đơn hàng.");
        if (!o.CanBeViewedBy(actorId, role))
            throw new DomainException(403, "forbidden", "Bạn không có quyền tạo mã QR cho đơn hàng này.");

        var purpose = o.Status is OrderStatus.WaitingForDriver or OrderStatus.DriverAccepted or OrderStatus.ArrivedAtRestaurant
            ? "PICKUP_HANDOVER"
            : "DELIVERY_CONFIRM";

        return _qrService.GenerateOrderQr(o.Id, o.Code, purpose, validMinutes: 15);
    }

    /// <summary>Chương 5: Xác thực chữ ký số HMAC-SHA256 & thời hạn QR bàn giao, chặn quét trùng (409).</summary>
    public async Task<VerifyQrResponse> VerifyHandoverQrAsync(Guid actorId, UserRole role, Guid orderId, VerifyQrRequest req, CancellationToken ct = default)
    {
        var o = await _uow.Orders.GetFullDetailAsync(orderId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy đơn hàng.");
        if (!o.CanBeViewedBy(actorId, role))
            throw new DomainException(403, "forbidden", "Bạn không có quyền xác thực QR cho đơn hàng này.");

        // 1. Kiểm tra chữ ký HMAC-SHA256 trước, sau đó kiểm tra hết hạn (CodeLab Ch5)
        var result = _qrService.VerifyOrderQr(o.Id, req.SignedPayload);

        // 2. Chặn quét trùng (409 Conflict) & lưu dấu vết thời điểm xác nhận bàn giao tại quán
        o.MarkPickupQrVerified(actorId, role);
        await _uow.SaveChangesAsync(ct);
        return result;
    }
}
