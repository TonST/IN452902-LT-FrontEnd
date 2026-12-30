using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Domain.Exceptions;

namespace FoodCaoLanh.Application.Services;

public sealed class AdminService : IAdminService
{
    private readonly IUnitOfWork _uow;
    private readonly ICacheService _cache;
    private readonly IAnalyticsReadRepository _analytics;

    public AdminService(IUnitOfWork uow, ICacheService cache, IAnalyticsReadRepository analytics)
    {
        _uow = uow;
        _cache = cache;
        _analytics = analytics;
    }

    public async Task<object> GetPendingApprovalsAsync(CancellationToken ct = default)
    {
        var pendingRestaurants = (await _uow.Restaurants.ListPendingWithOwnerAsync(ct))
            .Select(r => new { r.Id, r.OwnerUserId, r.Name, r.Address, phone = r.OwnerUser.Phone, r.CreatedAt })
            .ToList();

        var pendingDrivers = (await _uow.Drivers.ListPendingWithUserAsync(ct))
            .Select(d => new { d.UserId, d.FullName, phone = d.User.Phone, d.VehicleType, d.PlateNumber, createdAt = d.User.CreatedAt })
            .ToList();

        return new { pendingRestaurants, pendingDrivers };
    }

    public async Task<object> DecideRestaurantAsync(Guid restaurantId, bool approved, CancellationToken ct = default)
    {
        var r = await _uow.Restaurants.GetWithOwnerByIdAsync(restaurantId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy quán.");
        r.DecideApproval(approved);
        await _uow.SaveChangesAsync(ct);
        _cache.RemoveByPrefix("restaurants:");
        return new { r.Id, approvalStatus = r.ApprovalStatus.ToString() };
    }

    public async Task<object> DecideDriverAsync(Guid driverUserId, bool approved, CancellationToken ct = default)
    {
        var d = await _uow.Drivers.GetByUserIdAsync(driverUserId, includeUser: true, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy tài xế.");
        d.DecideApproval(approved);
        await _uow.SaveChangesAsync(ct);
        return new { d.UserId, approvalStatus = d.ApprovalStatus.ToString() };
    }

    public async Task<List<object>> ListUsersAsync(CancellationToken ct = default)
    {
        var users = await _uow.Users.ListAllWithProfilesAsync(ct);
        return users.Select(u => (object)new
        {
            u.Id,
            u.Phone,
            role = u.Role.ToString(),
            status = u.Status.ToString(),
            name = u.ResolveDisplayName(),
            u.CreatedAt
        }).ToList();
    }

    public async Task<PagedResult<object>> ListUsersPagedAsync(UserRole? role, AccountStatus? status, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 100);
        var (users, total) = await _uow.Users.ListPagedWithProfilesAsync(role, status, search, safePage, safeSize, ct);
        var items = users.Select(u => (object)new
        {
            u.Id,
            u.Phone,
            role = u.Role.ToString(),
            status = u.Status.ToString(),
            name = u.ResolveDisplayName(),
            u.CreatedAt
        }).ToList();
        return new PagedResult<object>(items, safePage, safeSize, total, (int)Math.Ceiling(total / (double)safeSize));
    }

    public async Task<object> UpdateUserStatusAsync(Guid userId, AccountStatus status, CancellationToken ct = default)
    {
        var u = await _uow.Users.FindByIdAsync(userId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy tài khoản.");
        u.ChangeStatus(status);
        await _uow.SaveChangesAsync(ct);
        return new { u.Id, status = u.Status.ToString() };
    }

    public async Task<List<Coupon>> ListCouponsAsync(CancellationToken ct = default) =>
        (await _uow.Coupons.ListAsync(null, ct))
            .OrderByDescending(c => c.IsActive)
            .ThenBy(c => c.Code)
            .ToList();

    public async Task<Coupon> UpsertCouponAsync(Guid? id, CouponRequest req, CancellationToken ct = default)
    {
        var code = req.Code.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code)) throw new DomainException(422, "invalid_code", "Mã giảm giá không được trống.");
        if (req.DiscountValue <= 0) throw new DomainException(422, "invalid_value", "Giá trị giảm phải lớn hơn 0.");

        Coupon coupon;
        if (id.HasValue)
        {
            coupon = await _uow.Coupons.FindByIdAsync(id.Value, ct)
                ?? throw new DomainException(404, "not_found", "Không tìm thấy mã giảm giá.");
        }
        else
        {
            if (await _uow.Coupons.AnyAsync(c => c.Code == code, ct))
                throw new DomainException(409, "duplicate_coupon", $"Mã {code} đã tồn tại.");
            coupon = new Coupon();
            _uow.Coupons.Add(coupon);
        }

        coupon.Code = code;
        coupon.DiscountType = req.DiscountType;
        coupon.DiscountValue = req.DiscountValue;
        coupon.MinOrder = req.MinOrder;
        coupon.ExpiresAt = req.ExpiresAt;
        coupon.UsageLimit = req.UsageLimit;
        coupon.IsActive = req.IsActive;
        await _uow.SaveChangesAsync(ct);
        return coupon;
    }

    public async Task<List<ShippingRule>> ListShippingRulesAsync(CancellationToken ct = default) =>
        (await _uow.ShippingRules.ListAsync(null, ct)).OrderBy(r => r.MinKm).ToList();

    public async Task<List<ShippingRule>> ReplaceShippingRulesAsync(List<ShippingRuleRequest> rules, CancellationToken ct = default)
    {
        if (rules.Count == 0) throw new DomainException(422, "empty_rules", "Cần ít nhất 1 bậc phí ship.");
        var existing = await _uow.ShippingRules.ListAsync(null, ct);
        _uow.ShippingRules.RemoveRange(existing);
        var list = rules.Select(r => new ShippingRule { MinKm = r.MinKm, MaxKm = r.MaxKm, Fee = r.Fee }).ToList();
        _uow.ShippingRules.AddRange(list);
        await _uow.SaveChangesAsync(ct);
        _cache.Remove(OrderService.ShippingRulesCacheKey);
        return list;
    }

    public async Task<object> GetSummaryReportAsync(CancellationToken ct = default)
    {
        var orders = await _uow.Orders.ListAsync(null, ct);
        var delivered = orders.Where(o => o.Status == OrderStatus.Delivered).ToList();
        return new
        {
            totalOrders = orders.Count,
            deliveredOrders = delivered.Count,
            cancelledOrders = orders.Count(o => o.Status == OrderStatus.Cancelled),
            activeOrders = orders.Count(o => o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled),
            totalGmv = delivered.Sum(o => o.Total),
            totalShippingRevenue = delivered.Sum(o => o.ShippingFee),
            approvedRestaurants = await _uow.Restaurants.CountAsync(r => r.ApprovalStatus == ApprovalStatus.Approved, ct),
            pendingRestaurants = await _uow.Restaurants.CountAsync(r => r.ApprovalStatus == ApprovalStatus.Pending, ct),
            approvedDrivers = await _uow.Drivers.CountAsync(d => d.ApprovalStatus == ApprovalStatus.Approved, ct),
            onlineDrivers = await _uow.Drivers.CountAsync(d => d.ApprovalStatus == ApprovalStatus.Approved && d.IsOnline, ct),
            pendingDrivers = await _uow.Drivers.CountAsync(d => d.ApprovalStatus == ApprovalStatus.Pending, ct),
            totalCustomers = await _uow.Customers.CountAsync(null, ct)
        };
    }

    public Task<PlatformAnalyticsDto> GetPlatformAnalyticsAsync(CancellationToken ct = default) =>
        _analytics.GetPlatformAnalyticsAsync(ct);

    public async Task<List<object>> GetOrderStatusLogsAsync(string? orderCode, CancellationToken ct = default)
    {
        var logs = await _uow.Orders.ListStatusLogsAsync(orderCode, 80, ct);
        return logs.Select(l => (object)new
        {
            l.Id,
            orderCode = l.Order.Code,
            l.OrderId,
            l.FromStatus,
            l.ToStatus,
            l.ActorRole,
            l.Reason,
            l.CreatedAt
        }).ToList();
    }

    public async Task<PagedResult<object>> GetOrderStatusLogsPagedAsync(string? orderCode, int page, int pageSize, CancellationToken ct = default)
    {
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 100);
        var (logs, total) = await _uow.Orders.ListStatusLogsPagedAsync(orderCode, safePage, safeSize, ct);
        var items = logs.Select(l => (object)new
        {
            l.Id,
            orderCode = l.Order.Code,
            l.OrderId,
            l.FromStatus,
            l.ToStatus,
            l.ActorRole,
            l.Reason,
            l.CreatedAt
        }).ToList();
        return new PagedResult<object>(items, safePage, safeSize, total, (int)Math.Ceiling(total / (double)safeSize));
    }
}
