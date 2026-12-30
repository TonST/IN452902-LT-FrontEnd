using FoodCaoLanh.Domain.Common;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Domain.Exceptions;
using FoodCaoLanh.Domain.ValueObjects;

namespace FoodCaoLanh.Domain.Entities;

public class Order : BaseEntity, IAuditableEntity
{
    public const int MaxDeliveryCodeAttempts = 5;

    public string Code { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public Guid RestaurantId { get; set; }
    public Guid? DriverId { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public decimal Subtotal { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    public string? CouponCode { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.COD;
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public bool CodCollected { get; set; }
    public Guid DeliveryAddressId { get; set; }
    public string DeliveryAddressText { get; set; } = string.Empty;
    public double DeliveryLat { get; set; }
    public double DeliveryLng { get; set; }
    public double DistanceKm { get; set; }
    public string? Note { get; set; }

    /// <summary>QT03 (ĐT18 - FoodHub): Mã xác nhận 6 số khách đọc cho shipper khi nhận hàng.</summary>
    public string DeliveryConfirmCode { get; set; } = string.Empty;
    public int DeliveryCodeFailedAttempts { get; set; }
    public DateTime? DeliveryCodeConfirmedAt { get; set; }

    /// <summary>Thời điểm xác thực QR bàn giao có chữ ký HMAC-SHA256 tại quán (chống quét trùng 409).</summary>
    public DateTime? PickupQrVerifiedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeliveredAt { get; set; }

    public Restaurant Restaurant { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public Driver? Driver { get; set; }
    public List<OrderItem> Items { get; set; } = new();
    public List<OrderStatusLog> StatusLogs { get; set; } = new();
    public Review? Review { get; set; }

    /// <summary>QT01 (ĐT18 - FoodHub): Mỗi đơn hàng chỉ gồm món của một quán duy nhất.</summary>
    public static void EnsureSingleRestaurant(Guid expectedRestaurantId, IEnumerable<Guid> itemRestaurantIds)
    {
        if (itemRestaurantIds.Any(rid => rid != expectedRestaurantId))
            throw new DomainException(422, "mixed_restaurants",
                "Mỗi đơn hàng chỉ được gồm các món từ một quán ăn duy nhất (QT01).");
    }

    /// <summary>Kiểm tra quyền xem chi tiết đơn hàng (IDOR protection).</summary>
    public bool CanBeViewedBy(Guid actorId, UserRole role) =>
        role == UserRole.Admin
        || (role == UserRole.Customer && CustomerId == actorId)
        || (role == UserRole.Restaurant && Restaurant?.OwnerUserId == actorId)
        || (role == UserRole.Driver && DriverId == actorId);

    /// <summary>Đóng gói luật chuyển trạng thái cho Chủ quán (OOP Encapsulation).</summary>
    public OrderStatusLog TransitionByRestaurant(Guid ownerId, OrderStatus to, string? reason)
    {
        if (Restaurant != null && Restaurant.OwnerUserId != ownerId)
            throw new DomainException(403, "forbidden", "Đơn hàng này không thuộc quán của bạn.");

        var from = Status;
        if (to == OrderStatus.Cancelled)
        {
            if (from != OrderStatus.Pending && from != OrderStatus.Confirmed)
                throw new DomainException(422, "invalid_transition", "Quán chỉ có thể từ chối/hủy đơn ở trạng thái Chờ xác nhận hoặc Đã xác nhận.");
            if (string.IsNullOrWhiteSpace(reason))
                throw new DomainException(422, "reason_required", "Quán từ chối đơn cần ghi rõ lý do (QT05).");
        }
        else
        {
            var valid = (from == OrderStatus.Pending && to == OrderStatus.Confirmed)
                || (from == OrderStatus.Confirmed && to == OrderStatus.Preparing)
                || (from == OrderStatus.Preparing && to == OrderStatus.WaitingForDriver);
            if (!valid)
                throw new DomainException(422, "invalid_transition", $"Chuyển trạng thái không hợp lệ từ {from} sang {to}.");
        }

        Status = to;
        var log = new OrderStatusLog
        {
            OrderId = Id,
            FromStatus = from.ToString(),
            ToStatus = to.ToString(),
            ActorUserId = ownerId,
            ActorRole = UserRole.Restaurant.ToString(),
            Reason = reason?.Trim()
        };
        StatusLogs.Add(log);
        return log;
    }

    /// <summary>
    /// Đóng gói luật chuyển trạng thái cho Tài xế.
    /// Khi chốt Delivered, bắt buộc xác thực mã 6 số của khách hàng (QT03) và xác nhận thu COD (QT06).
    /// </summary>
    public OrderStatusLog TransitionByDriver(Guid driverId, OrderStatus to, bool? codCollected, string? deliveryCode = null, string? reason = null)
    {
        if (to == OrderStatus.Delivered)
            return ConfirmDeliveryByDriver(driverId, deliveryCode, codCollected, reason);

        if (DriverId != driverId)
            throw new DomainException(403, "forbidden", "Bạn không phải tài xế đang giao đơn này.");

        var from = Status;
        var valid = (from == OrderStatus.DriverAccepted && (to == OrderStatus.ArrivedAtRestaurant || to == OrderStatus.PickedUp))
            || (from == OrderStatus.ArrivedAtRestaurant && to == OrderStatus.PickedUp)
            || (from == OrderStatus.PickedUp && to == OrderStatus.Delivering);
        if (!valid)
            throw new DomainException(422, "invalid_transition", $"Tài xế không thể chuyển từ {from} sang {to}.");

        Status = to;
        var log = new OrderStatusLog
        {
            OrderId = Id,
            FromStatus = from.ToString(),
            ToStatus = to.ToString(),
            ActorUserId = driverId,
            ActorRole = UserRole.Driver.ToString(),
            Reason = reason?.Trim()
        };
        StatusLogs.Add(log);
        return log;
    }

    /// <summary>
    /// QT03 (ĐT18 - FoodHub): Khách đọc mã xác nhận 6 số để shipper nhập xác thực đã nhận hàng (kèm kiểm tra COD QT06).
    /// So khớp hằng thời gian (FixedTimeEquals) và giới hạn tối đa 5 lần nhập sai chống đoán vét cạn.
    /// </summary>
    public OrderStatusLog ConfirmDeliveryByDriver(Guid driverId, string? deliveryCode, bool? codCollected, string? reason = null)
    {
        if (DriverId != driverId)
            throw new DomainException(403, "forbidden", "Bạn không phải tài xế đang giao đơn này.");

        if (Status != OrderStatus.Delivering)
            throw new DomainException(422, "invalid_transition", "Chỉ có thể xác nhận giao hàng khi đơn đang ở trạng thái Đang giao (Delivering).");

        if (DeliveryCodeFailedAttempts >= MaxDeliveryCodeAttempts)
            throw new DomainException(429, "delivery_code_locked",
                $"Mã xác nhận 6 số đã bị khóa do nhập sai {MaxDeliveryCodeAttempts} lần. Vui lòng yêu cầu khách tạo mã mới.");

        var candidate = (deliveryCode ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(candidate))
            throw new DomainException(422, "delivery_code_required",
                "Vui lòng nhập mã xác nhận 6 số do khách hàng đọc để hoàn tất giao hàng (QT03).");

        if (string.IsNullOrEmpty(DeliveryConfirmCode) || !DeliveryCode.ConstantTimeEquals(DeliveryConfirmCode, candidate))
        {
            DeliveryCodeFailedAttempts += 1;
            var remaining = Math.Max(0, MaxDeliveryCodeAttempts - DeliveryCodeFailedAttempts);
            throw new DomainException(400, "invalid_delivery_code",
                remaining > 0
                    ? $"Mã xác nhận 6 số không chính xác (QT03). Còn {remaining} lần thử."
                    : "Mã xác nhận 6 số không chính xác và đã bị khóa sau 5 lần nhập sai. Vui lòng yêu cầu khách tạo lại mã.");
        }

        if (PaymentMethod == PaymentMethod.COD)
        {
            if (codCollected != true)
                throw new DomainException(422, "cod_required", "Tài xế phải xác nhận đã thu đủ tiền mặt COD trước khi chốt Đã giao (QT06).");
            CodCollected = true;
            PaymentStatus = PaymentStatus.Paid;
        }

        var from = Status;
        var now = DateTime.UtcNow;
        Status = OrderStatus.Delivered;
        DeliveredAt = now;
        DeliveryCodeConfirmedAt = now;

        var log = new OrderStatusLog
        {
            OrderId = Id,
            FromStatus = from.ToString(),
            ToStatus = OrderStatus.Delivered.ToString(),
            ActorUserId = driverId,
            ActorRole = UserRole.Driver.ToString(),
            Reason = string.IsNullOrWhiteSpace(reason) ? "Xác thực mã 6 số thành công & hoàn tất giao hàng" : reason.Trim()
        };
        StatusLogs.Add(log);
        return log;
    }

    /// <summary>Khách hàng tạo lại mã 6 số mới khi bị khóa hoặc cần cấp mới.</summary>
    public string RegenerateDeliveryCode(Guid customerId)
    {
        if (CustomerId != customerId)
            throw new DomainException(403, "forbidden", "Chỉ khách hàng chủ đơn mới có thể tạo lại mã xác nhận 6 số.");
        if (Status == OrderStatus.Delivered || Status == OrderStatus.Cancelled)
            throw new DomainException(422, "order_closed", "Đơn hàng đã kết thúc, không thể tạo lại mã xác nhận.");

        DeliveryConfirmCode = DeliveryCode.Generate().Value;
        DeliveryCodeFailedAttempts = 0;
        return DeliveryConfirmCode;
    }

    /// <summary>Đánh dấu đã quét QR bàn giao có chữ ký tại quán (chống quét trùng 409 Conflict).</summary>
    public void MarkPickupQrVerified(Guid actorId, UserRole role)
    {
        if (role == UserRole.Driver && DriverId != actorId)
            throw new DomainException(403, "forbidden", "Bạn không phải tài xế phụ trách đơn hàng này.");
        if (PickupQrVerifiedAt.HasValue)
            throw new DomainException(409, "qr_already_used", "Mã QR bàn giao của đơn hàng này đã được quét xác nhận trước đó.");
        PickupQrVerifiedAt = DateTime.UtcNow;
    }

    /// <summary>Khách hủy đơn trước khi quán chế biến (CUS-12).</summary>
    public OrderStatusLog CancelByCustomer(Guid customerId, string? reason)
    {
        if (CustomerId != customerId)
            throw new DomainException(403, "forbidden", "Bạn không có quyền hủy đơn của người khác.");
        if (Status != OrderStatus.Pending && Status != OrderStatus.Confirmed)
            throw new DomainException(422, "cannot_cancel", "Đơn đã bước sang chế biến/giao hàng, không thể tự hủy. Vui lòng liên hệ quán.");

        var from = Status;
        Status = OrderStatus.Cancelled;
        var log = new OrderStatusLog
        {
            OrderId = Id,
            FromStatus = from.ToString(),
            ToStatus = OrderStatus.Cancelled.ToString(),
            ActorUserId = customerId,
            ActorRole = UserRole.Customer.ToString(),
            Reason = string.IsNullOrWhiteSpace(reason) ? "Khách hủy đơn" : reason.Trim()
        };
        StatusLogs.Add(log);
        return log;
    }

    /// <summary>Tài xế hủy đơn đã nhận kèm lý do -> trả đơn về WaitingForDriver (DRV-10).</summary>
    public OrderStatusLog CancelByDriver(Guid driverId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException(422, "reason_required", "Vui lòng ghi rõ lý do hủy đơn (DRV-10).");
        if (DriverId != driverId)
            throw new DomainException(404, "not_found", "Không tìm thấy đơn bạn đang nhận.");
        if (Status == OrderStatus.Delivered || Status == OrderStatus.Cancelled)
            throw new DomainException(422, "cannot_cancel", "Đơn đã kết thúc, không thể hủy.");

        var from = Status;
        DriverId = null;
        Status = OrderStatus.WaitingForDriver;
        var log = new OrderStatusLog
        {
            OrderId = Id,
            FromStatus = from.ToString(),
            ToStatus = OrderStatus.WaitingForDriver.ToString(),
            ActorUserId = driverId,
            ActorRole = UserRole.Driver.ToString(),
            Reason = "Tài xế hủy nhận đơn: " + reason.Trim()
        };
        StatusLogs.Add(log);
        return log;
    }

    /// <summary>Khách đánh giá đơn đã giao (CUS-14).</summary>
    public Review AddReview(Guid customerId, int restaurantRating, int driverRating, string? comment)
    {
        if (CustomerId != customerId)
            throw new DomainException(403, "forbidden", "Chỉ chủ đơn mới có thể đánh giá.");
        if (Status != OrderStatus.Delivered)
            throw new DomainException(422, "order_not_delivered", "Chỉ được đánh giá sau khi đơn đã giao thành công.");
        if (Review != null)
            throw new DomainException(409, "already_reviewed", "Mỗi đơn hàng chỉ được đánh giá một lần (CUS-14).");
        if (restaurantRating < 1 || restaurantRating > 5 || driverRating < 1 || driverRating > 5)
            throw new DomainException(422, "invalid_rating", "Điểm đánh giá quán và tài xế phải từ 1 đến 5 sao.");

        var review = new Review
        {
            OrderId = Id,
            CustomerId = customerId,
            RestaurantId = RestaurantId,
            DriverId = DriverId,
            RestaurantRating = restaurantRating,
            DriverRating = driverRating,
            Comment = comment?.Trim() ?? string.Empty
        };
        Review = review;
        return review;
    }
}

public class OrderItem : BaseEntity
{
    public Guid OrderId { get; set; }
    public Guid MenuItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public string? Note { get; set; }

    public Order Order { get; set; } = null!;
}

public class OrderStatusLog : BaseEntity, IAuditableEntity
{
    public Guid OrderId { get; set; }
    public string FromStatus { get; set; } = string.Empty;
    public string ToStatus { get; set; } = string.Empty;
    public Guid ActorUserId { get; set; }
    public string ActorRole { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? Reason { get; set; }

    public Order Order { get; set; } = null!;
}

public class Review : BaseEntity, IAuditableEntity
{
    public Guid OrderId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid RestaurantId { get; set; }
    public Guid? DriverId { get; set; }
    public int RestaurantRating { get; set; }
    public int DriverRating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public string? RestaurantReply { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
}

public class Notification : BaseEntity, IAuditableEntity
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
