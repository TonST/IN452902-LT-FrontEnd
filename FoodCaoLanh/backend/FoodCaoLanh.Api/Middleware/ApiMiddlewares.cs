using System.Text.Json;
using FoodCaoLanh.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Serilog.Context;

namespace FoodCaoLanh.Api.Middleware;

/// <summary>
/// Middleware gán X-Correlation-Id cho mọi request và đẩy vào Serilog LogContext (IN4533 Bài 7).
/// </summary>
public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";
    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        var incoming = ctx.Request.Headers[HeaderName].FirstOrDefault();
        var correlationId = string.IsNullOrWhiteSpace(incoming) ? Guid.NewGuid().ToString("N") : incoming.Trim();

        ctx.Items[HeaderName] = correlationId;
        ctx.Response.OnStarting(() =>
        {
            ctx.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await _next(ctx);
        }
    }
}

/// <summary>
/// Chuẩn hoá phản hồi lỗi theo RFC 9457 ProblemDetails (application/problem+json)
/// kèm traceId và correlationId, không làm lộ chi tiết nội bộ ở HTTP 500 (CodeLab IN4211 Chương 4).
/// </summary>
public static class ProblemDetailsWriter
{
    public static Task WriteAsync(HttpContext ctx, int status, string code, string detail)
    {
        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/problem+json; charset=utf-8";

        var title = status switch
        {
            400 => "Bad Request",
            401 => "Unauthorized",
            403 => "Forbidden",
            404 => "Not Found",
            409 => "Conflict",
            410 => "Gone",
            422 => "Unprocessable Entity",
            429 => "Too Many Requests",
            _ => "Internal Server Error"
        };

        var problem = new ProblemDetails
        {
            Type = $"https://foodcaolanh.local/errors/{code}",
            Title = title,
            Status = status,
            Detail = detail,
            Instance = ctx.Request.Path
        };
        problem.Extensions["code"] = code;
        problem.Extensions["message"] = detail;
        problem.Extensions["traceId"] = ctx.TraceIdentifier;
        if (ctx.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var cid) && cid is string correlationId)
            problem.Extensions["correlationId"] = correlationId;

        return ctx.Response.WriteAsync(JsonSerializer.Serialize(problem, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }
}

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger, IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (DomainException ex)
        {
            _logger.LogWarning("DomainException {StatusCode} [{Code}] on {Path}: {Message}",
                ex.StatusCode, ex.ErrorCode, ctx.Request.Path, ex.Message);
            await ProblemDetailsWriter.WriteAsync(ctx, ex.StatusCode, ex.ErrorCode, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception on {Method} {Path}", ctx.Request.Method, ctx.Request.Path);
            // Không rò rỉ chi tiết ngoại lệ nội bộ trong môi trường Production (OWASP / CodeLab Ch4)
            var safeMessage = _env.IsDevelopment()
                ? $"Đã xảy ra lỗi hệ thống: {ex.Message}"
                : "Đã xảy ra lỗi nội bộ máy chủ. Vui lòng thử lại sau hoặc cung cấp traceId cho quản trị viên.";
            await ProblemDetailsWriter.WriteAsync(ctx, 500, "server_error", safeMessage);
        }
    }
}

/// <summary>
/// OWASP Security Headers Middleware (CodeLab IN4211 Chương 5: OWASP Top 10, HTTPS, CORS, CSRF).
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    public SecurityHeadersMiddleware(RequestDelegate next) => _next = next;

    public Task InvokeAsync(HttpContext ctx)
    {
        ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
        ctx.Response.Headers["X-Frame-Options"] = "DENY";
        ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        ctx.Response.Headers["Permissions-Policy"] = "camera=(), microphone=()";
        ctx.Response.Headers["X-XSS-Protection"] = "0";
        return _next(ctx);
    }
}
