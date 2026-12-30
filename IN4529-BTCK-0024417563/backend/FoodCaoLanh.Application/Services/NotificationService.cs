using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Domain.Entities;

namespace FoodCaoLanh.Application.Services;

public sealed class NotificationService : INotificationService
{
    private readonly IUnitOfWork _uow;
    public NotificationService(IUnitOfWork uow) => _uow = uow;

    public async Task NotifyAsync(Guid userId, string title, string body, CancellationToken ct = default)
    {
        _uow.Notifications.Add(new Notification { UserId = userId, Title = title, Body = body });
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<object> ListAsync(Guid userId, CancellationToken ct = default)
    {
        var items = (await _uow.Notifications.ListAsync(n => n.UserId == userId, ct))
            .OrderByDescending(n => n.CreatedAt)
            .Take(30)
            .ToList();
        return new { unreadCount = items.Count(x => !x.IsRead), items };
    }

    public Task MarkAllReadAsync(Guid userId, CancellationToken ct = default) =>
        _uow.MarkAllNotificationsReadAsync(userId, ct);
}
