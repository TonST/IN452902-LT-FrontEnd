using FoodCaoLanh.Api.Extensions;
using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FoodCaoLanh.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Tags("Auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    public AuthController(IAuthService auth) => _auth = auth;

    /// <summary>Đăng ký tài khoản (Customer, Restaurant, Driver) với Argon2id.</summary>
    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req, CancellationToken ct) =>
        Ok(await _auth.RegisterAsync(req, ct));

    /// <summary>Đăng nhập nhận JWT Access Token và Refresh Token.</summary>
    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login([FromBody] LoginRequest req, CancellationToken ct) =>
        Ok(await _auth.LoginAsync(req, ct));

    /// <summary>Làm mới JWT Access Token bằng Refresh Token Rotation.</summary>
    [HttpPost("refresh")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest req, CancellationToken ct) =>
        Ok(await _auth.RefreshAsync(req, ct));

    /// <summary>Đăng xuất và thu hồi Access Token (JTI) lẫn Refresh Token.</summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout([FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] LogoutRequest? req, CancellationToken ct)
    {
        await _auth.LogoutAsync(User.GetJti(), DateTime.UtcNow.AddHours(4), req?.RefreshToken, ct);
        return Ok(new { message = "Đã đăng xuất và vô hiệu hóa token hiện tại." });
    }

    /// <summary>Đổi mật khẩu tài khoản hiện tại.</summary>
    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req, CancellationToken ct)
    {
        await _auth.ChangePasswordAsync(User.GetUserId(), req, ct);
        return Ok(new { message = "Đổi mật khẩu thành công." });
    }

    /// <summary>Yêu cầu mã OTP khôi phục mật khẩu.</summary>
    [HttpPost("forgot-password")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest req, CancellationToken ct)
    {
        var otp = await _auth.RequestOtpAsync(req, ct);
        return Ok(new { message = "Đã gửi mã OTP mô phỏng.", demoOtp = otp });
    }

    /// <summary>Đặt lại mật khẩu bằng mã OTP.</summary>
    [HttpPost("reset-password")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest req, CancellationToken ct)
    {
        await _auth.ResetPasswordAsync(req, ct);
        return Ok(new { message = "Đặt lại mật khẩu thành công." });
    }
}
