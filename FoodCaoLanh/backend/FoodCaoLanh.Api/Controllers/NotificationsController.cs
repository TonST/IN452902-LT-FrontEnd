using FoodCaoLanh.Api.Extensions;
using FoodCaoLanh.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCaoLanh.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
[Tags("Notifications")]
public sealed class NotificationsController : ControllerBase
{
    private readonly INotificationService _ntf;
    public NotificationsController(INotificationService ntf) => _ntf = ntf;

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) =>
        Ok(await _ntf.ListAsync(User.GetUserId(), ct));

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        await _ntf.MarkAllReadAsync(User.GetUserId(), ct);
        return Ok(new { message = "Đã đánh dấu tất cả là đã đọc." });
    }
}
