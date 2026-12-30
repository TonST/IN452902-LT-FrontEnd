using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Application.Patterns;
using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Domain.Exceptions;
using FoodCaoLanh.Domain.ValueObjects;

namespace FoodCaoLanh.Application.Services;

/// <summary>
/// Quản lý hồ sơ, định vị và nhận/giao đơn cho Shipper.
/// Tuân thủ QT02 (ĐT18 - FoodHub): Shipper nhận tối đa 2 đơn hàng cùng lúc với khóa nguyên tử Atomic SQL.
/// </summary>
public sealed class DriverService : IDriverService
{
    private readonly IUnitOfWork _uow;
    private readonly IOrderEventPublisher _events;

    public DriverService(IUnitOfWork uow, IOrderEventPublisher events)
    {
        _uow = uow;
        _events = events;
    }

    public async Task<object> GetProfileAsync(Guid driverId, CancellationToken ct = default)
    {
        var d = await _uow.Drivers.GetByUserIdAsync(driverId, includeUser: true, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy hồ sơ tài xế.");
        var activeOrders = await _uow.Orders.ListActiveOrdersForDriverAsync(driverId, ct);
        var mappedActive = activeOrders.Select(o => OrderMapper.MapOrder(o, UserRole.Driver)).ToList();

        return new
        {
            d.UserId,
            d.FullName,
            phone = d.User.Phone,
            d.VehicleType,
            d.PlateNumber,
            approvalStatus = d.ApprovalStatus.ToString(),
            d.IsOnline,
            d.CurrentLat,
            d.CurrentLng,
            activeOrderCount = mappedActive.Count,
            maxConcurrentOrders = Driver.MaxConcurrentOrders,
            activeOrders = mappedActive,
            activeOrder = mappedActive.FirstOrDefault()
        };
    }

    public async Task<object> SetAvailabilityAsync(Guid driverId, bool isOnline, CancellationToken ct = default)
    {
        var d = await _uow.Drivers.GetByUserIdAsync(driverId, includeUser: false, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy tài xế.");
        d.SetAvailability(isOnline);
        await _uow.SaveChangesAsync(ct);
        return new { d.UserId, d.IsOnline };
    }

    public async Task<object> UpdateLocationAsync(Guid driverId, double lat, double lng, CancellationToken ct = default)
    {
        var d = await _uow.Drivers.GetByUserIdAsync(driverId, includeUser: false, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy tài xế.");
        d.UpdateLocation(new GeoCoordinate(lat, lng));
        await _uow.SaveChangesAsync(ct);
        return new { d.UserId, d.CurrentLat, d.CurrentLng };
    }

    public async Task<List<object>> ListAvailableOrdersAsync(Guid driverId, CancellationToken ct = default)
    {
        var d = await _uow.Drivers.GetByUserIdAsync(driverId, includeUser: false, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy tài xế.");
        if (!d.IsOnline) return new List<object>();

        var driverPos = d.GetCoordinate();
        var waiting = await _uow.Orders.ListWaitingForDriverAsync(ct);

        return waiting.Select(o =>
        {
            var pickupKm = driverPos.DistanceToKm(o.Restaurant.GetCoordinate());
            return (PickupKm: pickupKm, Item: (object)new
            {
                o.Id,
                o.Code,
                restaurantName = o.Restaurant.Name,
                restaurantAddress = o.Restaurant.Address,
                o.DeliveryAddressText,
                pickupDistanceKm = pickupKm,
                deliveryDistanceKm = o.DistanceKm,
                o.ShippingFee,
                o.Total,
                paymentMethod = o.PaymentMethod.ToString(),
                itemCount = o.Items.Sum(i => i.Quantity),
                o.CreatedAt
            });
        }).OrderBy(x => x.PickupKm).Select(x => x.Item).ToList();
    }

    public async Task<object> AcceptOrderAsync(Guid driverId, Guid orderId, CancellationToken ct = default)
    {
        var driver = await _uow.Drivers.GetByUserIdAsync(driverId, includeUser: false, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy tài xế.");

        // QT02 (ĐT18 - FoodHub): Kiểm tra Online, Approved và giới hạn tối đa 2 đơn đồng thời trong tầng Domain
        var currentActiveCount = await _uow.Orders.CountActiveOrdersForDriverAsync(driverId, ct);
        driver.EnsureCanAcceptOrder(currentActiveCount);

        await using var tx = await _uow.BeginTransactionAsync(ct);

        // Khóa nguyên tử chống race condition khi 2 tài xế bấm nhận cùng 1 đơn
        var updated = await _uow.Orders.TryAcceptOrderAtomicAsync(orderId, driverId, ct);
        if (updated == 0)
        {
            await tx.RollbackAsync(ct);
            throw new DomainException(409, "order_already_taken", "Đơn hàng đã có tài xế khác nhận hoặc không còn ở trạng thái Chờ tài xế.");
        }

        _uow.Orders.AddStatusLog(new OrderStatusLog
        {
            OrderId = orderId,
            FromStatus = OrderStatus.WaitingForDriver.ToString(),
            ToStatus = OrderStatus.DriverAccepted.ToString(),
            ActorUserId = driverId,
            ActorRole = UserRole.Driver.ToString(),
            Reason = $"Tài xế {driver.FullName} đã nhận đơn ({currentActiveCount + 1}/{Driver.MaxConcurrentOrders})"
        });
        await _uow.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var order = await _uow.Orders.GetFullDetailAsync(orderId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy đơn hàng.");

        await _events.PublishAsync(new OrderDomainEvent(
            OrderEventType.DriverAccepted, order, OrderStatus.WaitingForDriver, null, driver.FullName, driver.PlateNumber), ct);

        return OrderMapper.MapOrder(order, UserRole.Driver);
    }

    public async Task<object> CancelAcceptedOrderAsync(Guid driverId, Guid orderId, string reason, CancellationToken ct = default)
    {
        var o = await _uow.Orders.FindByIdAsync(orderId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy đơn bạn đang nhận.");

        var previous = o.Status;
        var log = o.CancelByDriver(driverId, reason);
        _uow.Orders.AddStatusLog(log);
        await _uow.SaveChangesAsync(ct);

        await _events.PublishAsync(new OrderDomainEvent(OrderEventType.CancelledByDriver, o, previous, reason), ct);
        return new { o.Id, status = o.Status.ToString() };
    }

    public async Task<object> GetEarningsAsync(Guid driverId, string period, CancellationToken ct = default)
    {
        var fromUtc = period?.ToLowerInvariant() switch
        {
            "day" => DateTime.UtcNow.Date,
            "week" => DateTime.UtcNow.Date.AddDays(-7),
            "month" => DateTime.UtcNow.Date.AddDays(-30),
            _ => DateTime.MinValue
        };

        var trips = await _uow.Orders.ListDeliveredByDriverSinceAsync(driverId, fromUtc, ct);
        var reviews = (await _uow.Reviews.ListAsync(r => r.DriverId == driverId, ct))
            .OrderByDescending(r => r.CreatedAt).ToList();

        return new
        {
            period = period ?? "all",
            completedTrips = trips.Count,
            totalEarnings = trips.Sum(t => t.ShippingFee),
            totalCodCollected = trips.Where(t => t.PaymentMethod == PaymentMethod.COD).Sum(t => t.Total),
            avgRating = reviews.Count > 0 ? Math.Round(reviews.Average(r => r.DriverRating), 1) : 5.0,
            trips = trips.Select(t => new { t.Id, t.Code, restaurantName = t.Restaurant.Name, t.DeliveryAddressText, t.DistanceKm, t.ShippingFee, t.Total, paymentMethod = t.PaymentMethod.ToString(), t.DeliveredAt }),
            reviews = reviews.Select(r => new { r.Id, r.OrderId, r.DriverRating, r.Comment, r.CreatedAt })
        };
    }
}
