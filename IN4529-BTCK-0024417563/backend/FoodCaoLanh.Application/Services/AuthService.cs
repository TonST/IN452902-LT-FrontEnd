using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Domain.Exceptions;
using FoodCaoLanh.Domain.ValueObjects;

namespace FoodCaoLanh.Application.Services;

/// <summary>
/// Quản lý xác thực, Argon2id, JWT Access Token + Refresh Token Rotation & Revocation (Chủ đề 9).
/// </summary>
public sealed class AuthService : IAuthService
{
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _jwt;
    private readonly IOtpStore _otp;

    public AuthService(IUnitOfWork uow, IPasswordHasher hasher, IJwtTokenService jwt, IOtpStore otp)
    {
        _uow = uow;
        _hasher = hasher;
        _jwt = jwt;
        _otp = otp;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest req, CancellationToken ct = default)
    {
        var phone = new PhoneNumber(req.Phone).Value;
        PasswordPolicy.EnsureStrong(req.Password);
        if (string.IsNullOrWhiteSpace(req.FullName))
            throw new DomainException(422, "invalid_name", "Họ tên không được để trống.");
        if (req.Role == UserRole.Admin)
            throw new DomainException(403, "forbidden_role", "Không thể tự đăng ký tài khoản Quản trị viên.");

        if (await _uow.Users.AnyAsync(u => u.Phone == phone, ct))
            throw new DomainException(409, "phone_exists", "Số điện thoại này đã được đăng ký.");

        var status = req.Role == UserRole.Customer ? AccountStatus.Active : AccountStatus.Pending;
        var user = new User
        {
            Phone = phone,
            PasswordHash = _hasher.Hash(req.Password),
            Role = req.Role,
            Status = status
        };
        _uow.Users.Add(user);

        if (req.Role == UserRole.Customer)
        {
            _uow.Customers.Add(new Customer { UserId = user.Id, FullName = req.FullName.Trim() });
            _uow.Wallets.Add(new Wallet { UserId = user.Id, Balance = 200000 });
            _uow.CustomerAddresses.Add(new CustomerAddress
            {
                CustomerId = user.Id,
                Label = "Mặc định",
                AddressText = "Phường 1, TP. Cao Lãnh, Đồng Tháp",
                Lat = 10.4550,
                Lng = 105.6320,
                IsDefault = true
            });
        }
        else if (req.Role == UserRole.Driver)
        {
            if (string.IsNullOrWhiteSpace(req.PlateNumber))
                throw new DomainException(422, "missing_plate", "Tài xế phải nhập biển số xe.");
            _uow.Drivers.Add(new Driver
            {
                UserId = user.Id,
                FullName = req.FullName.Trim(),
                VehicleType = string.IsNullOrWhiteSpace(req.VehicleType) ? "Xe máy" : req.VehicleType.Trim(),
                PlateNumber = req.PlateNumber.Trim().ToUpperInvariant(),
                ApprovalStatus = ApprovalStatus.Pending,
                IsOnline = false
            });
        }
        else if (req.Role == UserRole.Restaurant)
        {
            var rName = string.IsNullOrWhiteSpace(req.RestaurantName) ? $"Quán {req.FullName.Trim()}" : req.RestaurantName.Trim();
            var rAddr = string.IsNullOrWhiteSpace(req.RestaurantAddress) ? "TP. Cao Lãnh, Đồng Tháp" : req.RestaurantAddress.Trim();
            var rest = new Restaurant
            {
                OwnerUserId = user.Id,
                Name = rName,
                Description = "Quán ăn địa phương tại Cao Lãnh",
                Address = rAddr,
                Lat = 10.4560,
                Lng = 105.6330,
                CoverImage = "https://images.unsplash.com/photo-1504674900247-0877df9cc836?w=600&q=80",
                ApprovalStatus = ApprovalStatus.Pending,
                IsAccepting = false
            };
            _uow.Restaurants.Add(rest);
            _uow.Restaurants.AddCategory(new MenuCategory { RestaurantId = rest.Id, Name = "Món chính" });
        }

        if (status != AccountStatus.Active)
        {
            await _uow.SaveChangesAsync(ct);
            return new AuthResponse(user.Id, user.Phone, req.FullName.Trim(), user.Role, user.Status, null, null,
                "Đăng ký thành công! Tài khoản đang ở trạng thái chờ Quản trị viên phê duyệt (AUTH-03).");
        }

        var (accessToken, _, accessExp) = _jwt.GenerateAccessToken(user);
        var (rawRefresh, refreshHash, refreshExp) = _jwt.GenerateRefreshToken();
        _uow.Users.AddRefreshToken(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            ExpiresAtUtc = refreshExp
        });
        await _uow.SaveChangesAsync(ct);

        return new AuthResponse(user.Id, user.Phone, req.FullName.Trim(), user.Role, user.Status,
            accessToken, accessExp, "Đăng ký thành công.", rawRefresh, refreshExp);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest req, CancellationToken ct = default)
    {
        var phone = req.Phone.Trim();
        var user = await _uow.Users.GetWithProfilesByPhoneAsync(phone, ct);

        if (user == null || !_hasher.Verify(req.Password, user.PasswordHash))
            throw new DomainException(401, "invalid_credentials", "Sai số điện thoại hoặc mật khẩu.");

        user.EnsureCanLogin();

        var fullName = user.ResolveDisplayName();
        var (accessToken, _, accessExp) = _jwt.GenerateAccessToken(user);
        var (rawRefresh, refreshHash, refreshExp) = _jwt.GenerateRefreshToken();

        _uow.Users.AddRefreshToken(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            ExpiresAtUtc = refreshExp
        });
        await _uow.SaveChangesAsync(ct);

        return new AuthResponse(user.Id, user.Phone, fullName, user.Role, user.Status,
            accessToken, accessExp, "Đăng nhập thành công.", rawRefresh, refreshExp);
    }

    /// <summary>
    /// Refresh Token Rotation: xác thực refresh token cũ, thu hồi nó và cấp cặp Access + Refresh Token mới.
    /// Nếu phát hiện refresh token đã bị thu hồi (replay attack) -> thu hồi toàn bộ phiên của user.
    /// </summary>
    public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest req, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.RefreshToken))
            throw new DomainException(401, "invalid_refresh_token", "Refresh token không hợp lệ.");

        var hash = _jwt.HashRefreshToken(req.RefreshToken.Trim());
        var stored = await _uow.Users.GetRefreshTokenByHashAsync(hash, ct);

        if (stored == null)
            throw new DomainException(401, "invalid_refresh_token", "Refresh token không tồn tại.");

        if (stored.IsRevoked)
        {
            // Reuse detection (OWASP): revoke all tokens of this user
            await _uow.Users.RevokeAllActiveRefreshTokensAsync(stored.UserId, ct);
            await _uow.SaveChangesAsync(ct);
            throw new DomainException(401, "refresh_token_reused", "Phát hiện refresh token đã bị thu hồi. Toàn bộ phiên đã bị đăng xuất để bảo mật.");
        }

        if (stored.IsExpired())
            throw new DomainException(401, "refresh_token_expired", "Refresh token đã hết hạn. Vui lòng đăng nhập lại.");

        var user = await _uow.Users.GetWithProfilesByPhoneAsync(stored.User.Phone, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy người dùng.");
        user.EnsureCanLogin();

        var (newAccess, _, accessExp) = _jwt.GenerateAccessToken(user);
        var (newRawRefresh, newRefreshHash, refreshExp) = _jwt.GenerateRefreshToken();

        stored.Revoke(newRefreshHash);
        _uow.Users.AddRefreshToken(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = newRefreshHash,
            ExpiresAtUtc = refreshExp
        });
        await _uow.SaveChangesAsync(ct);

        return new AuthResponse(user.Id, user.Phone, user.ResolveDisplayName(), user.Role, user.Status,
            newAccess, accessExp, "Làm mới phiên đăng nhập thành công.", newRawRefresh, refreshExp);
    }

    public async Task LogoutAsync(string jti, DateTime exp, string? refreshToken = null, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(jti) && !await _uow.Users.IsAccessTokenRevokedAsync(jti, ct))
        {
            _uow.Users.AddRevokedToken(new RevokedToken { Jti = jti, ExpiresAtUtc = exp });
        }

        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            var hash = _jwt.HashRefreshToken(refreshToken.Trim());
            var stored = await _uow.Users.GetRefreshTokenByHashAsync(hash, ct);
            if (stored != null && !stored.IsRevoked)
                stored.Revoke();
        }

        await _uow.SaveChangesAsync(ct);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest req, CancellationToken ct = default)
    {
        var user = await _uow.Users.FindByIdAsync(userId, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy người dùng.");
        if (!_hasher.Verify(req.OldPassword, user.PasswordHash))
            throw new DomainException(400, "wrong_password", "Mật khẩu hiện tại không đúng.");
        PasswordPolicy.EnsureStrong(req.NewPassword);
        user.PasswordHash = _hasher.Hash(req.NewPassword);
        await _uow.Users.RevokeAllActiveRefreshTokensAsync(userId, ct);
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<string> RequestOtpAsync(ForgotPasswordRequest req, CancellationToken ct = default)
    {
        var phone = req.Phone.Trim();
        if (!await _uow.Users.AnyAsync(u => u.Phone == phone, ct))
            throw new DomainException(404, "not_found", "Số điện thoại chưa được đăng ký.");
        return _otp.Issue(phone);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest req, CancellationToken ct = default)
    {
        var phone = req.Phone.Trim();
        if (!_otp.Consume(phone, req.OtpCode.Trim()))
            throw new DomainException(400, "invalid_otp", "Mã OTP không đúng hoặc đã hết hạn.");
        PasswordPolicy.EnsureStrong(req.NewPassword);
        var user = await _uow.Users.GetWithProfilesByPhoneAsync(phone, ct)
            ?? throw new DomainException(404, "not_found", "Không tìm thấy người dùng.");
        user.PasswordHash = _hasher.Hash(req.NewPassword);
        await _uow.Users.RevokeAllActiveRefreshTokensAsync(user.Id, ct);
        await _uow.SaveChangesAsync(ct);
    }
}
