namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboard;

/// <summary>
/// Requests not yet received, and the late ones. <c>Stages</c> counts requests by their first open stage, one entry per stage
/// in order and a last one for the completed.
/// </summary>
public sealed record PurchaseFigures(int Open, int Late, IReadOnlyList<int> Stages);
