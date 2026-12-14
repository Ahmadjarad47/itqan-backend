namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboard;

/// <summary>
/// <c>Total</c> counts every component of every tree; <c>Make</c>, <c>Buy</c>, <c>Assemble</c> and <c>Undecided</c> leave the roots out.
/// </summary>
public sealed record ComponentFigures(int Total, int Make, int Buy, int Undecided, int Assemble);
