using Castle.DynamicProxy;
using Lab6.Attributes;
using Lab6.Interceptors;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System.ComponentModel.DataAnnotations;

namespace Lab6.Tests.Interceptors;

public class InterceptorsIntegrationTests
{
    [Test]
    public void ValidationInterceptorShouldThrowAndNotCallTargetWhenPayloadInvalid()
    {
        var methodLogger = new Mock<ILogger<MethodLoggingInterceptor>>();
        var performanceLogger = new Mock<ILogger<PerformanceInterceptor>>();
        var validationLogger = new Mock<ILogger<ValidationInterceptor>>();
        var target = new TestAspectService();
        var proxy = CreateProxy(target, methodLogger.Object, performanceLogger.Object, validationLogger.Object);

        Assert.ThrowsAsync<ValidationException>(async () =>
            await proxy.DecoratedAsync(new TestPayload { Name = string.Empty }));

        Assert.That(target.DecoratedCallCount, Is.EqualTo(0));
        Assert.That(validationLogger.Invocations.Any(i =>
            i.Method.Name == "Log"
            && i.Arguments.Count >= 1
            && i.Arguments[0] is LogLevel level
            && level == LogLevel.Warning), Is.True);
    }

    [Test]
    public async Task DecoratedMethodShouldBeLoggedAndMeasured()
    {
        var methodLogger = new Mock<ILogger<MethodLoggingInterceptor>>();
        var performanceLogger = new Mock<ILogger<PerformanceInterceptor>>();
        var validationLogger = new Mock<ILogger<ValidationInterceptor>>();
        var target = new TestAspectService();
        var proxy = CreateProxy(target, methodLogger.Object, performanceLogger.Object, validationLogger.Object);

        var result = await proxy.DecoratedAsync(new TestPayload { Name = "valid" });

        Assert.That(result, Is.EqualTo("VALID"));
        Assert.That(target.DecoratedCallCount, Is.EqualTo(1));

        var hasMethodLogs = methodLogger.Invocations.Any(i =>
            i.Method.Name == "Log"
            && i.Arguments.Count >= 1
            && i.Arguments[0] is LogLevel level
            && level == LogLevel.Information);

        var hasPerformanceWarningOrError = performanceLogger.Invocations.Any(i =>
            i.Method.Name == "Log"
            && i.Arguments.Count >= 1
            && i.Arguments[0] is LogLevel level
            && level >= LogLevel.Warning);

        Assert.That(hasMethodLogs, Is.True);
        Assert.That(hasPerformanceWarningOrError, Is.True);
    }

    [Test]
    public async Task NoInterceptMethodShouldSkipAllInterceptors()
    {
        var methodLogger = new Mock<ILogger<MethodLoggingInterceptor>>();
        var performanceLogger = new Mock<ILogger<PerformanceInterceptor>>();
        var validationLogger = new Mock<ILogger<ValidationInterceptor>>();
        var target = new TestAspectService();
        var proxy = CreateProxy(target, methodLogger.Object, performanceLogger.Object, validationLogger.Object);

        var result = await proxy.BypassAsync(new TestPayload { Name = "safe" });

        Assert.That(result, Is.EqualTo("safe"));
        Assert.That(target.BypassCallCount, Is.EqualTo(1));
        Assert.That(methodLogger.Invocations, Has.Count.EqualTo(0));
        Assert.That(performanceLogger.Invocations, Has.Count.EqualTo(0));
        Assert.That(validationLogger.Invocations, Has.Count.EqualTo(0));
    }

    private static ITestAspectService CreateProxy(
        TestAspectService target,
        ILogger<MethodLoggingInterceptor> methodLogger,
        ILogger<PerformanceInterceptor> performanceLogger,
        ILogger<ValidationInterceptor> validationLogger)
    {
        var generator = new ProxyGenerator();
        var interceptors = new IInterceptor[]
        {
            new ValidationInterceptor(validationLogger),
            new PerformanceInterceptor(performanceLogger),
            new MethodLoggingInterceptor(methodLogger)
        };

        return generator.CreateInterfaceProxyWithTarget<ITestAspectService>(target, interceptors);
    }

    public interface ITestAspectService
    {
        Task<string> DecoratedAsync(TestPayload payload);
        Task<string> BypassAsync(TestPayload payload);
    }

    [LogMethod(Level = LogLevel.Information)]
    [MeasureTime(WarningThresholdMs = 1, ErrorThresholdMs = 200)]
    private sealed class TestAspectService : ITestAspectService
    {
        public int DecoratedCallCount { get; private set; }

        public int BypassCallCount { get; private set; }

        public async Task<string> DecoratedAsync(TestPayload payload)
        {
            DecoratedCallCount++;
            await Task.Delay(20);
            return payload.Name.ToUpperInvariant();
        }

        [NoIntercept]
        public async Task<string> BypassAsync(TestPayload payload)
        {
            BypassCallCount++;
            await Task.Delay(1);
            return payload.Name;
        }
    }

    public class TestPayload
    {
        [Required]
        [StringLength(10, MinimumLength = 3)]
        public string Name { get; set; } = string.Empty;
    }
}

