namespace Lab6.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class NoInterceptAttribute : Attribute
{
}

