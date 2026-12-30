using FoodCaoLanh.Api.Extensions;
using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCaoLanh.Api.Controllers;

[ApiController]
[Route("api/driver")]
[Authorize(Policy = "DriverOnly")]
[Tags("Driver")]
public sealed class DriverController : ControllerBase
{
    private readonly IDriverService _driver;
    public DriverController(IDriverService driver) => _driver = driver;

    [HttpGet("me")]
    public async Task<IActionResult> GetProfile(CancellationToken ct) =>
        Ok(await _driver.GetProfileAsync(User.GetUserId(), ct));

    [HttpPatch("me/availability")]
    public async Task<IActionResult> SetAvailability([FromBody] DriverAvailabilityRequest req, CancellationToken ct) =>
        Ok(await _driver.SetAvailabilityAsync(User.GetUserId(), req.IsOnline, ct));

    [HttpPatch("me/location")]
    public async Task<IActionResult> UpdateLocation([FromBody] DriverLocationRequest req, CancellationToken ct) =>
        Ok(await _driver.UpdateLocationAsync(User.GetUserId(), req.Lat, req.Lng, ct));

    [HttpGet("available-orders")]
    public async Task<IActionResult> ListAvailableOrders(CancellationToken ct) =>
        Ok(await _driver.ListAvailableOrdersAsync(User.GetUserId(), ct));

    [HttpPost("orders/{id:guid}/accept")]
    public async Task<IActionResult> AcceptOrder(Guid id, CancellationToken ct) =>
        Ok(await _driver.AcceptOrderAsync(User.GetUserId(), id, ct));

    [HttpPost("orders/{id:guid}/cancel")]
    public async Task<IActionResult> CancelOrder(Guid id, [FromBody] DriverCancelRequest req, CancellationToken ct) =>
        Ok(await _driver.CancelAcceptedOrderAsync(User.GetUserId(), id, req.Reason, ct));

    [HttpGet("earnings")]
    public async Task<IActionResult> GetEarnings([FromQuery] string? period, CancellationToken ct) =>
        Ok(await _driver.GetEarningsAsync(User.GetUserId(), period ?? "all", ct));
}
