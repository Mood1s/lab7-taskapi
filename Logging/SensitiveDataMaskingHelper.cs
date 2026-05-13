using System.Reflection;

namespace Lab6.Logging;

public static class SensitiveDataMaskingHelper
{
    public static string MaskEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            return "***";
        }

        var parts = email.Split('@');
        if (parts.Length != 2)
        {
            return "***";
        }

        return $"{MaskPart(parts[0])}@{MaskPart(parts[1])}";
    }

    public static string MaskApiKey(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return "***";
        }

        if (apiKey.Length <= 8)
        {
            return "****";
        }

        return $"{apiKey[..4]}***{apiKey[^4..]}";
    }

    public static IDictionary<string, object?> ToSanitizedDictionary(object source)
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (source is null)
        {
            return result;
        }

        var properties = source.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (var property in properties)
        {
            if (!property.CanRead)
            {
                continue;
            }

            var value = property.GetValue(source);
            var isSensitive = property.GetCustomAttribute<SensitiveDataAttribute>() is not null;

            if (isSensitive)
            {
                result[property.Name] = "***REDACTED***";
                continue;
            }

            if (value is string stringValue)
            {
                if (property.Name.Contains("Email", StringComparison.OrdinalIgnoreCase))
                {
                    result[property.Name] = MaskEmail(stringValue);
                    continue;
                }

                if (property.Name.Contains("ApiKey", StringComparison.OrdinalIgnoreCase))
                {
                    result[property.Name] = MaskApiKey(stringValue);
                    continue;
                }
            }

            result[property.Name] = value;
        }

        return result;
    }

    private static string MaskPart(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "***";
        }

        if (value.Length == 1)
        {
            return "*";
        }

        if (value.Length == 2)
        {
            return $"{value[0]}*";
        }

        return $"{value[0]}***{value[^1]}";
    }
}


