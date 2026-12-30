using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Domain.Exceptions;

namespace FoodCaoLanh.Api.Extensions;

public static class ClaimsExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var val = user.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(val, out var id) ? id : throw new DomainException(401, "unauthorized", "Token không hợp lệ.");
    }

    public static UserRole GetRole(this ClaimsPrincipal user)
    {
        var val = user.FindFirstValue("role") ?? user.FindFirstValue(ClaimTypes.Role);
        return Enum.TryParse<UserRole>(val, out var r) ? r : throw new DomainException(401, "unauthorized", "Thiếu vai trò.");
    }

    public static string GetJti(this ClaimsPrincipal user) =>
        user.FindFirstValue(JwtRegisteredClaimNames.Jti) ?? string.Empty;
}
