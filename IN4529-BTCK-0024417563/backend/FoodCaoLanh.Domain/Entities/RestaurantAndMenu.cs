using FoodCaoLanh.Domain.Common;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Domain.Exceptions;
using FoodCaoLanh.Domain.ValueObjects;

namespace FoodCaoLanh.Domain.Entities;

public class Restaurant : BaseEntity, IAuditableEntity
{
    public Guid OwnerUserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public double Lat { get; set; }
    public double Lng { get; set; }
    public string CoverImage { get; set; } = string.Empty;
    public string OpenTime { get; set; } = "07:00";
    public string CloseTime { get; set; } = "21:30";
    public bool IsAccepting { get; set; } = true;
    public ApprovalStatus ApprovalStatus { get; set; } = ApprovalStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User OwnerUser { get; set; } = null!;
    public List<MenuCategory> Categories { get; set; } = new();
    public List<MenuItem> MenuItems { get; set; } = new();

    public GeoCoordinate GetCoordinate() => new(Lat, Lng);

    public void EnsureAcceptingOrders()
    {
        if (ApprovalStatus != ApprovalStatus.Approved)
            throw new DomainException(404, "restaurant_not_found", "Quán ăn không tồn tại hoặc chưa được duyệt.");
        if (!IsAccepting)
            throw new DomainException(422, "restaurant_closed", "Quán hiện tạm ngưng nhận đơn.");
    }

    public void DecideApproval(bool approved)
    {
        ApprovalStatus = approved ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
        IsAccepting = approved;
        if (OwnerUser != null)
            OwnerUser.Status = approved ? AccountStatus.Active : AccountStatus.Rejected;
    }
}

public class MenuCategory : BaseEntity
{
    public Guid RestaurantId { get; set; }
    public string Name { get; set; } = string.Empty;

    public Restaurant Restaurant { get; set; } = null!;
    public List<MenuItem> Items { get; set; } = new();
}

public class MenuItem : BaseEntity
{
    public Guid RestaurantId { get; set; }
    public Guid CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Image { get; set; } = string.Empty;
    public bool IsAvailable { get; set; } = true;

    public Restaurant Restaurant { get; set; } = null!;
    public MenuCategory Category { get; set; } = null!;

    public void UpdateDetails(string name, string? description, decimal price, string? image, Guid categoryId, bool isAvailable)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException(422, "invalid_name", "Tên món không được trống.");
        if (price <= 0)
            throw new DomainException(422, "invalid_price", "Giá món phải lớn hơn 0.");

        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
        Price = price;
        if (!string.IsNullOrWhiteSpace(image)) Image = image.Trim();
        if (categoryId != Guid.Empty) CategoryId = categoryId;
        IsAvailable = isAvailable;
    }
}
