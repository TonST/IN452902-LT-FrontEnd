namespace FoodCaoLanh.Domain.Common;

public interface IAuditableEntity
{
    DateTime CreatedAt { get; }
}

/// <summary>
/// Lớp cơ sở trừu tượng cho các Entity có định danh Guid (OOP: Inheritance & Abstraction).
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
}
