using System.Linq.Expressions;
using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Enums;

namespace FoodCaoLanh.Application.Interfaces;

// =========================================================================
// SECURITY ABSTRACTIONS (DIP + ISP — Chủ đề 4 & Chủ đề 9)
// =========================================================================

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IJwtTokenService
{
    (string Token, string Jti, DateTime ExpiresAtUtc) GenerateAccessToken(User user);
    (string RawToken, string TokenHash, DateTime ExpiresAtUtc) GenerateRefreshToken();
    string HashRefreshToken(string rawToken);
}

public interface IOtpStore
{
    string Issue(string phone);
    bool Consume(string phone, string code);
}

public interface ISignedQrService
{
    HandoverQrResponse GenerateOrderQr(Guid orderId, string orderCode, string purpose, int validMinutes = 15);
    VerifyQrResponse VerifyOrderQr(Guid expectedOrderId, string signedPayload);
}

/// <summary>
/// Cache-Aside abstraction (IN4533 Bài 6 + DIP) giúp tầng Application không phụ thuộc trực tiếp IMemoryCache/Redis.
/// </summary>
public interface ICacheService
{
    Task<T> GetOrCreateAsync<T>(string key, TimeSpan ttl, Func<CancellationToken, Task<T>> factory, CancellationToken ct = default);
    void Remove(string key);
    void RemoveByPrefix(string prefix);
}

/// <summary>
/// Truy vấn thống kê tốc độ cao bằng Dapper Raw SQL tham số hóa (IN4211 Chương 4 tự đọc — MR2).
/// </summary>
public interface IAnalyticsReadRepository
{
    Task<PlatformAnalyticsDto> GetPlatformAnalyticsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<RestaurantRevenueRowDto>> GetRestaurantAnalyticsAsync(IEnumerable<Guid> restaurantIds, CancellationToken ct = default);
}

// =========================================================================
// REPOSITORY & UNIT OF WORK (ISP + DIP — Chủ đề 8: Truy cập dữ liệu)
// =========================================================================

public interface IReadRepository<T> where T : class
{
    Task<T?> FindByIdAsync(object id, CancellationToken ct = default);
    Task<List<T>> ListAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default);
    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);
    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default);
}

public interface IWriteRepository<T> where T : class
{
    void Add(T entity);
    void AddRange(IEnumerable<T> entities);
    void Remove(T entity);
    void RemoveRange(IEnumerable<T> entities);
}

public interface IRepository<T> : IReadRepository<T>, IWriteRepository<T> where T : class { }

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetWithProfilesByPhoneAsync(string phone, CancellationToken ct = default);
    Task<List<User>> ListAllWithProfilesAsync(CancellationToken ct = default);
    Task<(List<User> Items, int TotalCount)> ListPagedWithProfilesAsync(UserRole? role, AccountStatus? status, string? search, int page, int pageSize, CancellationToken ct = default);
    Task<RefreshToken?> GetRefreshTokenByHashAsync(string tokenHash, CancellationToken ct = default);
    Task RevokeAllActiveRefreshTokensAsync(Guid userId, CancellationToken ct = default);
    Task<bool> IsAccessTokenRevokedAsync(string jti, CancellationToken ct = default);
    void AddRefreshToken(RefreshToken token);
    void AddRevokedToken(RevokedToken token);
}

public interface IRestaurantRepository : IRepository<Restaurant>
{
    Task<List<Restaurant>> ListApprovedAcceptingWithCatalogAsync(CancellationToken ct = default);
    Task<Restaurant?> GetApprovedDetailAsync(Guid id, CancellationToken ct = default);
    Task<List<Restaurant>> ListOwnedWithCatalogAsync(Guid ownerId, CancellationToken ct = default);
    Task<Restaurant?> GetOwnedAsync(Guid ownerId, Guid? restaurantId, CancellationToken ct = default);
    Task<List<Restaurant>> ListPendingWithOwnerAsync(CancellationToken ct = default);
    Task<Restaurant?> GetWithOwnerByIdAsync(Guid id, CancellationToken ct = default);
    Task<MenuItem?> GetMenuItemForOwnerAsync(Guid ownerId, Guid itemId, CancellationToken ct = default);
    Task<List<MenuItem>> ListMenuItemsByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default);
    void AddCategory(MenuCategory category);
    void AddMenuItem(MenuItem item);
    void RemoveMenuItem(MenuItem item);
}

public interface IDriverRepository : IRepository<Driver>
{
    Task<Driver?> GetByUserIdAsync(Guid userId, bool includeUser = false, CancellationToken ct = default);
    Task<List<Driver>> ListOnlineApprovedAsync(CancellationToken ct = default);
    Task<List<Driver>> ListPendingWithUserAsync(CancellationToken ct = default);
}

public interface IOrderRepository : IRepository<Order>
{
    Task<Order?> GetFullDetailAsync(Guid orderId, CancellationToken ct = default);
    Task<Order?> GetWithRestaurantAsync(Guid orderId, CancellationToken ct = default);
    Task<Order?> GetWithReviewAsync(Guid orderId, CancellationToken ct = default);
    Task<Order?> GetActiveOrderForDriverAsync(Guid driverId, CancellationToken ct = default);
    Task<List<Order>> ListActiveOrdersForDriverAsync(Guid driverId, CancellationToken ct = default);
    Task<int> CountActiveOrdersForDriverAsync(Guid driverId, CancellationToken ct = default);
    Task<List<Order>> ListForCustomerAsync(Guid customerId, CancellationToken ct = default);
    Task<List<Order>> ListForRestaurantsAsync(IEnumerable<Guid> restaurantIds, CancellationToken ct = default);
    Task<List<Order>> ListForRestaurantsSinceAsync(IEnumerable<Guid> restaurantIds, DateTime fromUtc, CancellationToken ct = default);
    Task<List<Order>> ListWaitingForDriverAsync(CancellationToken ct = default);
    Task<List<Order>> ListDeliveredByDriverSinceAsync(Guid driverId, DateTime fromUtc, CancellationToken ct = default);
    Task<bool> HasActiveOrderForDriverAsync(Guid driverId, CancellationToken ct = default);
    Task<int> TryAcceptOrderAtomicAsync(Guid orderId, Guid driverId, CancellationToken ct = default);
    Task<List<OrderStatusLog>> ListStatusLogsAsync(string? orderCode, int take, CancellationToken ct = default);
    Task<(List<OrderStatusLog> Items, int TotalCount)> ListStatusLogsPagedAsync(string? orderCode, int page, int pageSize, CancellationToken ct = default);
    void AddStatusLog(OrderStatusLog log);
    void AddReview(Review review);
}

public interface ITransactionScope : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct = default);
    Task RollbackAsync(CancellationToken ct = default);
}

public interface IUnitOfWork
{
    IUserRepository Users { get; }
    IRestaurantRepository Restaurants { get; }
    IDriverRepository Drivers { get; }
    IOrderRepository Orders { get; }
    IRepository<Customer> Customers { get; }
    IRepository<CustomerAddress> CustomerAddresses { get; }
    IRepository<Coupon> Coupons { get; }
    IRepository<Review> Reviews { get; }
    IRepository<Notification> Notifications { get; }
    IRepository<Wallet> Wallets { get; }
    IRepository<WalletTransaction> WalletTransactions { get; }
    IRepository<ShippingRule> ShippingRules { get; }

    Task<Wallet?> GetWalletWithTransactionsAsync(Guid userId, CancellationToken ct = default);
    Task ClearDefaultAddressesAsync(Guid customerId, CancellationToken ct = default);
    Task MarkAllNotificationsReadAsync(Guid userId, CancellationToken ct = default);
    Task<ITransactionScope> BeginTransactionAsync(CancellationToken ct = default);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
