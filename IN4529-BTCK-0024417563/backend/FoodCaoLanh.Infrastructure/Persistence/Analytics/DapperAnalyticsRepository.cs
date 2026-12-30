using System.Data;
using Dapper;
using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FoodCaoLanh.Infrastructure.Persistence.Analytics;

/// <summary>
/// Chức năng mở rộng MR2 (IN4211 Chương 4 tự đọc - Dapper):
/// Truy vấn tổng hợp báo cáo bằng Raw SQL tham số hóa (JOIN, LEFT JOIN, GROUP BY),
/// tương thích cả PostgreSQL 16 và SQLite, an toàn tuyệt đối trước SQL Injection.
/// </summary>
public sealed class DapperAnalyticsRepository : IAnalyticsReadRepository
{
    private readonly AppDbContext _db;

    public DapperAnalyticsRepository(AppDbContext db) => _db = db;

    private sealed class RestaurantRowRaw
    {
        public string RestaurantId { get; set; } = string.Empty;
        public string RestaurantName { get; set; } = string.Empty;
        public long TotalOrders { get; set; }
        public long DeliveredOrders { get; set; }
        public double Revenue { get; set; }
        public double AvgRating { get; set; }
    }

    private sealed class DriverRowRaw
    {
        public string DriverId { get; set; } = string.Empty;
        public string DriverName { get; set; } = string.Empty;
        public string PlateNumber { get; set; } = string.Empty;
        public long CompletedTrips { get; set; }
        public long ActiveOrders { get; set; }
        public double TotalShippingEarnings { get; set; }
        public double AvgRating { get; set; }
    }

    private sealed class BreakdownRowRaw
    {
        public string Key { get; set; } = string.Empty;
        public long OrderCount { get; set; }
        public double TotalAmount { get; set; }
    }

    public async Task<PlatformAnalyticsDto> GetPlatformAnalyticsAsync(CancellationToken ct = default)
    {
        var conn = _db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(ct);

        var parameters = new
        {
            Approved = ApprovalStatus.Approved.ToString(),
            Delivered = OrderStatus.Delivered.ToString(),
            Cancelled = OrderStatus.Cancelled.ToString()
        };

        const string topRestaurantsSql = """
            SELECT
                CAST(r."Id" AS TEXT) AS RestaurantId,
                r."Name" AS RestaurantName,
                COUNT(DISTINCT o."Id") AS TotalOrders,
                COALESCE(SUM(CASE WHEN o."Status" = @Delivered THEN 1 ELSE 0 END), 0) AS DeliveredOrders,
                CAST(COALESCE(SUM(CASE WHEN o."Status" = @Delivered THEN o."Total" ELSE 0 END), 0) AS DOUBLE PRECISION) AS Revenue,
                CAST(COALESCE((SELECT ROUND(AVG(rv."RestaurantRating"), 2) FROM "Reviews" rv WHERE rv."RestaurantId" = r."Id"), 5.0) AS DOUBLE PRECISION) AS AvgRating
            FROM "Restaurants" r
            LEFT JOIN "Orders" o ON o."RestaurantId" = r."Id"
            WHERE r."ApprovalStatus" = @Approved
            GROUP BY r."Id", r."Name"
            ORDER BY Revenue DESC, TotalOrders DESC
            LIMIT 10;
            """;

        const string topDriversSql = """
            SELECT
                CAST(d."UserId" AS TEXT) AS DriverId,
                d."FullName" AS DriverName,
                d."PlateNumber" AS PlateNumber,
                COALESCE(SUM(CASE WHEN o."Status" = @Delivered THEN 1 ELSE 0 END), 0) AS CompletedTrips,
                COALESCE(SUM(CASE WHEN o."Id" IS NOT NULL AND o."Status" <> @Delivered AND o."Status" <> @Cancelled THEN 1 ELSE 0 END), 0) AS ActiveOrders,
                CAST(COALESCE(SUM(CASE WHEN o."Status" = @Delivered THEN o."ShippingFee" ELSE 0 END), 0) AS DOUBLE PRECISION) AS TotalShippingEarnings,
                CAST(COALESCE((SELECT ROUND(AVG(rv."DriverRating"), 2) FROM "Reviews" rv WHERE rv."DriverId" = d."UserId"), 5.0) AS DOUBLE PRECISION) AS AvgRating
            FROM "Drivers" d
            LEFT JOIN "Orders" o ON o."DriverId" = d."UserId"
            WHERE d."ApprovalStatus" = @Approved
            GROUP BY d."UserId", d."FullName", d."PlateNumber"
            ORDER BY CompletedTrips DESC, TotalShippingEarnings DESC
            LIMIT 10;
            """;

        const string statusBreakdownSql = """
            SELECT
                o."Status" AS Key,
                COUNT(*) AS OrderCount,
                CAST(COALESCE(SUM(o."Total"), 0) AS DOUBLE PRECISION) AS TotalAmount
            FROM "Orders" o
            GROUP BY o."Status"
            ORDER BY OrderCount DESC;
            """;

        const string paymentBreakdownSql = """
            SELECT
                o."PaymentMethod" AS Key,
                COUNT(*) AS OrderCount,
                CAST(COALESCE(SUM(o."Total"), 0) AS DOUBLE PRECISION) AS TotalAmount
            FROM "Orders" o
            GROUP BY o."PaymentMethod"
            ORDER BY OrderCount DESC;
            """;

        var topRestaurants = (await conn.QueryAsync<RestaurantRowRaw>(
            new CommandDefinition(topRestaurantsSql, parameters, cancellationToken: ct)))
            .Select(r => new RestaurantRevenueRowDto
            {
                RestaurantId = r.RestaurantId,
                RestaurantName = r.RestaurantName,
                TotalOrders = (int)r.TotalOrders,
                DeliveredOrders = (int)r.DeliveredOrders,
                Revenue = Math.Round((decimal)r.Revenue, 0),
                AvgRating = Math.Round(r.AvgRating, 1)
            }).ToList();

        var topDrivers = (await conn.QueryAsync<DriverRowRaw>(
            new CommandDefinition(topDriversSql, parameters, cancellationToken: ct)))
            .Select(d => new DriverPerformanceRowDto
            {
                DriverId = d.DriverId,
                DriverName = d.DriverName,
                PlateNumber = d.PlateNumber,
                CompletedTrips = (int)d.CompletedTrips,
                ActiveOrders = (int)d.ActiveOrders,
                TotalShippingEarnings = Math.Round((decimal)d.TotalShippingEarnings, 0),
                AvgRating = Math.Round(d.AvgRating, 1)
            }).ToList();

        var statusBreakdown = (await conn.QueryAsync<BreakdownRowRaw>(
            new CommandDefinition(statusBreakdownSql, parameters, cancellationToken: ct)))
            .Select(s => new StatusBreakdownRowDto
            {
                Status = s.Key,
                OrderCount = (int)s.OrderCount,
                TotalAmount = Math.Round((decimal)s.TotalAmount, 0)
            }).ToList();

        var paymentBreakdown = (await conn.QueryAsync<BreakdownRowRaw>(
            new CommandDefinition(paymentBreakdownSql, parameters, cancellationToken: ct)))
            .Select(p => new PaymentBreakdownRowDto
            {
                PaymentMethod = p.Key,
                OrderCount = (int)p.OrderCount,
                TotalAmount = Math.Round((decimal)p.TotalAmount, 0)
            }).ToList();

        return new PlatformAnalyticsDto(
            QueryEngine: $"Dapper 2.x ({conn.GetType().Name})",
            GeneratedAtUtc: DateTime.UtcNow,
            TopRestaurants: topRestaurants,
            TopDrivers: topDrivers,
            StatusBreakdown: statusBreakdown,
            PaymentBreakdown: paymentBreakdown);
    }

    public async Task<IReadOnlyList<RestaurantRevenueRowDto>> GetRestaurantAnalyticsAsync(
        IEnumerable<Guid> restaurantIds,
        CancellationToken ct = default)
    {
        var ids = restaurantIds.Select(x => x.ToString().ToUpperInvariant()).ToList();
        if (ids.Count == 0) return Array.Empty<RestaurantRevenueRowDto>();

        var conn = _db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(ct);

        const string sql = """
            SELECT
                CAST(r."Id" AS TEXT) AS RestaurantId,
                r."Name" AS RestaurantName,
                COUNT(DISTINCT o."Id") AS TotalOrders,
                COALESCE(SUM(CASE WHEN o."Status" = @Delivered THEN 1 ELSE 0 END), 0) AS DeliveredOrders,
                CAST(COALESCE(SUM(CASE WHEN o."Status" = @Delivered THEN o."Total" ELSE 0 END), 0) AS DOUBLE PRECISION) AS Revenue,
                CAST(COALESCE((SELECT ROUND(AVG(rv."RestaurantRating"), 2) FROM "Reviews" rv WHERE rv."RestaurantId" = r."Id"), 5.0) AS DOUBLE PRECISION) AS AvgRating
            FROM "Restaurants" r
            LEFT JOIN "Orders" o ON o."RestaurantId" = r."Id"
            WHERE UPPER(CAST(r."Id" AS TEXT)) IN @Ids
            GROUP BY r."Id", r."Name"
            ORDER BY Revenue DESC;
            """;

        var rows = await conn.QueryAsync<RestaurantRowRaw>(
            new CommandDefinition(sql, new { Delivered = OrderStatus.Delivered.ToString(), Ids = ids }, cancellationToken: ct));

        return rows.Select(r => new RestaurantRevenueRowDto
        {
            RestaurantId = r.RestaurantId,
            RestaurantName = r.RestaurantName,
            TotalOrders = (int)r.TotalOrders,
            DeliveredOrders = (int)r.DeliveredOrders,
            Revenue = Math.Round((decimal)r.Revenue, 0),
            AvgRating = Math.Round(r.AvgRating, 1)
        }).ToList();
    }
}
