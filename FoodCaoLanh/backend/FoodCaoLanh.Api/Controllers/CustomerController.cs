using FoodCaoLanh.Api.Extensions;
using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCaoLanh.Api.Controllers;

[ApiController]
[Route("api/customer")]
[Authorize(Policy = "CustomerOnly")]
[Tags("Customer")]
public sealed class CustomerController : ControllerBase
{
    private readonly ICustomerService _customer;
    public CustomerController(ICustomerService customer) => _customer = customer;

    [HttpGet("addresses")]
    public async Task<IActionResult> ListAddresses(CancellationToken ct) =>
        Ok(await _customer.ListAddressesAsync(User.GetUserId(), ct));

    [HttpPost("addresses")]
    public async Task<IActionResult> AddAddress([FromBody] AddressRequest req, CancellationToken ct) =>
        Ok(await _customer.AddAddressAsync(User.GetUserId(), req, ct));

    [HttpDelete("addresses/{id:guid}")]
    public async Task<IActionResult> DeleteAddress(Guid id, CancellationToken ct)
    {
        await _customer.DeleteAddressAsync(User.GetUserId(), id, ct);
        return NoContent();
    }

    [HttpGet("wallet")]
    public async Task<IActionResult> GetWallet(CancellationToken ct) =>
        Ok(await _customer.GetWalletAsync(User.GetUserId(), ct));

    [HttpPost("wallet/topup")]
    public async Task<IActionResult> TopUp([FromBody] WalletTopUpRequest req, CancellationToken ct) =>
        Ok(await _customer.TopUpWalletAsync(User.GetUserId(), req.Amount, ct));

    /// <summary>Lấy danh sách mã giảm giá đang còn hiệu lực (Công khai).</summary>
    [HttpGet("/api/coupons/active")]
    [AllowAnonymous]
    [Tags("Coupons")]
    public async Task<IActionResult> ListActiveCoupons(CancellationToken ct) =>
        Ok(await _customer.ListActiveCouponsAsync(ct));
}
