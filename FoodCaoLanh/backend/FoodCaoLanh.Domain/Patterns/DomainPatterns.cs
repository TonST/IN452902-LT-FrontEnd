using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Domain.Exceptions;
using FoodCaoLanh.Domain.ValueObjects;

namespace FoodCaoLanh.Domain.Patterns;

// =========================================================================
// STRATEGY PATTERN (Behavioral) + OCP (Open/Closed Principle)
// =========================================================================

public interface IDiscountStrategy
{
    DiscountType SupportedType { get; }
    Money Calculate(Money subtotal, Coupon coupon);
}

public sealed class FixedDiscountStrategy : IDiscountStrategy
{
    public DiscountType SupportedType => DiscountType.Fixed;

    public Money Calculate(Money subtotal, Coupon coupon) =>
        Money.Min(new Money(coupon.DiscountValue), subtotal);
}

public sealed class PercentDiscountStrategy : IDiscountStrategy
{
    public DiscountType SupportedType => DiscountType.Percent;

    public Money Calculate(Money subtotal, Coupon coupon)
    {
        var raw = Math.Round(subtotal.Amount * coupon.DiscountValue / 100m, 0, MidpointRounding.AwayFromZero);
        return Money.Min(new Money(raw), subtotal);
    }
}

// =========================================================================
// FACTORY PATTERN (Creational) — Tạo chiến lược tính giảm giá theo DiscountType
// =========================================================================

public interface IDiscountStrategyFactory
{
    IDiscountStrategy Resolve(DiscountType discountType);
}

public sealed class DiscountStrategyFactory : IDiscountStrategyFactory
{
    private readonly IReadOnlyDictionary<DiscountType, IDiscountStrategy> _strategies;

    public DiscountStrategyFactory(IEnumerable<IDiscountStrategy> strategies)
    {
        _strategies = strategies.ToDictionary(s => s.SupportedType);
    }

    public IDiscountStrategy Resolve(DiscountType discountType) =>
        _strategies.TryGetValue(discountType, out var strategy)
            ? strategy
            : throw new DomainException(422, "unsupported_discount_type", $"Loại giảm giá {discountType} chưa được hỗ trợ.");
}

// =========================================================================
// STRATEGY PATTERN — Tính phí vận chuyển theo khoảng cách km
// =========================================================================

public interface IShippingFeeStrategy
{
    Money Calculate(double distanceKm, IReadOnlyCollection<ShippingRule> rules);
}

public sealed class TieredDistanceShippingStrategy : IShippingFeeStrategy
{
    private const decimal DefaultFallbackFee = 18000m;

    public Money Calculate(double distanceKm, IReadOnlyCollection<ShippingRule> rules)
    {
        var ordered = rules.OrderBy(r => r.MinKm).ToList();
        var match = ordered.FirstOrDefault(r => distanceKm >= r.MinKm && distanceKm <= r.MaxKm)
            ?? ordered.LastOrDefault();
        return new Money(match?.Fee ?? DefaultFallbackFee);
    }
}

// =========================================================================
// BUILDER PATTERN (Creational) — Khởi tạo Order Aggregate hợp lệ & bất biến
// =========================================================================

public sealed class OrderBuilder
{
    private Guid _customerId;
    private Guid _restaurantId;
    private CustomerAddress? _address;
    private PaymentMethod _paymentMethod = PaymentMethod.COD;
    private string? _couponCode;
    private string? _note;
    private Money _subtotal = Money.Zero;
    private Money _shippingFee = Money.Zero;
    private Money _discount = Money.Zero;
    private double _distanceKm;
    private readonly List<OrderItem> _items = new();
    private readonly List<Guid> _itemRestaurantIds = new();
    private string? _explicitDeliveryCode;

    public OrderBuilder ForCustomer(Guid customerId) { _customerId = customerId; return this; }
    public OrderBuilder AtRestaurant(Guid restaurantId) { _restaurantId = restaurantId; return this; }
    public OrderBuilder DeliverTo(CustomerAddress address, double distanceKm) { _address = address; _distanceKm = distanceKm; return this; }
    public OrderBuilder WithPaymentMethod(PaymentMethod method) { _paymentMethod = method; return this; }
    public OrderBuilder WithPricing(Money subtotal, Money shippingFee, Money discount, string? couponCode)
    {
        _subtotal = subtotal;
        _shippingFee = shippingFee;
        _discount = discount;
        _couponCode = couponCode;
        return this;
    }
    public OrderBuilder WithNote(string? note) { _note = note?.Trim(); return this; }
    public OrderBuilder WithDeliveryCode(DeliveryCode code) { _explicitDeliveryCode = code.Value; return this; }

    public OrderBuilder AddItem(Guid itemRestaurantId, OrderItem item)
    {
        _itemRestaurantIds.Add(itemRestaurantId);
        _items.Add(item);
        return this;
    }

    public OrderBuilder AddItems(IEnumerable<OrderItem> items) { _items.AddRange(items); return this; }

    public Order Build()
    {
        if (_customerId == Guid.Empty) throw new DomainException(422, "invalid_customer", "Thiếu thông tin khách hàng.");
        if (_restaurantId == Guid.Empty) throw new DomainException(422, "invalid_restaurant", "Thiếu thông tin quán ăn.");
        if (_address == null) throw new DomainException(422, "address_not_found", "Thiếu địa chỉ giao hàng.");
        if (_items.Count == 0) throw new DomainException(422, "empty_cart", "Đơn hàng phải có ít nhất 1 món.");

        // QT01 (ĐT18): Kiểm tra toàn bộ món thuộc đúng 1 quán ăn duy nhất
        if (_itemRestaurantIds.Count > 0)
            Order.EnsureSingleRestaurant(_restaurantId, _itemRestaurantIds);

        var total = _subtotal.Add(_shippingFee).SubtractFloorZero(_discount);
        var order = new Order
        {
            Code = OrderCode.Generate().Value,
            CustomerId = _customerId,
            RestaurantId = _restaurantId,
            Status = OrderStatus.Pending,
            Subtotal = _subtotal.Amount,
            ShippingFee = _shippingFee.Amount,
            Discount = _discount.Amount,
            Total = total.Amount,
            CouponCode = _couponCode,
            PaymentMethod = _paymentMethod,
            PaymentStatus = PaymentStatus.Unpaid,
            DeliveryAddressId = _address.Id,
            DeliveryAddressText = _address.AddressText,
            DeliveryLat = _address.Lat,
            DeliveryLng = _address.Lng,
            DistanceKm = _distanceKm,
            Note = _note,
            DeliveryConfirmCode = _explicitDeliveryCode ?? DeliveryCode.Generate().Value,
            Items = _items
        };

        order.StatusLogs.Add(new OrderStatusLog
        {
            OrderId = order.Id,
            FromStatus = "New",
            ToStatus = OrderStatus.Pending.ToString(),
            ActorUserId = _customerId,
            ActorRole = UserRole.Customer.ToString(),
            Reason = "Khách đặt đơn mới"
        });

        return order;
    }
}
