using Serilog.Core;
using Serilog.Events;

namespace Lab6.Logging;

public sealed class SensitiveDataMaskingEnricher : ILogEventEnricher
{
    private static readonly string[] SensitivePropertyNames =
    {
        "Password",
        "Token",
        "AccessToken",
        "RefreshToken",
        "ApiKey",
        "Secret",
        "Authorization"
    };

    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        if (logEvent is null)
        {
            return;
        }

        foreach (var propertyName in SensitivePropertyNames)
        {
            if (!logEvent.Properties.TryGetValue(propertyName, out var value))
            {
                continue;
            }

            if (value is ScalarValue scalar && scalar.Value is string raw && !string.IsNullOrEmpty(raw))
            {
                var masked = propertyName.Equals("ApiKey", StringComparison.OrdinalIgnoreCase)
                    ? SensitiveDataMaskingHelper.MaskApiKey(raw)
                    : "***REDACTED***";

                logEvent.AddOrUpdateProperty(propertyFactory.CreateProperty(propertyName, masked));
            }
        }

        if (logEvent.Properties.TryGetValue("Email", out var emailValue)
            && emailValue is ScalarValue emailScalar
            && emailScalar.Value is string email
            && !string.IsNullOrWhiteSpace(email))
        {
            logEvent.AddOrUpdateProperty(propertyFactory.CreateProperty("Email", SensitiveDataMaskingHelper.MaskEmail(email)));
        }
    }
}


