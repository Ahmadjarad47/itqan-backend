using Erp101.Domain.Bom;

namespace Erp101.Application.Abstractions.Reports;

/// <summary>A component that is not done yet and what is missing before it is.</summary>
public sealed record BranchReportRemaining(
    string Branch,
    string Code,
    string Name,
    int Level,
    SourcingDecision? Decision,
    string? OwnerName,
    decimal Progress,
    string Missing);
