using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Bom.Reports.Queries.GetBranchReport;

/// <summary>The Excel workbook of one branch of a project's tree: what is done and what remains (spec 16).</summary>
public sealed record GetBranchReportQuery(Guid NodeId) : IQuery<BranchReportFile>;
