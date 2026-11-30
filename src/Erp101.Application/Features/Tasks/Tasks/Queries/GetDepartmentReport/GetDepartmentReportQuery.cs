using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetDepartmentReport;

public sealed record GetDepartmentReportQuery : IQuery<IReadOnlyList<DepartmentTaskReport>>;
