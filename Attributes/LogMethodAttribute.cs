using Microsoft.Extensions.Logging;

namespace Lab6.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class LogMethodAttribute : Attribute
{
    public LogLevel Level { get; set; } = LogLevel.Information;
}

