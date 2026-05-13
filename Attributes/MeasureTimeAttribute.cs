namespace Lab6.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class MeasureTimeAttribute : Attribute
{
    public int WarningThresholdMs { get; set; } = 1000;

    public int ErrorThresholdMs { get; set; } = 5000;
}

