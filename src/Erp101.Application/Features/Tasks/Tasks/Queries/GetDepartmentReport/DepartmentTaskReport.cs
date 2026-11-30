namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetDepartmentReport;

/// <summary>
/// Every task of one department, the archived ones too. <c>Progress</c> is the average of the tasks' progress;
/// <c>QualityIssues</c> counts the progress entries reported as not sound. Departments without tasks are not listed.
/// </summary>
public sealed record DepartmentTaskReport(
    Guid DepartmentId, string DepartmentName, int Total, int Active, int Completed, decimal CompletedQuantity, int QualityIssues, decimal Progress);
