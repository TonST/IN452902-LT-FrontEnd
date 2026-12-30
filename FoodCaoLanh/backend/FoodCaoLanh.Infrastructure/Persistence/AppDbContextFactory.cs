using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FoodCaoLanh.Infrastructure.Persistence;

/// <summary>
/// Design-time factory cho lệnh `dotnet ef migrations add` (Chủ đề 8: Migration và seeding).
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connStr = Environment.GetEnvironmentVariable("FOODCAOLANH_MIGRATION_CONN")
            ?? "Data Source=foodcaolanh.db";

        var builder = new DbContextOptionsBuilder<AppDbContext>();
        if (connStr.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase))
            builder.UseSqlite(connStr);
        else
            builder.UseNpgsql(connStr);

        return new AppDbContext(builder.Options);
    }
}
