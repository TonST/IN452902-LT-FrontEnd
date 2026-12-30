using System.Diagnostics;
using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace FoodCaoLanh.Application.Patterns;

// =========================================================================
// STRATEGY + FACTORY PATTERN cho Thanh toán (COD vs Ví nội bộ)
// =========================================================================

public interface IPaymentStrategy
{
    PaymentMethod Method { get; }
    Task ProcessPaymentAsync(Order order, IUnitOfWork uow, CancellationToken ct = default);
    Task RefundIfApplicableAsync(Order order, string reason, IUnitOfWork uow, CancellationToken ct = default);
}

public sealed class CodPaymentStrategy : IPaymentStrategy
{
    public PaymentMethod Method => PaymentMethod.COD;

    public Task ProcessPaymentAsync(Order order, IUnitOfWork uow, CancellationToken ct = default)
    {
        order.PaymentStatus = PaymentStatus.Unpaid;
        return Task.CompletedTask;
    }

    public Task RefundIfApplicableAsync(Order order, string reason, IUnitOfWork uow, CancellationToken ct = default) =>
        Task.CompletedTask;
}

public sealed class WalletPaymentStrategy : IPaymentStrategy
{
    public PaymentMethod Method => PaymentMethod.Wallet;

    public async Task ProcessPaymentAsync(Order order, IUnitOfWork uow, CancellationToken ct = default)
    {
        var wallet = await uow.Wallets.FindByIdAsync(order.CustomerId, ct)
            ?? throw new DomainException(422, "wallet_missing", "Chưa có ví nội bộ.");
        var tx = wallet.PayForOrder(order.Id, order.Code, order.Total);
        order.PaymentStatus = PaymentStatus.Paid;
        uow.WalletTransactions.Add(tx);
    }

    public async Task RefundIfApplicableAsync(Order order, string reason, IUnitOfWork uow, CancellationToken ct = default)
    {
        if (order.PaymentStatus != PaymentStatus.Paid) return;
        var wallet = await uow.Wallets.FindByIdAsync(order.CustomerId, ct);
        if (wallet == null) return;
        var tx = wallet.RefundOrder(order.Id, order.Code, order.Total, reason);
        order.PaymentStatus = PaymentStatus.Refunded;
        uow.WalletTransactions.Add(tx);
    }
}

public interface IPaymentStrategyFactory
{
    IPaymentStrategy Resolve(PaymentMethod method);
}

public sealed class PaymentStrategyFactory : IPaymentStrategyFactory
{
    private readonly IReadOnlyDictionary<PaymentMethod, IPaymentStrategy> _strategies;

    public PaymentStrategyFactory(IEnumerable<IPaymentStrategy> strategies)
    {
        _strategies = strategies.ToDictionary(s => s.Method);
    }

    public IPaymentStrategy Resolve(PaymentMethod method) =>
        _strategies.TryGetValue(method, out var strategy)
            ? strategy
            : throw new DomainException(422, "unsupported_payment", $"Phương thức thanh toán {method} chưa hỗ trợ.");
}

// =========================================================================
// OBSERVER PATTERN (Behavioral) — Sự kiện vòng đời đơn hàng
// =========================================================================

public enum OrderEventType
{
    Created,
    StatusChanged,
    DriverAccepted,
    CancelledByCustomer,
    CancelledByDriver
}

public sealed record OrderDomainEvent(
    OrderEventType EventType,
    Order Order,
    OrderStatus? PreviousStatus = null,
    string? Reason = null,
    string? DriverName = null,
    string? DriverPlate = null);

public interface IOrderStatusObserver
{
    Task HandleAsync(OrderDomainEvent evt, CancellationToken ct = default);
}

public interface IOrderEventPublisher
{
    Task PublishAsync(OrderDomainEvent evt, CancellationToken ct = default);
}

public sealed class OrderEventPublisher : IOrderEventPublisher
{
    private readonly IEnumerable<IOrderStatusObserver> _observers;

    public OrderEventPublisher(IEnumerable<IOrderStatusObserver> observers) => _observers = observers;

    public async Task PublishAsync(OrderDomainEvent evt, CancellationToken ct = default)
    {
        foreach (var observer in _observers)
            await observer.HandleAsync(evt, ct);
    }
}

public sealed class NotificationOrderObserver : IOrderStatusObserver
{
    private readonly INotificationService _ntf;
    private readonly IUnitOfWork _uow;

    public NotificationOrderObserver(INotificationService ntf, IUnitOfWork uow)
    {
        _ntf = ntf;
        _uow = uow;
    }

    public async Task HandleAsync(OrderDomainEvent evt, CancellationToken ct = default)
    {
        var o = evt.Order;
        switch (evt.EventType)
        {
            case OrderEventType.Created:
                if (o.Restaurant != null)
                    await _ntf.NotifyAsync(o.Restaurant.OwnerUserId, $"Đơn mới {o.Code}", $"Quán {o.Restaurant.Name} vừa nhận đơn trị giá {o.Total:N0}đ.", ct);
                break;

            case OrderEventType.StatusChanged:
                await _ntf.NotifyAsync(o.CustomerId, $"Đơn {o.Code} cập nhật",
                    $"Trạng thái mới: {o.Status}" + (string.IsNullOrWhiteSpace(evt.Reason) ? "" : $" ({evt.Reason})"), ct);

                if (o.Status == OrderStatus.WaitingForDriver)
                {
                    var onlineDrivers = await _uow.Drivers.ListOnlineApprovedAsync(ct);
                    foreach (var d in onlineDrivers)
                    {
                        _uow.Notifications.Add(new Notification
                        {
                            UserId = d.UserId,
                            Title = $"Đơn mới gần bạn ({o.Code})",
                            Body = $"{o.Restaurant?.Name} • Phí ship {o.ShippingFee:N0}đ ({o.DistanceKm} km)"
                        });
                    }
                    await _uow.SaveChangesAsync(ct);
                }
                break;

            case OrderEventType.DriverAccepted:
                await _ntf.NotifyAsync(o.CustomerId, $"Tài xế đã nhận đơn {o.Code}",
                    $"{evt.DriverName} ({evt.DriverPlate}) đang đến quán lấy món.", ct);
                break;

            case OrderEventType.CancelledByCustomer:
                if (o.Restaurant != null)
                    await _ntf.NotifyAsync(o.Restaurant.OwnerUserId, $"Đơn {o.Code} đã bị khách hủy", evt.Reason ?? "Khách hàng đã hủy đơn.", ct);
                break;

            case OrderEventType.CancelledByDriver:
                await _ntf.NotifyAsync(o.CustomerId, $"Đơn {o.Code} đang tìm tài xế mới",
                    "Tài xế trước đã báo bận, hệ thống đang chuyển đơn cho tài xế khác.", ct);
                break;
        }
    }
}

public sealed class StructuredLoggingOrderObserver : IOrderStatusObserver
{
    private readonly ILogger<StructuredLoggingOrderObserver> _logger;

    public StructuredLoggingOrderObserver(ILogger<StructuredLoggingOrderObserver> logger) => _logger = logger;

    public Task HandleAsync(OrderDomainEvent evt, CancellationToken ct = default)
    {
        _logger.LogInformation(
            "OrderDomainEvent {EventType} for Order {OrderCode} ({OrderId}): {PrevStatus} -> {NewStatus}. Reason={Reason}",
            evt.EventType, evt.Order.Code, evt.Order.Id, evt.PreviousStatus, evt.Order.Status, evt.Reason ?? "-");
        return Task.CompletedTask;
    }
}

// =========================================================================
// DECORATOR PATTERN (Structural) — Bọc IOrderService với Structured Logging & Timing
// =========================================================================

public sealed class LoggingOrderServiceDecorator : IOrderService
{
    private readonly IOrderService _inner;
    private readonly ILogger<LoggingOrderServiceDecorator> _logger;

    public LoggingOrderServiceDecorator(IOrderService inner, ILogger<LoggingOrderServiceDecorator> logger)
    {
        _inner = inner;
        _logger = logger;
    }

    public Task<object> QuoteAsync(Guid customerId, OrderQuoteRequest req, CancellationToken ct = default) =>
        ExecuteLoggedAsync("QuoteOrder", customerId, () => _inner.QuoteAsync(customerId, req, ct));

    public Task<object> CreateAsync(Guid customerId, CreateOrderRequest req, CancellationToken ct = default) =>
        ExecuteLoggedAsync("CreateOrder", customerId, () => _inner.CreateAsync(customerId, req, ct));

    public Task<object> GetDetailAsync(Guid actorId, UserRole role, Guid orderId, CancellationToken ct = default) =>
        _inner.GetDetailAsync(actorId, role, orderId, ct);

    public Task<List<object>> ListForCustomerAsync(Guid customerId, CancellationToken ct = default) =>
        _inner.ListForCustomerAsync(customerId, ct);

    public Task<List<object>> ListForRestaurantAsync(Guid ownerId, Guid? restaurantId, CancellationToken ct = default) =>
        _inner.ListForRestaurantAsync(ownerId, restaurantId, ct);

    public Task<object> UpdateStatusAsync(Guid actorId, UserRole role, Guid orderId, UpdateOrderStatusRequest req, CancellationToken ct = default) =>
        ExecuteLoggedAsync($"UpdateOrderStatus({req.Status})", actorId, () => _inner.UpdateStatusAsync(actorId, role, orderId, req, ct));

    public Task<object> ConfirmDeliveryAsync(Guid driverId, Guid orderId, ConfirmDeliveryRequest req, CancellationToken ct = default) =>
        ExecuteLoggedAsync("ConfirmDeliveryWith6DigitCode", driverId, () => _inner.ConfirmDeliveryAsync(driverId, orderId, req, ct));

    public Task<RegenerateDeliveryCodeResponse> RegenerateDeliveryCodeAsync(Guid customerId, Guid orderId, CancellationToken ct = default) =>
        ExecuteLoggedAsync("RegenerateDeliveryCode", customerId, () => _inner.RegenerateDeliveryCodeAsync(customerId, orderId, ct));

    public Task<object> CustomerCancelAsync(Guid customerId, Guid orderId, string? reason, CancellationToken ct = default) =>
        ExecuteLoggedAsync("CustomerCancelOrder", customerId, () => _inner.CustomerCancelAsync(customerId, orderId, reason, ct));

    public Task<object> CreateReviewAsync(Guid customerId, Guid orderId, CreateReviewRequest req, CancellationToken ct = default) =>
        ExecuteLoggedAsync("CreateOrderReview", customerId, () => _inner.CreateReviewAsync(customerId, orderId, req, ct));

    public Task<HandoverQrResponse> GenerateHandoverQrAsync(Guid actorId, UserRole role, Guid orderId, CancellationToken ct = default) =>
        ExecuteLoggedAsync("GenerateHandoverQr", actorId, () => _inner.GenerateHandoverQrAsync(actorId, role, orderId, ct));

    public Task<VerifyQrResponse> VerifyHandoverQrAsync(Guid actorId, UserRole role, Guid orderId, VerifyQrRequest req, CancellationToken ct = default) =>
        ExecuteLoggedAsync("VerifyHandoverQr", actorId, () => _inner.VerifyHandoverQrAsync(actorId, role, orderId, req, ct));

    private async Task<T> ExecuteLoggedAsync<T>(string operation, Guid actorId, Func<Task<T>> action)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var result = await action();
            sw.Stop();
            _logger.LogInformation("OrderOperation {Operation} by Actor {ActorId} succeeded in {ElapsedMs}ms",
                operation, actorId, sw.ElapsedMilliseconds);
            return result;
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogWarning("OrderOperation {Operation} by Actor {ActorId} failed after {ElapsedMs}ms: {Error}",
                operation, actorId, sw.ElapsedMilliseconds, ex.Message);
            throw;
        }
    }
}
