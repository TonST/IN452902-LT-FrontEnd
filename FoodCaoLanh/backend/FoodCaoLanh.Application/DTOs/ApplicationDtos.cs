using System.ComponentModel.DataAnnotations;
using FoodCaoLanh.Domain.Enums;

namespace FoodCaoLanh.Application.DTOs;

// PAGINATION (Chủ đề 7: Validation và phân trang)
public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

// AUTH (Chủ đề 9 / Chương 5: JWT access + refresh token, Argon2id, password policy >= 8 ký tự)
public record RegisterRequest(
    [Required] string Phone,
    [Required, MinLength(8)] string Password,
    [Required] string FullName,
    UserRole Role,
    string? VehicleType,
    string? PlateNumber,
    string? RestaurantName,
    string? RestaurantAddress);

public record LoginRequest(
    [Required] string Phone,
    [Required] string Password);

public record RefreshTokenRequest([Required] string RefreshToken);
public record LogoutRequest(string? RefreshToken = null);

public record ChangePasswordRequest(
    [Required] string OldPassword,
    [Required, MinLength(8)] string NewPassword);

public record ForgotPasswordRequest([Required] string Phone);
public record ResetPasswordRequest([Required] string Phone, [Required] string OtpCode, [Required, MinLength(8)] string NewPassword);

public record AuthResponse(
    Guid UserId,
    string Phone,
    string FullName,
    UserRole Role,
    AccountStatus Status,
    string? AccessToken,
    DateTime? ExpiresAtUtc,
    string Message,
    string? RefreshToken = null,
    DateTime? RefreshTokenExpiresAtUtc = null);

// CUSTOMER ADDRESSES & WALLET
public record AddressRequest(string Label, [Required] string AddressText, double Lat, double Lng, bool IsDefault);
public record WalletTopUpRequest([Range(1, double.MaxValue)] decimal Amount);

// RESTAURANT & MENU
public record UpdateRestaurantRequest([Required] string Name, string Description, [Required] string Address, string CoverImage, string OpenTime, string CloseTime, double? Lat, double? Lng);
public record ToggleAcceptingRequest(bool IsAccepting);
public record CategoryRequest([Required] string Name);
public record MenuItemRequest(Guid CategoryId, [Required] string Name, string Description, [Range(1, double.MaxValue)] decimal Price, string? Image, bool IsAvailable = true);
public record ToggleAvailabilityRequest(bool IsAvailable);
public record ReplyReviewRequest([Required] string Reply);

// ORDERS & QUOTE & REVIEW & 6-DIGIT DELIVERY CODE & SIGNED QR
public record OrderLineInput(Guid MenuItemId, [Range(1, 100)] int Quantity, string? Note);
public record OrderQuoteRequest(Guid RestaurantId, Guid DeliveryAddressId, List<OrderLineInput> Items, string? CouponCode);
public record CreateOrderRequest(Guid RestaurantId, Guid DeliveryAddressId, List<OrderLineInput> Items, PaymentMethod PaymentMethod, string? CouponCode, string? Note);
public record UpdateOrderStatusRequest(OrderStatus Status, string? Reason = null, bool? CodCollected = null, string? DeliveryCode = null);
public record ConfirmDeliveryRequest([Required] string DeliveryCode, bool? CodCollected = null, string? Reason = null);
public record RegenerateDeliveryCodeResponse(Guid OrderId, string OrderCode, string DeliveryConfirmCode);
public record CancelOrderRequest(string? Reason);
public record CreateReviewRequest([Range(1, 5)] int RestaurantRating, [Range(1, 5)] int DriverRating, string Comment);

public record HandoverQrResponse(Guid OrderId, string OrderCode, string Purpose, DateTime ExpiresAtUtc, string SignedPayload);
public record VerifyQrRequest([Required] string SignedPayload);
public record VerifyQrResponse(bool IsValid, Guid OrderId, string OrderCode, string Purpose, string Message);

// DRIVER
public record DriverAvailabilityRequest(bool IsOnline);
public record DriverLocationRequest([Range(-90, 90)] double Lat, [Range(-180, 180)] double Lng);
public record DriverCancelRequest([Required] string Reason);

// ADMIN & DAPPER ANALYTICS (Chức năng mở rộng MR2)
public record ApprovalDecisionRequest(bool Approved, string? Reason);
public record UserStatusUpdateRequest(AccountStatus Status);
public record CouponRequest([Required] string Code, DiscountType DiscountType, [Range(1, double.MaxValue)] decimal DiscountValue, [Range(0, double.MaxValue)] decimal MinOrder, DateTime ExpiresAt, [Range(1, int.MaxValue)] int UsageLimit, bool IsActive = true);
public record ShippingRuleRequest(double MinKm, double MaxKm, [Range(0, double.MaxValue)] decimal Fee);

public sealed class RestaurantRevenueRowDto
{
    public string RestaurantId { get; init; } = string.Empty;
    public string RestaurantName { get; init; } = string.Empty;
    public int TotalOrders { get; init; }
    public int DeliveredOrders { get; init; }
    public decimal Revenue { get; init; }
    public double AvgRating { get; init; }
}

public sealed class DriverPerformanceRowDto
{
    public string DriverId { get; init; } = string.Empty;
    public string DriverName { get; init; } = string.Empty;
    public string PlateNumber { get; init; } = string.Empty;
    public int CompletedTrips { get; init; }
    public int ActiveOrders { get; init; }
    public decimal TotalShippingEarnings { get; init; }
    public double AvgRating { get; init; }
}

public sealed class StatusBreakdownRowDto
{
    public string Status { get; init; } = string.Empty;
    public int OrderCount { get; init; }
    public decimal TotalAmount { get; init; }
}

public sealed class PaymentBreakdownRowDto
{
    public string PaymentMethod { get; init; } = string.Empty;
    public int OrderCount { get; init; }
    public decimal TotalAmount { get; init; }
}

public record PlatformAnalyticsDto(
    string QueryEngine,
    DateTime GeneratedAtUtc,
    IReadOnlyList<RestaurantRevenueRowDto> TopRestaurants,
    IReadOnlyList<DriverPerformanceRowDto> TopDrivers,
    IReadOnlyList<StatusBreakdownRowDto> StatusBreakdown,
    IReadOnlyList<PaymentBreakdownRowDto> PaymentBreakdown);
