using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Domain.Exceptions;
using Microsoft.IdentityModel.Tokens;

namespace FoodCaoLanh.Infrastructure.Security;

public sealed class JwtSettings
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "FoodCaoLanh";
    public string Audience { get; set; } = "FoodCaoLanh.Clients";
    public int AccessTokenMinutes { get; set; } = 60;
    public int RefreshTokenDays { get; set; } = 7;
    public string QrSigningKey { get; set; } = string.Empty;
}

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtSettings _settings;
    public JwtTokenService(JwtSettings settings) => _settings = settings;

    public (string Token, string Jti, DateTime ExpiresAtUtc) GenerateAccessToken(User user)
    {
        var jti = Guid.NewGuid().ToString("N");
        var expires = DateTime.UtcNow.AddMinutes(_settings.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, jti),
            new("phone", user.Phone),
            new("role", user.Role.ToString())
        };

        // Named Policy claim theo chuẩn CodeLab IN4211 Chương 5 (CanIssueQr)
        if (user.Role is UserRole.Restaurant or UserRole.Admin)
            claims.Add(new Claim("permission", "qr.issue"));

        var creds = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            _settings.Issuer,
            _settings.Audience,
            claims,
            expires: expires,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), jti, expires);
    }

    public (string RawToken, string TokenHash, DateTime ExpiresAtUtc) GenerateRefreshToken()
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
        return (raw, HashRefreshToken(raw), DateTime.UtcNow.AddDays(_settings.RefreshTokenDays));
    }

    public string HashRefreshToken(string rawToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(bytes);
    }
}

/// <summary>
/// Dịch vụ tạo và xác thực QR bàn giao có chữ ký số HMAC-SHA256 và thời hạn 15 phút (CodeLab IN4211 Chương 5).
/// Định dạng payload: base64url(JSON) + "." + base64url(HMACSHA256).
/// Thứ tự kiểm tra bắt buộc: kiểm tra chữ ký trước, sau đó kiểm tra khớp đơn hàng và thời hạn hiệu lực.
/// </summary>
public sealed class SignedQrService : ISignedQrService
{
    private readonly byte[] _secretKey;

    public SignedQrService(JwtSettings settings)
    {
        var keyText = string.IsNullOrWhiteSpace(settings.QrSigningKey)
            ? settings.Key + ":QR-HMAC-2026"
            : settings.QrSigningKey;
        _secretKey = Encoding.UTF8.GetBytes(keyText);
    }

    private sealed record QrPayload(Guid OrderId, string OrderCode, string Purpose, long ExpUnix, string Nonce);

    public HandoverQrResponse GenerateOrderQr(Guid orderId, string orderCode, string purpose, int validMinutes = 15)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(validMinutes);
        var expUnix = new DateTimeOffset(expiresAt).ToUnixTimeSeconds();
        var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));

        var payloadObj = new QrPayload(orderId, orderCode, purpose, expUnix, nonce);
        var payloadJson = JsonSerializer.Serialize(payloadObj);
        var encodedPayload = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
        var signature = ComputeHmac(encodedPayload);
        var signedPayload = $"{encodedPayload}.{signature}";

        return new HandoverQrResponse(orderId, orderCode, purpose, expiresAt, signedPayload);
    }

    public VerifyQrResponse VerifyOrderQr(Guid expectedOrderId, string signedPayload)
    {
        if (string.IsNullOrWhiteSpace(signedPayload))
            throw new DomainException(400, "invalid_qr", "Mã QR không được để trống.");

        var parts = signedPayload.Trim().Split('.');
        if (parts.Length != 2)
            throw new DomainException(400, "invalid_qr_format", "Định dạng mã QR có chữ ký không hợp lệ.");

        // 1. Luôn xác thực chữ ký HMAC-SHA256 trước khi kiểm tra hết hạn (hằng thời gian)
        var expectedSig = ComputeHmac(parts[0]);
        var actualBytes = Encoding.UTF8.GetBytes(parts[1]);
        var expectedBytes = Encoding.UTF8.GetBytes(expectedSig);

        if (actualBytes.Length != expectedBytes.Length || !CryptographicOperations.FixedTimeEquals(actualBytes, expectedBytes))
            throw new DomainException(400, "qr_signature_invalid", "Chữ ký HMAC-SHA256 của mã QR không hợp lệ hoặc đã bị giả mạo.");

        QrPayload? payload;
        try
        {
            var jsonBytes = Base64UrlDecode(parts[0]);
            payload = JsonSerializer.Deserialize<QrPayload>(jsonBytes);
        }
        catch
        {
            throw new DomainException(400, "qr_payload_corrupt", "Nội dung mã QR bị lỗi.");
        }

        if (payload == null || payload.OrderId != expectedOrderId)
            throw new DomainException(400, "qr_order_mismatch", "Mã QR không khớp với đơn hàng này.");

        // 2. Kiểm tra thời hạn sau khi chữ ký đã hợp lệ (CodeLab Ch5: 400 BadRequest)
        if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > payload.ExpUnix)
            throw new DomainException(400, "qr_expired", "Mã QR bàn giao đã hết hiệu lực (quá 15 phút). Vui lòng tạo mã mới.");

        return new VerifyQrResponse(true, payload.OrderId, payload.OrderCode, payload.Purpose,
            $"Xác thực QR bàn giao thành công cho đơn {payload.OrderCode} ({payload.Purpose}).");
    }

    private string ComputeHmac(string data)
    {
        using var hmac = new HMACSHA256(_secretKey);
        return Base64UrlEncode(hmac.ComputeHash(Encoding.UTF8.GetBytes(data)));
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        padded += (padded.Length % 4) switch { 2 => "==", 3 => "=", _ => "" };
        return Convert.FromBase64String(padded);
    }
}

public sealed class OtpStore : IOtpStore
{
    private readonly ConcurrentDictionary<string, (string Code, DateTime ExpiresAt)> _codes = new();

    public string Issue(string phone)
    {
        var code = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        _codes[phone] = (code, DateTime.UtcNow.AddMinutes(10));
        return code;
    }

    public bool Consume(string phone, string code)
    {
        if (!_codes.TryGetValue(phone, out var entry)) return false;
        if (entry.ExpiresAt < DateTime.UtcNow || entry.Code != code) return false;
        _codes.TryRemove(phone, out _);
        return true;
    }
}
