namespace Erp101.Domain.Procurement;

/// <summary>A decision criterion with its relative weight (above zero, up to <see cref="McdmMatrix.MaxWeight"/>; weights are normalised).</summary>
public sealed record McdmCriterion(string Id, string Name, decimal Weight)
{
    public const int IdMaxLength = 40;
    public const int NameMaxLength = 100;
}
