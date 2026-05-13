using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace Lab6.Middlewares;

public sealed class PerformanceLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<PerformanceLoggingMiddleware> _logger;

    public PerformanceLoggingMiddleware(RequestDelegate next, ILogger<PerformanceLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        await _next(context);
        stopwatch.Stop();

        var durationMs = stopwatch.Elapsed.TotalMilliseconds;
        var path = context.Request.Path.Value ?? string.Empty;
        var method = context.Request.Method;
        var statusCode = context.Response.StatusCode;

        if (durationMs > 5000)
        {
            _logger.LogError(
                "HTTP request is too slow: {Method} {Path} returned {StatusCode} in {DurationMs} ms",
                method,
                path,
                statusCode,
                durationMs);
            return;
        }

        if (durationMs > 2000)
        {
            _logger.LogWarning(
                "HTTP request is slow: {Method} {Path} returned {StatusCode} in {DurationMs} ms",
                method,
                path,
                statusCode,
                durationMs);
        }
    }
}


