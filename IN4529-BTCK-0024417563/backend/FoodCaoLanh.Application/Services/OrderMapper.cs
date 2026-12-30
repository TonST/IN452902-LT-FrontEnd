using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Enums;

namespace FoodCaoLanh.Application.Services;

public static class OrderMapper
{
    /// <summary>
    /// Ánh xạ Order Entity sang DTO phản hồi.
    /// Bảo mật QT03: chỉ trả deliveryConfirmCode (mã 6 số) cho Customer chủ đơn hoặc Admin;
    /// tuyệt đối ẩn mã 6 số khỏi Driver và Restaurant để shipper bắt buộc phải hỏi khách hàng khi giao.
    /// </summary>
    public static object MapOrder(Order o, UserRole? viewerRole = null)
    {
        var canSeeDeliveryCode = viewerRole is UserRole.Customer or UserRole.Admin;

        return new
        {
            o.Id,
            o.Code,
            o.CustomerId,
            customerName = o.Customer?.FullName,
            customerPhone = o.Customer?.User?.Phone,
            o.RestaurantId,
            restaurantName = o.Restaurant?.Name,
            restaurantAddress = o.Restaurant?.Address,
            restaurantPhone = o.Restaurant?.OwnerUser?.Phone,
            restaurantLat = o.Restaurant?.Lat,
            restaurantLng = o.Restaurant?.Lng,
            o.DriverId,
            driverName = o.Driver?.FullName,
            driverPhone = o.Driver?.User?.Phone,
            driverPlate = o.Driver?.PlateNumber,
            status = o.Status.ToString(),
            o.Subtotal,
            o.ShippingFee,
            o.Discount,
            o.Total,
            o.CouponCode,
            paymentMethod = o.PaymentMethod.ToString(),
            paymentStatus = o.PaymentStatus.ToString(),
            o.CodCollected,
            o.DeliveryAddressText,
            o.DeliveryLat,
            o.DeliveryLng,
            o.DistanceKm,
            o.Note,
            deliveryConfirmCode = canSeeDeliveryCode ? o.DeliveryConfirmCode : null,
            hasDeliveryCode = !string.IsNullOrEmpty(o.DeliveryConfirmCode),
            o.DeliveryCodeFailedAttempts,
            deliveryCodeMaxAttempts = Order.MaxDeliveryCodeAttempts,
            o.DeliveryCodeConfirmedAt,
            o.PickupQrVerifiedAt,
            o.CreatedAt,
            o.DeliveredAt,
            items = o.Items.Select(i => new { i.Id, i.MenuItemId, i.ItemName, i.UnitPrice, i.Quantity, i.Note, lineTotal = i.UnitPrice * i.Quantity }).ToList(),
            logs = o.StatusLogs.OrderBy(l => l.CreatedAt).Select(l => new { l.FromStatus, l.ToStatus, l.ActorRole, l.Reason, l.CreatedAt }).ToList(),
            review = o.Review == null ? null : new { o.Review.Id, o.Review.RestaurantRating, o.Review.DriverRating, o.Review.Comment, o.Review.RestaurantReply, o.Review.CreatedAt }
        };
    }
}
