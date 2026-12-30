using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Infrastructure.Caching;
using FoodCaoLanh.Infrastructure.Persistence;
using FoodCaoLanh.Infrastructure.Persistence.Analytics;
using FoodCaoLanh.Infrastructure.Persistence.Repositories;
using FoodCaoLanh.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FoodCaoLanh.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureLayer(
        this IServiceCollection services,
        JwtSettings jwtSettings)
    {
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            var cfg = sp.GetRequiredService<IConfiguration>();
            var connectionString = cfg.GetConnectionString("Default") ?? "Data Source=foodcaolanh.db";

            if (connectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase)
                || connectionString.StartsWith("Filename=", StringComparison.OrdinalIgnoreCase))
            {
                options.UseSqlite(connectionString);
            }
            else
            {
                options.UseNpgsql(connectionString);
            }
        });

        services.AddMemoryCache();
        services.AddSingleton<ICacheService, MemoryCacheService>();

        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IAnalyticsReadRepository, DapperAnalyticsRepository>();

        services.AddSingleton(jwtSettings);
        services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<ISignedQrService, SignedQrService>();
        services.AddSingleton<IOtpStore, OtpStore>();

        return services;
    }
}
