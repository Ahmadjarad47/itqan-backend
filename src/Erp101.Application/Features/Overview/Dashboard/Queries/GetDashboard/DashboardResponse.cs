namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboard;

/// <summary>A section is null when the caller may not see it, so a zero always means zero.</summary>
public sealed record DashboardResponse(
    ProjectFigures? Projects,
    ComponentFigures? Components,
    PurchaseFigures? Purchases,
    OperationFigures? Operations,
    TaskFigures? Tasks);
