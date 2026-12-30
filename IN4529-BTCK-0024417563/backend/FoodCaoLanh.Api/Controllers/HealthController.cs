using Microsoft.AspNetCore.Mvc;

namespace FoodCaoLanh.Api.Controllers;

[ApiController]
public sealed class HealthController : ControllerBase
{
    /// <summary>Kiểm tra sức khỏe dịch vụ FoodCaoLanh API (.NET 10 Clean Architecture).</summary>
    [HttpGet("/health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Health() =>
        Ok(new
        {
            status = "Healthy",
            app = "FoodCaoLanh API v2.0 (.NET 10 Clean Architecture)",
            timestampUtc = DateTime.UtcNow
        });
}
