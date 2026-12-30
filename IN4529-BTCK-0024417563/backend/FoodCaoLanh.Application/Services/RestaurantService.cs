using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Domain.Exceptions;
using FoodCaoLanh.Domain.ValueObjects;

namespace FoodCaoLanh.Application.Services;

public sealed class RestaurantService : IRestaurantService
{
    public const string PublicCatalogCacheKey = "restaurants:public:catalog";

    private readonly IUnitOfWork _uow;
    private readonly ICacheService _cache;
    private readonly IAnalyticsReadRepository _analytics;

    public RestaurantService(IUnitOfWork uow, ICacheService cache, IAnalyticsReadRepository analytics)
    {
        _uow = uow;
        _cache = cache;
        _analytics = analytics;
    }

    public async Task<List<object>> ListPublicAsync(string? category, string? search, double? lat, double? lng, CancellationToken ct = default)
    {
        // Cache-Aside (IN4533 Bài 6 - MR2): Lưu đệm danh mục quán ăn & đánh giá trong 60 giây
        var snapshot = await _cache.GetOrCreateAsync(
            PublicCatalogCacheKey,
            TimeSpan.FromSeconds(60),
            async token => (
                Restaurants: await _uow.Restaurants.ListApprovedAcceptingWithCatalogAsync(token),
                Reviews: await _uow.Reviews.ListAsync(null, token)
            ),
            ct);

        var list = snapshot.Restaurants;
        var reviews = snapshot.Reviews;

        if (!string.IsNullOrWhiteSpace(category) && !string.Equals(category, "Tất cả", StringComparison.OrdinalIgnoreCase))
        {
            var catLower = category.Trim().ToLowerInvariant();
            list = list.Where(r => r.Categories.Any(c => c.Name.ToLowerInvariant().Contains(catLower))).ToList();
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToLowerInvariant();
            list = list.Where(r =>
                r.Name.ToLowerInvariant().Contains(q) ||
                r.Description.ToLowerInvariant().Contains(q) ||
                r.MenuItems.Any(m => m.IsAvailable && m.Name.ToLowerInvariant().Contains(q))).ToList();
        }

        var origin = new GeoCoordinate(lat ?? 10.4550, lng ?? 105.6320);

        return list.Select(r =>
        {
            var rRevs = reviews.Where(x => x.RestaurantId == r.Id).ToList();
            var km = origin.DistanceToKm(r.GetCoordinate());
            return new
            {
                r.Id,
                r.Name,
                r.Description,
                r.Address,
                r.Lat,
                r.Lng,
                r.CoverImage,
                r.OpenTime,
                r.CloseTime,
                r.IsAccepting,
                categories = r.Categories.Select(c => c.Name).ToList(),
                menuCount = r.MenuItems.Count(m => m.IsAvailable),
                avgRating = rRevs.Count > 0 ? Math.Round(rRevs.Average(x => x.RestaurantRating), 1) : 5.0,
                reviewCount = rRevs.Count,
                distanceKm = km,
                etaMinutes = GeoCoordinate.EstimateDeliveryMinutes(km)
            };
        }).OrderBy(x => x.distanceKm).Cast<object>().ToList();
    }

    public async Task<PagedResult<object>> ListPublicPagedAsync(string? category, string? search, double? lat, double? lng, int page, int pageSize, CancellationToken ct = default)
    {
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 50);
        var all = await ListPublicAsync(category, search, lat, lng, ct);
        var total = all.Count;
        var items = all.Skip((safePage - 1) * safeSize).Take(safeSize).ToList();
        var totalPages = (int)Math.Ceiling(total / (double)safeSize);
        return new PagedResult<object>(items, safePage, safeSize, total, totalPages);
    }

    public async Task<object> GetPublicDetailAsync(Guid id, CancellationToken ct = default)
    {
        var r = await _uow.Restaurants.GetApprovedDetailAsync(id, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy quán ăn.");

        var reviews = (await _uow.Reviews.ListAsync(x => x.RestaurantId == r.Id, ct))
            .OrderByDescending(x => x.CreatedAt).ToList();

        return new
        {
            r.Id,
            r.Name,
            r.Description,
            r.Address,
            r.Lat,
            r.Lng,
            r.CoverImage,
            r.OpenTime,
            r.CloseTime,
            r.IsAccepting,
            ownerPhone = r.OwnerUser.Phone,
            avgRating = reviews.Count > 0 ? Math.Round(reviews.Average(x => x.RestaurantRating), 1) : 5.0,
            reviewCount = reviews.Count,
            categories = r.Categories
                .Select(c => new
                {
                    c.Id,
                    c.Name,
                    items = r.MenuItems.Where(m => m.CategoryId == c.Id)
                        .OrderByDescending(m => m.Price)
                        .Select(m => new
                        {
                            m.Id, m.CategoryId, m.Name, m.Description, m.Price, m.Image, m.IsAvailable
                        }).ToList()
                })
                .OrderByDescending(c => c.items.FirstOrDefault()?.Price ?? 0m)
                .ToList(),
            reviews = reviews.Select(rv => new
            {
                rv.Id, rv.OrderId, rv.RestaurantRating, rv.DriverRating, rv.Comment, rv.RestaurantReply, rv.CreatedAt
            }).ToList()
        };
    }

    public async Task<List<object>> ListOwnedAsync(Guid ownerId, CancellationToken ct = default)
    {
        var list = await _uow.Restaurants.ListOwnedWithCatalogAsync(ownerId, ct);
        return list.Select(r => (object)new
        {
            r.Id, r.Name, r.Description, r.Address, r.Lat, r.Lng, r.CoverImage, r.OpenTime, r.CloseTime,
            r.IsAccepting, approvalStatus = r.ApprovalStatus.ToString(),
            categories = r.Categories.Select(c => new { c.Id, c.Name }).ToList(),
            menuItems = r.MenuItems.Select(m => new
            {
                m.Id, m.CategoryId, m.Name, m.Description, m.Price, m.Image, m.IsAvailable
            }).ToList()
        }).ToList();
    }

    private async Task<Restaurant> RequireOwnedAsync(Guid ownerId, Guid? restaurantId, CancellationToken ct) =>
        await _uow.Restaurants.GetOwnedAsync(ownerId, restaurantId, ct)
        ?? throw new DomainException(404, "not_found", "Không tìm thấy quán ăn thuộc quyền quản lý của bạn.");

    public async Task<object> UpdateProfileAsync(Guid ownerId, Guid? restaurantId, UpdateRestaurantRequest req, CancellationToken ct = default)
    {
        var r = await RequireOwnedAsync(ownerId, restaurantId, ct);
        if (string.IsNullOrWhiteSpace(req.Name)) throw new DomainException(422, "invalid_name", "Tên quán không được trống.");
        r.Name = req.Name.Trim();
        r.Description = req.Description?.Trim() ?? string.Empty;
        r.Address = req.Address.Trim();
        if (!string.IsNullOrWhiteSpace(req.CoverImage)) r.CoverImage = req.CoverImage.Trim();
        if (!string.IsNullOrWhiteSpace(req.OpenTime)) r.OpenTime = req.OpenTime.Trim();
        if (!string.IsNullOrWhiteSpace(req.CloseTime)) r.CloseTime = req.CloseTime.Trim();
        if (req.Lat.HasValue) r.Lat = req.Lat.Value;
        if (req.Lng.HasValue) r.Lng = req.Lng.Value;
        await _uow.SaveChangesAsync(ct);
        _cache.RemoveByPrefix("restaurants:");
        return new { r.Id, r.Name, r.Description, r.Address, r.CoverImage, r.OpenTime, r.CloseTime, r.IsAccepting };
    }

    public async Task<object> ToggleAcceptingAsync(Guid ownerId, Guid? restaurantId, bool isAccepting, CancellationToken ct = default)
    {
        var r = await RequireOwnedAsync(ownerId, restaurantId, ct);
        r.IsAccepting = isAccepting;
        await _uow.SaveChangesAsync(ct);
        _cache.RemoveByPrefix("restaurants:");
        return new { r.Id, r.IsAccepting };
    }

    public async Task<MenuCategory> AddCategoryAsync(Guid ownerId, Guid? restaurantId, string name, CancellationToken ct = default)
    {
        var r = await RequireOwnedAsync(ownerId, restaurantId, ct);
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException(422, "invalid_name", "Tên nhóm món không được trống.");
        var cat = new MenuCategory { RestaurantId = r.Id, Name = name.Trim() };
        _uow.Restaurants.AddCategory(cat);
        await _uow.SaveChangesAsync(ct);
        _cache.RemoveByPrefix("restaurants:");
        return cat;
    }

    public async Task<object> AddItemAsync(Guid ownerId, Guid? restaurantId, MenuItemRequest req, CancellationToken ct = default)
    {
        var r = await RequireOwnedAsync(ownerId, restaurantId, ct);
        if (string.IsNullOrWhiteSpace(req.Name)) throw new DomainException(422, "invalid_name", "Tên món không được trống.");
        if (req.Price <= 0) throw new DomainException(422, "invalid_price", "Giá món phải lớn hơn 0.");

        var catId = req.CategoryId;
        if (!r.Categories.Any(c => c.Id == catId))
        {
            var firstCat = r.Categories.FirstOrDefault();
            if (firstCat == null)
            {
                firstCat = new MenuCategory { RestaurantId = r.Id, Name = "Món chính" };
                _uow.Restaurants.AddCategory(firstCat);
            }
            catId = firstCat.Id;
        }

        var item = new MenuItem
        {
            RestaurantId = r.Id,
            CategoryId = catId,
            Name = req.Name.Trim(),
            Description = req.Description?.Trim() ?? string.Empty,
            Price = req.Price,
            Image = string.IsNullOrWhiteSpace(req.Image) ? r.CoverImage : req.Image.Trim(),
            IsAvailable = req.IsAvailable
        };
        _uow.Restaurants.AddMenuItem(item);
        await _uow.SaveChangesAsync(ct);
        _cache.RemoveByPrefix("restaurants:");
        return new { item.Id, item.CategoryId, item.Name, item.Description, item.Price, item.Image, item.IsAvailable };
    }

    public async Task<object> UpdateItemAsync(Guid ownerId, Guid itemId, MenuItemRequest req, CancellationToken ct = default)
    {
        var item = await _uow.Restaurants.GetMenuItemForOwnerAsync(ownerId, itemId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy món ăn.");
        item.UpdateDetails(req.Name, req.Description, req.Price, req.Image, req.CategoryId, req.IsAvailable);
        await _uow.SaveChangesAsync(ct);
        _cache.RemoveByPrefix("restaurants:");
        return new { item.Id, item.CategoryId, item.Name, item.Description, item.Price, item.Image, item.IsAvailable };
    }

    public async Task DeleteItemAsync(Guid ownerId, Guid itemId, CancellationToken ct = default)
    {
        var item = await _uow.Restaurants.GetMenuItemForOwnerAsync(ownerId, itemId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy món ăn.");
        _uow.Restaurants.RemoveMenuItem(item);
        await _uow.SaveChangesAsync(ct);
        _cache.RemoveByPrefix("restaurants:");
    }

    public async Task<object> ToggleItemAvailabilityAsync(Guid ownerId, Guid itemId, bool isAvailable, CancellationToken ct = default)
    {
        var item = await _uow.Restaurants.GetMenuItemForOwnerAsync(ownerId, itemId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy món ăn.");
        item.IsAvailable = isAvailable;
        await _uow.SaveChangesAsync(ct);
        _cache.RemoveByPrefix("restaurants:");
        return new { item.Id, item.IsAvailable };
    }

    public async Task<object> GetStatisticsAsync(Guid ownerId, Guid? restaurantId, string period, CancellationToken ct = default)
    {
        var owned = await _uow.Restaurants.ListAsync(r => r.OwnerUserId == ownerId, ct);
        var ownedIds = owned.Select(r => r.Id).ToList();
        var filterIds = restaurantId.HasValue && ownedIds.Contains(restaurantId.Value) ? new List<Guid> { restaurantId.Value } : ownedIds;

        var fromUtc = period?.ToLowerInvariant() switch
        {
            "day" => DateTime.UtcNow.Date,
            "week" => DateTime.UtcNow.Date.AddDays(-7),
            "month" => DateTime.UtcNow.Date.AddDays(-30),
            _ => DateTime.MinValue
        };

        var orders = await _uow.Orders.ListForRestaurantsSinceAsync(filterIds, fromUtc, ct);
        var delivered = orders.Where(o => o.Status == OrderStatus.Delivered).ToList();
        var topItems = delivered.SelectMany(o => o.Items)
            .GroupBy(i => i.ItemName)
            .Select(g => new { name = g.Key, quantitySold = g.Sum(x => x.Quantity), revenue = g.Sum(x => x.UnitPrice * x.Quantity) })
            .OrderByDescending(x => x.quantitySold)
            .Take(8)
            .ToList();

        var reviews = (await _uow.Reviews.ListAsync(rv => filterIds.Contains(rv.RestaurantId), ct))
            .OrderByDescending(rv => rv.CreatedAt).ToList();

        return new
        {
            period = period ?? "all",
            totalOrders = orders.Count,
            deliveredOrders = delivered.Count,
            cancelledOrders = orders.Count(o => o.Status == OrderStatus.Cancelled),
            totalRevenue = delivered.Sum(o => Math.Max(0, o.Subtotal - o.Discount)),
            topItems,
            reviews = reviews.Select(rv => new
            {
                rv.Id, rv.OrderId, rv.RestaurantRating, rv.DriverRating, rv.Comment, rv.RestaurantReply, rv.CreatedAt
            })
        };
    }

    public async Task<IReadOnlyList<RestaurantRevenueRowDto>> GetAnalyticsAsync(Guid ownerId, Guid? restaurantId, CancellationToken ct = default)
    {
        var ownedIds = (await _uow.Restaurants.ListAsync(r => r.OwnerUserId == ownerId, ct)).Select(r => r.Id).ToList();
        var filterIds = restaurantId.HasValue && ownedIds.Contains(restaurantId.Value) ? new List<Guid> { restaurantId.Value } : ownedIds;
        return await _analytics.GetRestaurantAnalyticsAsync(filterIds, ct);
    }

    public async Task<object> ReplyReviewAsync(Guid ownerId, Guid reviewId, string reply, CancellationToken ct = default)
    {
        var ownedIds = (await _uow.Restaurants.ListAsync(r => r.OwnerUserId == ownerId, ct)).Select(r => r.Id).ToList();
        var rv = (await _uow.Reviews.ListAsync(x => x.Id == reviewId && ownedIds.Contains(x.RestaurantId), ct)).FirstOrDefault()
            ?? throw new DomainException(404, "not_found", "Không tìm thấy đánh giá.");
        rv.RestaurantReply = reply.Trim();
        await _uow.SaveChangesAsync(ct);
        return new { rv.Id, rv.RestaurantReply };
    }
}
