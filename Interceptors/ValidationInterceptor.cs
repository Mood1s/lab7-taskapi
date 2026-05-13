using Castle.DynamicProxy;
using Lab6.Attributes;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Lab6.Interceptors;

public sealed class ValidationInterceptor : IInterceptor
{
    private readonly ILogger<ValidationInterceptor> _logger;

    public ValidationInterceptor(ILogger<ValidationInterceptor> logger)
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

        var parameters = method.GetParameters();

        for (var i = 0; i < invocation.Arguments.Length; i++)
        {
            var argument = invocation.Arguments[i];
            var parameter = parameters[i];

            if (argument is null)
            {
                if (RequiresNonNull(parameter))
                {
                    _logger.LogWarning("Argument {ParameterName} is null for method {MethodName}", parameter.Name, method.Name);
                    throw new ArgumentNullException(parameter.Name, $"Parameter '{parameter.Name}' in method '{method.Name}' cannot be null.");
                }

                continue;
            }

            ValidateArgument(argument, parameter.Name ?? $"arg{i}");
        }

        invocation.Proceed();
    }

    private static bool RequiresNonNull(ParameterInfo parameter)
    {
        if (parameter.GetCustomAttribute<RequiredAttribute>() is not null)
        {
            return true;
        }

        if (parameter.HasDefaultValue)
        {
            return false;
        }

        var type = parameter.ParameterType;

        if (Nullable.GetUnderlyingType(type) is not null)
        {
            return false;
        }

        if (type.IsValueType)
        {
            return true;
        }

        var nullableContext = new NullabilityInfoContext();
        var nullability = nullableContext.Create(parameter);
        return nullability.WriteState == NullabilityState.NotNull;
    }

    private void ValidateArgument(object argument, string parameterName)
    {
        if (argument is string)
        {
            return;
        }

        var type = argument.GetType();
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var hasValidationAttributes = properties.Any(property =>
            property.GetCustomAttributes(typeof(ValidationAttribute), true).Length > 0);

        if (!hasValidationAttributes)
        {
            return;
        }

        var validationContext = new ValidationContext(argument);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(argument, validationContext, results, validateAllProperties: true);

        if (isValid)
        {
            return;
        }

        var errors = string.Join("; ", results.Select(result => result.ErrorMessage));
        _logger.LogWarning(
            "Validation failed for parameter {ParameterName} ({ParameterType}): {ValidationErrors}",
            parameterName,
            type.Name,
            errors);

        throw new ValidationException($"Validation failed for parameter '{parameterName}': {errors}");
    }

    private static bool ShouldSkip(MethodInfo method, Type targetType)
    {
        return method.GetCustomAttribute<NoInterceptAttribute>() is not null
               || targetType.GetCustomAttribute<NoInterceptAttribute>() is not null;
    }
}

