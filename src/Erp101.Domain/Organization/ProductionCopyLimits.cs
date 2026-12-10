namespace Erp101.Domain.Organization;

/// <summary>Spec 19, T8: the biggest project a production copy takes.</summary>
public static class ProductionCopyLimits
{
    public const int MaxNodes = 5000;

    public const long MaxFileBytes = 5L * 1024 * 1024 * 1024;
}
