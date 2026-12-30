using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Enums;

namespace FoodCaoLanh.Application.Interfaces;

public interface INotificationService
{
    Task NotifyAsync(Guid userId, string title, string body, CancellationToken ct = default);
    Task<object> ListAsync(Guid userId, CancellationToken ct = default);
    Task MarkAllReadAsync(Guid userId, CancellationToken ct = default);
}

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest req, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest req, CancellationToken ct = default);
    Task<AuthResponse> RefreshAsync(RefreshTokenRequest req, CancellationToken ct = default);
    Task LogoutAsync(string jti, DateTime exp, string? refreshToken = null, CancellationToken ct = default);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest req, CancellationToken ct = default);
    Task<string> RequestOtpAsync(ForgotPasswordRequest req, CancellationToken ct = default);
    Task ResetPasswordAsync(ResetPasswordRequest req, CancellationToken ct = default);
}

public interface ICustomerService
{
    Task<List<CustomerAddress>> ListAddressesAsync(Guid customerId, CancellationToken ct = default);
    Task<CustomerAddress> AddAddressAsync(Guid customerId, AddressRequest req, CancellationToken ct = default);
    Task DeleteAddressAsync(Guid customerId, Guid id, CancellationToken ct = default);
    Task<object> GetWalletAsync(Guid userId, CancellationToken ct = default);
    Task<object> TopUpWalletAsync(Guid userId, decimal amount, CancellationToken ct = default);
    Task<List<Coupon>> ListActiveCouponsAsync(CancellationToken ct = default);
}

public interface IRestaurantService
{
    Task<List<object>> ListPublicAsync(string? category, string? search, double? lat, double? lng, CancellationToken ct = default);
    Task<PagedResult<object>> ListPublicPagedAsync(string? category, string? search, double? lat, double? lng, int page, int pageSize, CancellationToken ct = default);
    Task<object> GetPublicDetailAsync(Guid id, CancellationToken ct = default);
    Task<List<object>> ListOwnedAsync(Guid ownerId, CancellationToken ct = default);
    Task<object> UpdateProfileAsync(Guid ownerId, Guid? restaurantId, UpdateRestaurantRequest req, CancellationToken ct = default);
    Task<object> ToggleAcceptingAsync(Guid ownerId, Guid? restaurantId, bool isAccepting, CancellationToken ct = default);
    Task<MenuCategory> AddCategoryAsync(Guid ownerId, Guid? restaurantId, string name, CancellationToken ct = default);
    Task<object> AddItemAsync(Guid ownerId, Guid? restaurantId, MenuItemRequest req, CancellationToken ct = default);
    Task<object> UpdateItemAsync(Guid ownerId, Guid itemId, MenuItemRequest req, CancellationToken ct = default);
    Task DeleteItemAsync(Guid ownerId, Guid itemId, CancellationToken ct = default);
    Task<object> ToggleItemAvailabilityAsync(Guid ownerId, Guid itemId, bool isAvailable, CancellationToken ct = default);
    Task<object> GetStatisticsAsync(Guid ownerId, Guid? restaurantId, string period, CancellationToken ct = default);
    Task<IReadOnlyList<RestaurantRevenueRowDto>> GetAnalyticsAsync(Guid ownerId, Guid? restaurantId, CancellationToken ct = default);
    Task<object> ReplyReviewAsync(Guid ownerId, Guid reviewId, string reply, CancellationToken ct = default);
}

public interface IOrderService
{
    Task<object> QuoteAsync(Guid customerId, OrderQuoteRequest req, CancellationToken ct = default);
    Task<object> CreateAsync(Guid customerId, CreateOrderRequest req, CancellationToken ct = default);
    Task<object> GetDetailAsync(Guid actorId, UserRole role, Guid orderId, CancellationToken ct = default);
    Task<List<object>> ListForCustomerAsync(Guid customerId, CancellationToken ct = default);
    Task<List<object>> ListForRestaurantAsync(Guid ownerId, Guid? restaurantId, CancellationToken ct = default);
    Task<object> UpdateStatusAsync(Guid actorId, UserRole role, Guid orderId, UpdateOrderStatusRequest req, CancellationToken ct = default);
    Task<object> ConfirmDeliveryAsync(Guid driverId, Guid orderId, ConfirmDeliveryRequest req, CancellationToken ct = default);
    Task<RegenerateDeliveryCodeResponse> RegenerateDeliveryCodeAsync(Guid customerId, Guid orderId, CancellationToken ct = default);
    Task<object> CustomerCancelAsync(Guid customerId, Guid orderId, string? reason, CancellationToken ct = default);
    Task<object> CreateReviewAsync(Guid customerId, Guid orderId, CreateReviewRequest req, CancellationToken ct = default);
    Task<HandoverQrResponse> GenerateHandoverQrAsync(Guid actorId, UserRole role, Guid orderId, CancellationToken ct = default);
    Task<VerifyQrResponse> VerifyHandoverQrAsync(Guid actorId, UserRole role, Guid orderId, VerifyQrRequest req, CancellationToken ct = default);
}

public interface IDriverService
{
    Task<object> GetProfileAsync(Guid driverId, CancellationToken ct = default);
    Task<object> SetAvailabilityAsync(Guid driverId, bool isOnline, CancellationToken ct = default);
    Task<object> UpdateLocationAsync(Guid driverId, double lat, double lng, CancellationToken ct = default);
    Task<List<object>> ListAvailableOrdersAsync(Guid driverId, CancellationToken ct = default);
    Task<object> AcceptOrderAsync(Guid driverId, Guid orderId, CancellationToken ct = default);
    Task<object> CancelAcceptedOrderAsync(Guid driverId, Guid orderId, string reason, CancellationToken ct = default);
    Task<object> GetEarningsAsync(Guid driverId, string period, CancellationToken ct = default);
}

public interface IAdminService
{
    Task<object> GetPendingApprovalsAsync(CancellationToken ct = default);
    Task<object> DecideRestaurantAsync(Guid restaurantId, bool approved, CancellationToken ct = default);
    Task<object> DecideDriverAsync(Guid driverUserId, bool approved, CancellationToken ct = default);
    Task<List<object>> ListUsersAsync(CancellationToken ct = default);
    Task<PagedResult<object>> ListUsersPagedAsync(UserRole? role, AccountStatus? status, string? search, int page, int pageSize, CancellationToken ct = default);
    Task<object> UpdateUserStatusAsync(Guid userId, AccountStatus status, CancellationToken ct = default);
    Task<List<Coupon>> ListCouponsAsync(CancellationToken ct = default);
    Task<Coupon> UpsertCouponAsync(Guid? id, CouponRequest req, CancellationToken ct = default);
    Task<List<ShippingRule>> ListShippingRulesAsync(CancellationToken ct = default);
    Task<List<ShippingRule>> ReplaceShippingRulesAsync(List<ShippingRuleRequest> rules, CancellationToken ct = default);
    Task<object> GetSummaryReportAsync(CancellationToken ct = default);
    Task<PlatformAnalyticsDto> GetPlatformAnalyticsAsync(CancellationToken ct = default);
    Task<List<object>> GetOrderStatusLogsAsync(string? orderCode, CancellationToken ct = default);
    Task<PagedResult<object>> GetOrderStatusLogsPagedAsync(string? orderCode, int page, int pageSize, CancellationToken ct = default);
}
