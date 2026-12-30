using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCaoLanh.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = "AdminOnly")]
[Tags("Admin")]
public sealed class AdminController : ControllerBase
{
    private readonly IAdminService _admin;
    public AdminController(IAdminService admin) => _admin = admin;

    [HttpGet("pending-approvals")]
    public async Task<IActionResult> GetPendingApprovals(CancellationToken ct) =>
        Ok(await _admin.GetPendingApprovalsAsync(ct));

    [HttpPatch("restaurants/{id:guid}/approval")]
    public async Task<IActionResult> DecideRestaurant(Guid id, [FromBody] ApprovalDecisionRequest req, CancellationToken ct) =>
        Ok(await _admin.DecideRestaurantAsync(id, req.Approved, ct));

    [HttpPatch("drivers/{id:guid}/approval")]
    public async Task<IActionResult> DecideDriver(Guid id, [FromBody] ApprovalDecisionRequest req, CancellationToken ct) =>
        Ok(await _admin.DecideDriverAsync(id, req.Approved, ct));

    [HttpGet("users")]
    public async Task<IActionResult> ListUsers(CancellationToken ct) =>
        Ok(await _admin.ListUsersAsync(ct));

    /// <summary>Danh sách người dùng có lọc và phân trang (không bao giờ trả PasswordHash).</summary>
    [HttpGet("users/paged")]
    [ProducesResponseType(typeof(PagedResult<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListUsersPaged(
        [FromQuery] UserRole? role,
        [FromQuery] AccountStatus? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default) =>
        Ok(await _admin.ListUsersPagedAsync(role, status, search, page, pageSize, ct));

    [HttpPatch("users/{id:guid}/status")]
    public async Task<IActionResult> UpdateUserStatus(Guid id, [FromBody] UserStatusUpdateRequest req, CancellationToken ct) =>
        Ok(await _admin.UpdateUserStatusAsync(id, req.Status, ct));

    [HttpGet("coupons")]
    public async Task<IActionResult> ListCoupons(CancellationToken ct) =>
        Ok(await _admin.ListCouponsAsync(ct));

    [HttpPost("coupons")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateCoupon([FromBody] CouponRequest req, CancellationToken ct)
    {
        var created = await _admin.UpsertCouponAsync(null, req, ct);
        return Created($"/api/admin/coupons/{created.Id}", created);
    }

    [HttpPut("coupons/{id:guid}")]
    public async Task<IActionResult> UpdateCoupon(Guid id, [FromBody] CouponRequest req, CancellationToken ct) =>
        Ok(await _admin.UpsertCouponAsync(id, req, ct));

    [HttpGet("shipping-rules")]
    public async Task<IActionResult> ListShippingRules(CancellationToken ct) =>
        Ok(await _admin.ListShippingRulesAsync(ct));

    [HttpPut("shipping-rules")]
    public async Task<IActionResult> ReplaceShippingRules([FromBody] List<ShippingRuleRequest> rules, CancellationToken ct) =>
        Ok(await _admin.ReplaceShippingRulesAsync(rules, ct));

    [HttpGet("reports/summary")]
    public async Task<IActionResult> GetSummaryReport(CancellationToken ct) =>
        Ok(await _admin.GetSummaryReportAsync(ct));

    /// <summary>Chức năng mở rộng MR2: Phân tích doanh thu quán &amp; hiệu suất shipper bằng Dapper Raw SQL.</summary>
    [HttpGet("reports/analytics")]
    [ProducesResponseType(typeof(PlatformAnalyticsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPlatformAnalytics(CancellationToken ct) =>
        Ok(await _admin.GetPlatformAnalyticsAsync(ct));

    [HttpGet("order-logs")]
    public async Task<IActionResult> GetOrderStatusLogs([FromQuery] string? orderCode, CancellationToken ct) =>
        Ok(await _admin.GetOrderStatusLogsAsync(orderCode, ct));

    /// <summary>Nhật ký trạng thái đơn hàng có phân trang.</summary>
    [HttpGet("order-logs/paged")]
    [ProducesResponseType(typeof(PagedResult<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOrderStatusLogsPaged([FromQuery] string? orderCode, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        Ok(await _admin.GetOrderStatusLogsPagedAsync(orderCode, page, pageSize, ct));
}
