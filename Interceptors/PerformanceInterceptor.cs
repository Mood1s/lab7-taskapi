using Castle.DynamicProxy;
using Lab6.Attributes;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Reflection;

namespace Lab6.Interceptors;

public sealed class PerformanceInterceptor : IInterceptor
{
    private readonly ILogger<PerformanceInterceptor> _logger;

    public PerformanceInterceptor(ILogger<PerformanceInterceptor> logger)
    {
        _logger = logger;
    }

    public void Intercept(IInvocation invocation)
    {
        var method = invocation.MethodInvocationTarget ?? invocation.Method;
        var targetType = invocation.InvocationTarget?.GetType()
            ?? invocation.TargetType
            ?? method.DeclaringType
            ?? typeof(object);

        if (ShouldSkip(method, targetType))
        {
            invocation.Proceed();
            return;
        }

        var measureAttribute = method.GetCustomAttribute<MeasureTimeAttribute>()
            ?? targetType.GetCustomAttribute<MeasureTimeAttribute>();

        if (measureAttribute is null)
        {
            invocation.Proceed();
            return;
        }

        var className = targetType.Name;
        var methodName = method.Name;
        var returnType = invocation.Method.ReturnType;
        var stopwatch = Stopwatch.StartNew();

        invocation.Proceed();

        if (returnType == typeof(Task))
        {
            if (invocation.ReturnValue is not Task task)
            {
                throw new InvalidOperationException($"Expected Task return value for method {className}.{methodName}.");
            }

            invocation.ReturnValue = MeasureTaskAsync(task, className, methodName, measureAttribute, stopwatch);
            return;
        }

        if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>))
        {
            var resultType = returnType.GetGenericArguments()[0];
            var handleMethod = GetType()
                .GetMethod(nameof(MeasureTaskWithResultAsync), BindingFlags.NonPublic | BindingFlags.Instance)!
                .MakeGenericMethod(resultType);

            invocation.ReturnValue = handleMethod.Invoke(this, [invocation.ReturnValue, className, methodName, measureAttribute, stopwatch])!;
            return;
        }

        stopwatch.Stop();
        LogPerformance(stopwatch.ElapsedMilliseconds, className, methodName, measureAttribute);
    }

    private async Task MeasureTaskAsync(Task task, string className, string methodName, MeasureTimeAttribute attribute, Stopwatch stopwatch)
    {
        try
        {
            await task;
        }
        finally
        {
            stopwatch.Stop();
            LogPerformance(stopwatch.ElapsedMilliseconds, className, methodName, attribute);
        }
    }

    private async Task<T> MeasureTaskWithResultAsync<T>(Task<T> task, string className, string methodName, MeasureTimeAttribute attribute, Stopwatch stopwatch)
    {
        try
        {
            return await task;
        }
        finally
        {
            stopwatch.Stop();
            LogPerformance(stopwatch.ElapsedMilliseconds, className, methodName, attribute);
        }
    }

    private void LogPerformance(long elapsedMs, string className, string methodName, MeasureTimeAttribute attribute)
    {
        if (elapsedMs >= attribute.ErrorThresholdMs)
        {
            _logger.LogError(
                "Method {ClassName}.{MethodName} is too slow: {ElapsedMs} ms (error threshold: {ErrorThresholdMs} ms)",
                className,
                methodName,
                elapsedMs,
                attribute.ErrorThresholdMs);
            return;
        }

        if (elapsedMs >= attribute.WarningThresholdMs)
        {
            _logger.LogWarning(
                "Method {ClassName}.{MethodName} is slow: {ElapsedMs} ms (warning threshold: {WarningThresholdMs} ms)",
                className,
                methodName,
                elapsedMs,
                attribute.WarningThresholdMs);
            return;
        }

        _logger.LogDebug(
            "Method {ClassName}.{MethodName} completed in {ElapsedMs} ms",
            className,
            methodName,
            elapsedMs);
    }

    private static bool ShouldSkip(MethodInfo method, Type targetType)
    {
        return method.GetCustomAttribute<NoInterceptAttribute>() is not null
               || targetType.GetCustomAttribute<NoInterceptAttribute>() is not null;
    }
}

