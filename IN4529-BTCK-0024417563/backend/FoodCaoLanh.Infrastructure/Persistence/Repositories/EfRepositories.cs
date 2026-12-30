using System.Linq.Expressions;
using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace FoodCaoLanh.Infrastructure.Persistence.Repositories;

public class EfRepository<T> : IRepository<T> where T : class
{
    protected readonly AppDbContext Db;
    protected readonly DbSet<T> Set;

    public EfRepository(AppDbContext db)
    {
        Db = db;
        Set = db.Set<T>();
    }

    public virtual async Task<T?> FindByIdAsync(object id, CancellationToken ct = default) =>
        await Set.FindAsync([id], ct);

    public virtual Task<List<T>> ListAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default) =>
        predicate == null ? Set.ToListAsync(ct) : Set.Where(predicate).ToListAsync(ct);

    public virtual Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default) =>
        Set.AnyAsync(predicate, ct);

    public virtual Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default) =>
        predicate == null ? Set.CountAsync(ct) : Set.CountAsync(predicate, ct);

    public void Add(T entity) => Set.Add(entity);
    public void AddRange(IEnumerable<T> entities) => Set.AddRange(entities);
    public void Remove(T entity) => Set.Remove(entity);
    public void RemoveRange(IEnumerable<T> entities) => Set.RemoveRange(entities);
}

public sealed class UserRepository : EfRepository<User>, IUserRepository
{
    public UserRepository(AppDbContext db) : base(db) { }

    public Task<User?> GetWithProfilesByPhoneAsync(string phone, CancellationToken ct = default) =>
        Db.Users
            .Include(u => u.Customer)
            .Include(u => u.Driver)
            .Include(u => u.Restaurants)
            .FirstOrDefaultAsync(u => u.Phone == phone, ct);

    public Task<List<User>> ListAllWithProfilesAsync(CancellationToken ct = default) =>
        Db.Users
            .Include(u => u.Customer)
            .Include(u => u.Driver)
            .Include(u => u.Restaurants)
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync(ct);

    public async Task<(List<User> Items, int TotalCount)> ListPagedWithProfilesAsync(
        UserRole? role,
        AccountStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var q = Db.Users
            .Include(u => u.Customer)
            .Include(u => u.Driver)
            .Include(u => u.Restaurants)
            .AsQueryable();

        if (role.HasValue) q = q.Where(u => u.Role == role.Value);
        if (status.HasValue) q = q.Where(u => u.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(u => u.Phone.ToLower().Contains(term)
                || (u.Customer != null && u.Customer.FullName.ToLower().Contains(term))
                || (u.Driver != null && u.Driver.FullName.ToLower().Contains(term)));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public Task<RefreshToken?> GetRefreshTokenByHashAsync(string tokenHash, CancellationToken ct = default) =>
        Db.RefreshTokens
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.TokenHash == tokenHash, ct);

    public async Task RevokeAllActiveRefreshTokensAsync(Guid userId, CancellationToken ct = default)
    {
        var active = await Db.RefreshTokens
            .Where(r => r.UserId == userId && r.RevokedAtUtc == null)
            .ToListAsync(ct);
        foreach (var token in active) token.Revoke();
    }

    public Task<bool> IsAccessTokenRevokedAsync(string jti, CancellationToken ct = default) =>
        Db.RevokedTokens.AnyAsync(r => r.Jti == jti, ct);

    public void AddRefreshToken(RefreshToken token) => Db.RefreshTokens.Add(token);
    public void AddRevokedToken(RevokedToken token) => Db.RevokedTokens.Add(token);
}

public sealed class RestaurantRepository : EfRepository<Restaurant>, IRestaurantRepository
{
    public RestaurantRepository(AppDbContext db) : base(db) { }

    public Task<List<Restaurant>> ListApprovedAcceptingWithCatalogAsync(CancellationToken ct = default) =>
        Db.Restaurants
            .Include(r => r.Categories)
            .Include(r => r.MenuItems)
            .Where(r => r.ApprovalStatus == ApprovalStatus.Approved && r.IsAccepting)
            .ToListAsync(ct);

    public Task<Restaurant?> GetApprovedDetailAsync(Guid id, CancellationToken ct = default) =>
        Db.Restaurants
            .Include(x => x.OwnerUser)
            .Include(x => x.Categories)
            .Include(x => x.MenuItems)
            .FirstOrDefaultAsync(x => x.Id == id && x.ApprovalStatus == ApprovalStatus.Approved, ct);

    public Task<List<Restaurant>> ListOwnedWithCatalogAsync(Guid ownerId, CancellationToken ct = default) =>
        Db.Restaurants
            .Include(r => r.Categories)
            .Include(r => r.MenuItems)
            .Where(r => r.OwnerUserId == ownerId)
            .ToListAsync(ct);

    public Task<Restaurant?> GetOwnedAsync(Guid ownerId, Guid? restaurantId, CancellationToken ct = default)
    {
        var q = Db.Restaurants.Include(r => r.Categories).Include(r => r.MenuItems)
            .Where(r => r.OwnerUserId == ownerId);
        return restaurantId.HasValue
            ? q.FirstOrDefaultAsync(r => r.Id == restaurantId.Value, ct)
            : q.FirstOrDefaultAsync(ct);
    }

    public Task<List<Restaurant>> ListPendingWithOwnerAsync(CancellationToken ct = default) =>
        Db.Restaurants
            .Include(r => r.OwnerUser)
            .Where(r => r.ApprovalStatus == ApprovalStatus.Pending)
            .ToListAsync(ct);

    public Task<Restaurant?> GetWithOwnerByIdAsync(Guid id, CancellationToken ct = default) =>
        Db.Restaurants.Include(x => x.OwnerUser).FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<MenuItem?> GetMenuItemForOwnerAsync(Guid ownerId, Guid itemId, CancellationToken ct = default) =>
        Db.MenuItems.Include(m => m.Restaurant)
            .FirstOrDefaultAsync(m => m.Id == itemId && m.Restaurant.OwnerUserId == ownerId, ct);

    public Task<List<MenuItem>> ListMenuItemsByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
    {
        var idList = ids.ToList();
        return Db.MenuItems.Where(m => idList.Contains(m.Id)).ToListAsync(ct);
    }

    public void AddCategory(MenuCategory category) => Db.MenuCategories.Add(category);
    public void AddMenuItem(MenuItem item) => Db.MenuItems.Add(item);
    public void RemoveMenuItem(MenuItem item) => Db.MenuItems.Remove(item);
}

public sealed class DriverRepository : EfRepository<Driver>, IDriverRepository
{
    public DriverRepository(AppDbContext db) : base(db) { }

    public Task<Driver?> GetByUserIdAsync(Guid userId, bool includeUser = false, CancellationToken ct = default) =>
        includeUser
            ? Db.Drivers.Include(d => d.User).FirstOrDefaultAsync(d => d.UserId == userId, ct)
            : Db.Drivers.FirstOrDefaultAsync(d => d.UserId == userId, ct);

    public Task<List<Driver>> ListOnlineApprovedAsync(CancellationToken ct = default) =>
        Db.Drivers.Where(d => d.ApprovalStatus == ApprovalStatus.Approved && d.IsOnline).ToListAsync(ct);

    public Task<List<Driver>> ListPendingWithUserAsync(CancellationToken ct = default) =>
        Db.Drivers.Include(d => d.User).Where(d => d.ApprovalStatus == ApprovalStatus.Pending).ToListAsync(ct);
}

public sealed class OrderRepository : EfRepository<Order>, IOrderRepository
{
    public OrderRepository(AppDbContext db) : base(db) { }

    private IQueryable<Order> FullQuery() => Db.Orders
        .Include(x => x.Restaurant).ThenInclude(r => r.OwnerUser)
        .Include(x => x.Customer).ThenInclude(c => c.User)
        .Include(x => x.Driver).ThenInclude(d => d!.User)
        .Include(x => x.Items)
        .Include(x => x.StatusLogs)
        .Include(x => x.Review);

    public Task<Order?> GetFullDetailAsync(Guid orderId, CancellationToken ct = default) =>
        FullQuery().FirstOrDefaultAsync(x => x.Id == orderId, ct);

    public Task<Order?> GetWithRestaurantAsync(Guid orderId, CancellationToken ct = default) =>
        Db.Orders.Include(x => x.Restaurant).FirstOrDefaultAsync(x => x.Id == orderId, ct);

    public Task<Order?> GetWithReviewAsync(Guid orderId, CancellationToken ct = default) =>
        Db.Orders.Include(x => x.Review).FirstOrDefaultAsync(x => x.Id == orderId, ct);

    public Task<Order?> GetActiveOrderForDriverAsync(Guid driverId, CancellationToken ct = default) =>
        FullQuery().FirstOrDefaultAsync(
            o => o.DriverId == driverId && o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled, ct);

    public Task<List<Order>> ListActiveOrdersForDriverAsync(Guid driverId, CancellationToken ct = default) =>
        FullQuery()
            .Where(o => o.DriverId == driverId && o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled)
            .OrderBy(o => o.CreatedAt)
            .ToListAsync(ct);

    public Task<int> CountActiveOrdersForDriverAsync(Guid driverId, CancellationToken ct = default) =>
        Db.Orders.CountAsync(
            o => o.DriverId == driverId && o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled, ct);

    public Task<List<Order>> ListForCustomerAsync(Guid customerId, CancellationToken ct = default) =>
        FullQuery().Where(x => x.CustomerId == customerId).OrderByDescending(x => x.CreatedAt).ToListAsync(ct);

    public Task<List<Order>> ListForRestaurantsAsync(IEnumerable<Guid> restaurantIds, CancellationToken ct = default)
    {
        var ids = restaurantIds.ToList();
        return FullQuery().Where(x => ids.Contains(x.RestaurantId)).OrderByDescending(x => x.CreatedAt).ToListAsync(ct);
    }

    public Task<List<Order>> ListForRestaurantsSinceAsync(IEnumerable<Guid> restaurantIds, DateTime fromUtc, CancellationToken ct = default)
    {
        var ids = restaurantIds.ToList();
        return Db.Orders.Include(o => o.Items)
            .Where(o => ids.Contains(o.RestaurantId) && o.CreatedAt >= fromUtc)
            .ToListAsync(ct);
    }

    public Task<List<Order>> ListWaitingForDriverAsync(CancellationToken ct = default) =>
        Db.Orders.Include(o => o.Restaurant).Include(o => o.Items)
            .Where(o => o.Status == OrderStatus.WaitingForDriver && o.DriverId == null)
            .OrderBy(o => o.CreatedAt)
            .ToListAsync(ct);

    public Task<List<Order>> ListDeliveredByDriverSinceAsync(Guid driverId, DateTime fromUtc, CancellationToken ct = default) =>
        Db.Orders.Include(o => o.Restaurant)
            .Where(o => o.DriverId == driverId && o.Status == OrderStatus.Delivered && o.DeliveredAt >= fromUtc)
            .OrderByDescending(o => o.DeliveredAt)
            .ToListAsync(ct);

    public Task<bool> HasActiveOrderForDriverAsync(Guid driverId, CancellationToken ct = default) =>
        Db.Orders.AnyAsync(o => o.DriverId == driverId && o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled, ct);

    public Task<int> TryAcceptOrderAtomicAsync(Guid orderId, Guid driverId, CancellationToken ct = default) =>
        Db.Orders
            .Where(o => o.Id == orderId && o.Status == OrderStatus.WaitingForDriver && o.DriverId == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.DriverId, driverId)
                .SetProperty(x => x.Status, OrderStatus.DriverAccepted), ct);

    public Task<List<OrderStatusLog>> ListStatusLogsAsync(string? orderCode, int take, CancellationToken ct = default)
    {
        var q = Db.OrderStatusLogs.Include(l => l.Order).AsQueryable();
        if (!string.IsNullOrWhiteSpace(orderCode))
        {
            var c = orderCode.Trim().ToUpperInvariant();
            q = q.Where(l => l.Order.Code.ToUpper().Contains(c));
        }
        return q.OrderByDescending(l => l.CreatedAt).Take(take).ToListAsync(ct);
    }

    public async Task<(List<OrderStatusLog> Items, int TotalCount)> ListStatusLogsPagedAsync(string? orderCode, int page, int pageSize, CancellationToken ct = default)
    {
        var q = Db.OrderStatusLogs.Include(l => l.Order).AsQueryable();
        if (!string.IsNullOrWhiteSpace(orderCode))
        {
            var c = orderCode.Trim().ToUpperInvariant();
            q = q.Where(l => l.Order.Code.ToUpper().Contains(c));
        }
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(l => l.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public void AddStatusLog(OrderStatusLog log) => Db.OrderStatusLogs.Add(log);
    public void AddReview(Review review) => Db.Reviews.Add(review);
}

internal sealed class EfTransactionScope : ITransactionScope
{
    private readonly IDbContextTransaction _tx;
    public EfTransactionScope(IDbContextTransaction tx) => _tx = tx;

    public Task CommitAsync(CancellationToken ct = default) => _tx.CommitAsync(ct);
    public Task RollbackAsync(CancellationToken ct = default) => _tx.RollbackAsync(ct);
    public ValueTask DisposeAsync() => _tx.DisposeAsync();
}

/// <summary>
/// Unit of Work điều phối giao dịch và toàn bộ Repository trên cùng 1 AppDbContext (Chủ đề 8).
/// </summary>
public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;

    public EfUnitOfWork(AppDbContext db)
    {
        _db = db;
        Users = new UserRepository(db);
        Restaurants = new RestaurantRepository(db);
        Drivers = new DriverRepository(db);
        Orders = new OrderRepository(db);
        Customers = new EfRepository<Customer>(db);
        CustomerAddresses = new EfRepository<CustomerAddress>(db);
        Coupons = new EfRepository<Coupon>(db);
        Reviews = new EfRepository<Review>(db);
        Notifications = new EfRepository<Notification>(db);
        Wallets = new EfRepository<Wallet>(db);
        WalletTransactions = new EfRepository<WalletTransaction>(db);
        ShippingRules = new EfRepository<ShippingRule>(db);
    }

    public IUserRepository Users { get; }
    public IRestaurantRepository Restaurants { get; }
    public IDriverRepository Drivers { get; }
    public IOrderRepository Orders { get; }
    public IRepository<Customer> Customers { get; }
    public IRepository<CustomerAddress> CustomerAddresses { get; }
    public IRepository<Coupon> Coupons { get; }
    public IRepository<Review> Reviews { get; }
    public IRepository<Notification> Notifications { get; }
    public IRepository<Wallet> Wallets { get; }
    public IRepository<WalletTransaction> WalletTransactions { get; }
    public IRepository<ShippingRule> ShippingRules { get; }

    public Task<Wallet?> GetWalletWithTransactionsAsync(Guid userId, CancellationToken ct = default) =>
        _db.Wallets.Include(x => x.Transactions).FirstOrDefaultAsync(x => x.UserId == userId, ct);

    public Task ClearDefaultAddressesAsync(Guid customerId, CancellationToken ct = default) =>
        _db.CustomerAddresses.Where(a => a.CustomerId == customerId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDefault, false), ct);

    public Task MarkAllNotificationsReadAsync(Guid userId, CancellationToken ct = default) =>
        _db.Notifications.Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsRead, true), ct);

    public async Task<ITransactionScope> BeginTransactionAsync(CancellationToken ct = default) =>
        new EfTransactionScope(await _db.Database.BeginTransactionAsync(ct));

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}
