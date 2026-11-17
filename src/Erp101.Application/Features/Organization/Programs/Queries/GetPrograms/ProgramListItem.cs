namespace Erp101.Application.Features.Organization.Programs.Queries.GetPrograms;

public sealed record ProgramListItem(Guid Id, string Code, string Name, string Description, int ProjectCount);
