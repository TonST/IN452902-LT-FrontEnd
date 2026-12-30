using FoodCaoLanh.Domain.Common;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Domain.Exceptions;
using FoodCaoLanh.Domain.ValueObjects;

namespace FoodCaoLanh.Domain.Entities;

public class User : BaseEntity, IAuditableEntity
{
    public string Phone { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public AccountStatus Status { get; set; } = AccountStatus.Active;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Customer? Customer { get; set; }
    public Driver? Driver { get; set; }
    public Wallet? Wallet { get; set; }
    public List<Restaurant> Restaurants { get; set; } = new();
    public List<RefreshToken> RefreshTokens { get; set; } = new();

    public void EnsureCanLogin()
    {
        if (Status == AccountStatus.Pending)
            throw new DomainException(403, "pending_approval", "Tài khoản đang chờ Quản trị viên phê duyệt, chưa thể sử dụng chức năng nghiệp vụ.");
        if (Status == AccountStatus.Locked)
            throw new DomainException(403, "account_locked", "Tài khoản đã bị Quản trị viên khóa.");
        if (Status == AccountStatus.Rejected)
            throw new DomainException(403, "account_rejected", "Hồ sơ đăng ký của bạn đã bị từ chối.");
    }

    public void ChangeStatus(AccountStatus newStatus)
    {
        if (Role == UserRole.Admin)
            throw new DomainException(403, "cannot_lock_admin", "Không thể khóa tài khoản Admin.");
        Status = newStatus;
    }

    public string ResolveDisplayName() =>
        Customer?.FullName
        ?? Driver?.FullName
        ?? Restaurants.FirstOrDefault()?.Name
        ?? (Role == UserRole.Admin ? "Quản trị viên FoodCaoLanh" : Phone);
}

public class Customer
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Avatar { get; set; }

    public User User { get; set; } = null!;
    public List<CustomerAddress> Addresses { get; set; } = new();
}

public class CustomerAddress : BaseEntity
{
    public Guid CustomerId { get; set; }
    public string Label { get; set; } = "Nhà riêng";
    public string AddressText { get; set; } = string.Empty;
    public double Lat { get; set; }
    public double Lng { get; set; }
    public bool IsDefault { get; set; }

    public Customer Customer { get; set; } = null!;

    public GeoCoordinate ToCoordinate() => new(Lat, Lng);
}

public class Driver
{
    public const int MaxConcurrentOrders = 2;

    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string VehicleType { get; set; } = "Xe máy";
    public string PlateNumber { get; set; } = string.Empty;
    public ApprovalStatus ApprovalStatus { get; set; } = ApprovalStatus.Pending;
    public bool IsOnline { get; set; }
    public double CurrentLat { get; set; } = 10.4590;
    public double CurrentLng { get; set; } = 105.6320;

    public User User { get; set; } = null!;

    public GeoCoordinate GetCoordinate() => new(CurrentLat, CurrentLng);

    public void SetAvailability(bool isOnline) => IsOnline = isOnline;

    public void UpdateLocation(GeoCoordinate coord)
    {
        CurrentLat = coord.Lat;
        CurrentLng = coord.Lng;
    }

    /// <summary>
    /// QT02 (ĐT18 - FoodHub): Shipper chỉ được nhận đơn khi đã duyệt, đang Online và giữ dưới 2 đơn cùng lúc.
    /// </summary>
    public void EnsureCanAcceptOrder(int currentActiveOrderCount)
    {
        if (ApprovalStatus != ApprovalStatus.Approved)
            throw new DomainException(403, "driver_not_approved", "Hồ sơ tài xế chưa được Quản trị viên phê duyệt.");
        if (!IsOnline)
            throw new DomainException(422, "driver_offline", "Bạn cần bật trạng thái 'Sẵn sàng hoạt động' trước khi nhận đơn.");
        if (currentActiveOrderCount >= MaxConcurrentOrders)
            throw new DomainException(409, "max_concurrent_orders_reached",
                $"Shipper chỉ được nhận tối đa {MaxConcurrentOrders} đơn hàng cùng lúc (QT02). Vui lòng hoàn tất đơn hiện có trước khi nhận thêm.");
    }

    public void DecideApproval(bool approved)
    {
        ApprovalStatus = approved ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
        if (User != null)
            User.Status = approved ? AccountStatus.Active : AccountStatus.Rejected;
    }
}

/// <summary>
/// Lưu danh sách JWT JTI đã đăng xuất để vô hiệu hóa Access Token cũ (AUTH-04).
/// </summary>
public class RevokedToken
{
    public string Jti { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
}

/// <summary>
/// Refresh Token với cơ chế Rotation (Chủ đề 9: JWT access và refresh token).
/// Chỉ lưu SHA-256 hash của refresh token trong CSDL (OWASP).
/// </summary>
public class RefreshToken : BaseEntity, IAuditableEntity
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAtUtc { get; set; }
    public string? ReplacedByTokenHash { get; set; }

    public User User { get; set; } = null!;

    public bool IsExpired(DateTime? utcNow = null) => (utcNow ?? DateTime.UtcNow) >= ExpiresAtUtc;
    public bool IsRevoked => RevokedAtUtc.HasValue;
    public bool IsActive(DateTime? utcNow = null) => !IsRevoked && !IsExpired(utcNow);

    public void Revoke(string? replacedByHash = null)
    {
        RevokedAtUtc = DateTime.UtcNow;
        ReplacedByTokenHash = replacedByHash;
    }
}
