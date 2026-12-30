using FoodCaoLanh.Api.Extensions;
using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCaoLanh.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
[Tags("Orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;
    public OrdersController(IOrderService orders) => _orders = orders;

    [HttpPost("quote")]
    [Authorize(Policy = "CustomerOnly")]
    public async Task<IActionResult> Quote([FromBody] OrderQuoteRequest req, CancellationToken ct) =>
        Ok(await _orders.QuoteAsync(User.GetUserId(), req, ct));

    /// <summary>Đặt đơn hàng mới (QT01: một quán/đơn, QT03: tự sinh mã xác nhận 6 số).</summary>
    [HttpPost]
    [Authorize(Policy = "CustomerOnly")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest req, CancellationToken ct)
    {
        var created = await _orders.CreateAsync(User.GetUserId(), req, ct);
        var id = created.GetType().GetProperty("Id")?.GetValue(created);
        return CreatedAtAction(nameof(GetDetail), new { id }, created);
    }

    [HttpGet("mine")]
    [Authorize(Policy = "CustomerOnly")]
    public async Task<IActionResult> ListMine(CancellationToken ct) =>
        Ok(await _orders.ListForCustomerAsync(User.GetUserId(), ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetDetail(Guid id, CancellationToken ct) =>
        Ok(await _orders.GetDetailAsync(User.GetUserId(), User.GetRole(), id, ct));

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateOrderStatusRequest req, CancellationToken ct) =>
        Ok(await _orders.UpdateStatusAsync(User.GetUserId(), User.GetRole(), id, req, ct));

    /// <summary>QT03 (ĐT18 - FoodHub): Shipper nhập mã 6 số do khách hàng đọc để xác nhận đã nhận hàng.</summary>
    [HttpPost("{id:guid}/confirm-delivery")]
    [Authorize(Policy = "DriverOnly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ConfirmDelivery(Guid id, [FromBody] ConfirmDeliveryRequest req, CancellationToken ct) =>
        Ok(await _orders.ConfirmDeliveryAsync(User.GetUserId(), id, req, ct));

    /// <summary>Khách hàng cấp lại mã xác nhận 6 số mới khi bị khóa do nhập sai quá 5 lần.</summary>
    [HttpPost("{id:guid}/regenerate-delivery-code")]
    [Authorize(Policy = "CustomerOnly")]
    [ProducesResponseType(typeof(RegenerateDeliveryCodeResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RegenerateDeliveryCode(Guid id, CancellationToken ct) =>
        Ok(await _orders.RegenerateDeliveryCodeAsync(User.GetUserId(), id, ct));

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = "CustomerOnly")]
    public async Task<IActionResult> CustomerCancel(Guid id, [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] CancelOrderRequest? req, CancellationToken ct) =>
        Ok(await _orders.CustomerCancelAsync(User.GetUserId(), id, req?.Reason, ct));

    [HttpPost("{id:guid}/review")]
    [Authorize(Policy = "CustomerOnly")]
    public async Task<IActionResult> CreateReview(Guid id, [FromBody] CreateReviewRequest req, CancellationToken ct) =>
        Ok(await _orders.CreateReviewAsync(User.GetUserId(), id, req, ct));

    /// <summary>Chương 5: Quán ăn hoặc Admin tạo mã QR bàn giao có chữ ký số HMAC-SHA256 (hiệu lực 15 phút).</summary>
    [HttpGet("{id:guid}/handover-qr")]
    [Authorize(Policy = "CanIssueQr")]
    [ProducesResponseType(typeof(HandoverQrResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GenerateHandoverQr(Guid id, CancellationToken ct) =>
        Ok(await _orders.GenerateHandoverQrAsync(User.GetUserId(), User.GetRole(), id, ct));

    /// <summary>Chương 5: Tài xế xác thực chữ ký HMAC-SHA256 &amp; thời hạn QR bàn giao, chặn quét trùng (409).</summary>
    [HttpPost("{id:guid}/verify-qr")]
    [ProducesResponseType(typeof(VerifyQrResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> VerifyHandoverQr(Guid id, [FromBody] VerifyQrRequest req, CancellationToken ct) =>
        Ok(await _orders.VerifyHandoverQrAsync(User.GetUserId(), User.GetRole(), id, req, ct));
}
