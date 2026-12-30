using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using FoodCaoLanh.Api.Middleware;
using FoodCaoLanh.Application;
using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Infrastructure;
using FoodCaoLanh.Infrastructure.Persistence;
using FoodCaoLanh.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// IN4211 Chương 4 (tự đọc) + IN4533 Bài 7: Structured Logging với Serilog & CorrelationId
builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] [{CorrelationId}] {Message:lj} {Properties:j}{NewLine}{Exception}"));

// Chương 3 & 4: Controller-based REST API + RFC 9457 ProblemDetails + Validation
builder.Services.AddProblemDetails();
builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    })
    .ConfigureApiBehaviorOptions(o =>
    {
        o.InvalidModelStateResponseFactory = ctx =>
        {
            var problem = new ValidationProblemDetails(ctx.ModelState)
            {
                Type = "https://foodcaolanh.local/errors/validation_error",
                Title = "Validation Failed",
                Status = StatusCodes.Status400BadRequest,
                Detail = "Dữ liệu đầu vào không hợp lệ.",
                Instance = ctx.HttpContext.Request.Path
            };
            problem.Extensions["code"] = "validation_error";
            problem.Extensions["message"] = problem.Detail;
            problem.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
            return new ObjectResult(problem)
            {
                StatusCode = StatusCodes.Status400BadRequest,
                ContentTypes = { "application/problem+json" }
            };
        };
    });

// Chương 3: Clean Architecture 4 lớp DI Registration
var jwtSettings = new JwtSettings
{
    Key = builder.Configuration["Jwt:Key"] ?? "FoodCaoLanh_Dev_Super_Secret_Key_2026_Min32Chars!",
    Issuer = builder.Configuration["Jwt:Issuer"] ?? "FoodCaoLanh",
    Audience = builder.Configuration["Jwt:Audience"] ?? "FoodCaoLanh.Clients",
    AccessTokenMinutes = int.TryParse(builder.Configuration["Jwt:AccessTokenMinutes"], out var m) ? m : 60,
    RefreshTokenDays = int.TryParse(builder.Configuration["Jwt:RefreshTokenDays"], out var d) ? d : 7,
    QrSigningKey = builder.Configuration["Jwt:QrSigningKey"] ?? "FoodCaoLanh_QR_HMAC_Secret_Key_2026_Min32Chars!"
};

builder.Services.AddInfrastructureLayer(jwtSettings);
builder.Services.AddApplicationLayer();

// Chương 5: JWT Authentication (MapInboundClaims = false, ClockSkew = Zero) + Token Revocation Check
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ClockSkew = TimeSpan.Zero,
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = "role"
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async ctx =>
            {
                var jti = ctx.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                if (!string.IsNullOrWhiteSpace(jti))
                {
                    var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                    if (await db.RevokedTokens.AnyAsync(r => r.Jti == jti))
                        ctx.Fail("Token đã đăng xuất.");
                }
            },
            OnChallenge = ctx =>
            {
                ctx.HandleResponse();
                return ProblemDetailsWriter.WriteAsync(ctx.HttpContext, 401, "unauthorized", "Vui lòng đăng nhập để tiếp tục.");
            },
            OnForbidden = ctx =>
                ProblemDetailsWriter.WriteAsync(ctx.HttpContext, 403, "forbidden", "Bạn không có quyền truy cập chức năng này.")
        };
    });

// Chương 5: Named Policies theo Role & Claim (CanIssueQr)
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("CustomerOnly", p => p.RequireRole(nameof(UserRole.Customer)))
    .AddPolicy("RestaurantOnly", p => p.RequireRole(nameof(UserRole.Restaurant)))
    .AddPolicy("DriverOnly", p => p.RequireRole(nameof(UserRole.Driver)))
    .AddPolicy("AdminOnly", p => p.RequireRole(nameof(UserRole.Admin)))
    .AddPolicy("CanIssueQr", p => p.RequireClaim("permission", "qr.issue"));

// Chương 5: Rate Limiting chống Brute-force Auth (OWASP Top 10)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("auth", limiter =>
    {
        limiter.PermitLimit = 100;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
});

// Chương 5: Named CORS Policy cấu hình chặt chẽ từ appsettings
const string corsPolicyName = "FoodCaoLanhWeb";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5173", "http://127.0.0.1:5173", "http://localhost:4173"];
builder.Services.AddCors(o => o.AddPolicy(corsPolicyName, p =>
    p.WithOrigins(allowedOrigins)
     .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
     .WithHeaders("Authorization", "Content-Type", CorrelationIdMiddleware.HeaderName)
     .WithExposedHeaders(CorrelationIdMiddleware.HeaderName, "Location")
     .AllowCredentials()));

// Chương 3: Swagger / OpenAPI + JWT Bearer
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "FoodCaoLanh API — ĐT18 FoodHub (.NET 10 Clean Architecture)",
        Version = "v2.1",
        Description = "Hệ thống Đặt & Giao Đồ Ăn TP. Cao Lãnh (ĐT18 - IN4211 ĐH Đồng Tháp): Clean Architecture 4 lớp, QT01 (1 quán/đơn), QT02 (shipper tối đa 2 đơn), QT03 (mã 6 số xác nhận nhận hàng), Argon2id 64MB/3/2, JWT Rotation, QR ký số HMAC-SHA256, Dapper Analytics & Cache-Aside."
    });
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath)) options.IncludeXmlComments(xmlPath);

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Dán JWT Access Token (không cần chữ Bearer)."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// Chương 4: EF Core Migration & Seeding tự động (tương thích cả SQLite & PostgreSQL 16)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var pendingMigrations = db.Database.GetMigrations().Any();
    if (pendingMigrations && db.Database.IsSqlite())
        await db.Database.MigrateAsync();
    else
        await db.Database.EnsureCreatedAsync();

    await DbSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>());
}

app.UseCors(corsPolicyName);
app.UseRateLimiter();

// Tương thích Swagger UI với Microsoft.OpenApi 1.6.x (chuẩn hóa 3.0.4 -> 3.0.1 để Swagger UI hiển thị đầy đủ)
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.Equals("/swagger/v1/swagger.json", StringComparison.OrdinalIgnoreCase))
    {
        var originalBody = ctx.Response.Body;
        await using var buffer = new MemoryStream();
        ctx.Response.Body = buffer;
        await next();
        buffer.Position = 0;
        var json = await new StreamReader(buffer).ReadToEndAsync();
        json = json.Replace("\"openapi\": \"3.0.4\"", "\"openapi\": \"3.0.1\"", StringComparison.Ordinal);
        var bytes = Encoding.UTF8.GetBytes(json);
        ctx.Response.Body = originalBody;
        ctx.Response.ContentLength = bytes.Length;
        await originalBody.WriteAsync(bytes);
        return;
    }
    await next();
});

app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.Run();

public partial class Program;
