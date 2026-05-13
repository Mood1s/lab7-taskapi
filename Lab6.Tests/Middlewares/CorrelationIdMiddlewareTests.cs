using Lab6.Middlewares;
using Microsoft.AspNetCore.Http;
using NUnit.Framework;

namespace Lab6.Tests.Middlewares;

public class CorrelationIdMiddlewareTests
{
    [Test]
    public async Task InvokeAsyncShouldGenerateCorrelationIdWhenHeaderMissing()
    {
        var context = new DefaultHttpContext();
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.That(context.Items.ContainsKey("CorrelationId"), Is.True);
        Assert.That(context.Response.Headers.ContainsKey(CorrelationIdMiddleware.CorrelationIdHeader), Is.True);

        var itemValue = context.Items["CorrelationId"]?.ToString();
        var headerValue = context.Response.Headers[CorrelationIdMiddleware.CorrelationIdHeader].ToString();

        Assert.That(itemValue, Is.Not.Null.And.Not.Empty);
        Assert.That(headerValue, Is.EqualTo(itemValue));
    }

    [Test]
    public async Task InvokeAsyncShouldReuseCorrelationIdFromHeader()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdMiddleware.CorrelationIdHeader] = "req-123";
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.That(context.Items["CorrelationId"]?.ToString(), Is.EqualTo("req-123"));
        Assert.That(context.Response.Headers[CorrelationIdMiddleware.CorrelationIdHeader].ToString(), Is.EqualTo("req-123"));
    }
}


