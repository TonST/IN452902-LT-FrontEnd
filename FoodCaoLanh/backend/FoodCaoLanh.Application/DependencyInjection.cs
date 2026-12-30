using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Application.Patterns;
using FoodCaoLanh.Application.Services;
using FoodCaoLanh.Domain.Patterns;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FoodCaoLanh.Application;

/// <summary>
/// Đăng ký DI Container cho lớp Application & toàn bộ Design Patterns (Strategy, Factory, Observer, Decorator).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplicationLayer(this IServiceCollection services)
    {
        // Strategy + Factory (Discount & Shipping & Payment)
        services.AddSingleton<IDiscountStrategy, FixedDiscountStrategy>();
        services.AddSingleton<IDiscountStrategy, PercentDiscountStrategy>();
        services.AddSingleton<IDiscountStrategyFactory, DiscountStrategyFactory>();
        services.AddSingleton<IShippingFeeStrategy, TieredDistanceShippingStrategy>();

        services.AddScoped<IPaymentStrategy, CodPaymentStrategy>();
        services.AddScoped<IPaymentStrategy, WalletPaymentStrategy>();
        services.AddScoped<IPaymentStrategyFactory, PaymentStrategyFactory>();

        // Observer Pattern (Order Lifecycle Events)
        services.AddScoped<IOrderStatusObserver, NotificationOrderObserver>();
        services.AddScoped<IOrderStatusObserver, StructuredLoggingOrderObserver>();
        services.AddScoped<IOrderEventPublisher, OrderEventPublisher>();

        // Core Application Services
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IRestaurantService, RestaurantService>();
        services.AddScoped<IDriverService, DriverService>();
        services.AddScoped<IAdminService, AdminService>();

        // Decorator Pattern: Bọc OrderService bằng LoggingOrderServiceDecorator
        services.AddScoped<OrderService>();
        services.AddScoped<IOrderService>(sp => new LoggingOrderServiceDecorator(
            sp.GetRequiredService<OrderService>(),
            sp.GetRequiredService<ILogger<LoggingOrderServiceDecorator>>()));

        return services;
    }
}
