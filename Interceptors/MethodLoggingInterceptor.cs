using Castle.DynamicProxy;
using Lab6.Attributes;
using Microsoft.Extensions.Logging;
using System.Reflection;

namespace Lab6.Interceptors;

public sealed class MethodLoggingInterceptor : IInterceptor
{
    private readonly ILogger<MethodLoggingInterceptor> _logger;

    public MethodLoggingInterceptor(ILogger<MethodLoggingInterceptor> logger)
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

        var logAttribute = method.GetCustomAttribute<LogMethodAttribute>()
            ?? targetType.GetCustomAttribute<LogMethodAttribute>();

        if (logAttribute is null)
        {
            invocation.Proceed();
            return;
        }

        var methodName = method.Name;
        var className = targetType.Name;

        _logger.Log(
            logAttribute.Level,
            "Calling {ClassName}.{MethodName} with args: {@Arguments}",
            className,
            methodName,
            invocation.Arguments);

        try
        {
            invocation.Proceed();

            if (invocation.Method.ReturnType == typeof(Task))
            {
                if (invocation.ReturnValue is not Task task)
                {
                    throw new InvalidOperationException($"Expected Task return value for method {className}.{methodName}.");
                }

                invocation.ReturnValue = LogTaskAsync(task, className, methodName, logAttribute.Level);
                return;
            }

            if (invocation.Method.ReturnType.IsGenericType
                && invocation.Method.ReturnType.GetGenericTypeDefinition() == typeof(Task<>))
            {
                var resultType = invocation.Method.ReturnType.GetGenericArguments()[0];
                var handleMethod = GetType()
                    .GetMethod(nameof(LogTaskWithResultAsync), BindingFlags.NonPublic | BindingFlags.Instance)!
                    .MakeGenericMethod(resultType);

                invocation.ReturnValue = handleMethod.Invoke(this, [invocation.ReturnValue, className, methodName, logAttribute.Level])!;
                return;
            }

            _logger.Log(logAttribute.Level, "Completed {ClassName}.{MethodName} with result: {@Result}", className, methodName, invocation.ReturnValue);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in {ClassName}.{MethodName}", className, methodName);
            throw;
        }
    }

    private async Task LogTaskAsync(Task task, string className, string methodName, LogLevel level)
    {
        try
        {
            await task;
            _logger.Log(level, "Completed {ClassName}.{MethodName}", className, methodName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in async method {ClassName}.{MethodName}", className, methodName);
            throw;
        }
    }

    private async Task<T> LogTaskWithResultAsync<T>(Task<T> task, string className, string methodName, LogLevel level)
    {
        try
        {
            var result = await task;
            _logger.Log(level, "Completed {ClassName}.{MethodName} with result: {@Result}", className, methodName, result);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in async method {ClassName}.{MethodName}", className, methodName);
            throw;
        }
    }

    private static bool ShouldSkip(MethodInfo method, Type targetType)
    {
        return method.GetCustomAttribute<NoInterceptAttribute>() is not null
               || targetType.GetCustomAttribute<NoInterceptAttribute>() is not null;
    }
}

