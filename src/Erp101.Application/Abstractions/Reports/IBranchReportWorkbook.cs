namespace Erp101.Application.Abstractions.Reports;

/// <summary>Turns a <see cref="BranchReport"/> into an .xlsx file. The Excel library lives in Infrastructure.</summary>
public interface IBranchReportWorkbook
{
    byte[] Write(BranchReport report);
}
