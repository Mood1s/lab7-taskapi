using Microsoft.AspNetCore.Http;
using Serilog.Context;
using System.Security.Claims;

namespace Lab6.Middlewares;

public sealed class CorrelationIdMiddleware
{
    public const string CorrelationIdHeader = "X-Correlation-ID";
    private const string CorrelationIdItemKey = "CorrelationId";
    private const string UserIdItemKey = "UserId";
    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers.TryGetValue(CorrelationIdHeader, out var existing)
            && !string.IsNullOrWhiteSpace(existing.ToString())
            ? existing.ToString()
            : Guid.NewGuid().ToString("N");

        context.Items[CorrelationIdItemKey] = correlationId;
        context.Response.Headers[CorrelationIdHeader] = correlationId;

        var userId = ResolveUserId(context);
        context.Items[UserIdItemKey] = userId;
        var requestPath = context.Request.Path.HasValue ? context.Request.Path.Value : string.Empty;
        var requestMethod = context.Request.Method;
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userAgent = context.Request.Headers.UserAgent.ToString();

        using (LogContext.PushProperty("CorrelationId", correlationId))
        using (LogContext.PushProperty("RequestPath", requestPath ?? string.Empty))
        using (LogContext.PushProperty("RequestMethod", requestMethod))
        using (LogContext.PushProperty("IPAddress", ipAddress))
        using (LogContext.PushProperty("UserAgent", userAgent))
        using (LogContext.PushProperty("UserId", userId))
        {
            await _next(context);
        }
    }

    private static string ResolveUserId(HttpContext context)
    {
        var user = context.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            return "anonymous";
        }

        return user.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? user.FindFirstValue("sub")
               ?? user.Identity?.Name
               ?? "authenticated";
    }
}


