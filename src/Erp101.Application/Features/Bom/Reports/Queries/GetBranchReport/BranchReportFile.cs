namespace Erp101.Application.Features.Bom.Reports.Queries.GetBranchReport;

/// <summary>The generated workbook and the name it is downloaded as.</summary>
public sealed record BranchReportFile(string FileName, byte[] Content);
