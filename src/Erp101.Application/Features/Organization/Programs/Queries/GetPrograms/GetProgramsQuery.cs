using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Organization.Programs.Queries.GetPrograms;

/// <summary>Every program by code, with its project count.</summary>
public sealed record GetProgramsQuery : IQuery<IReadOnlyList<ProgramListItem>>;
