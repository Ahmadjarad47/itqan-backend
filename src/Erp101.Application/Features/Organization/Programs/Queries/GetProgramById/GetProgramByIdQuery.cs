using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Programs.Common;

namespace Erp101.Application.Features.Organization.Programs.Queries.GetProgramById;

public sealed record GetProgramByIdQuery(Guid Id) : IQuery<ProgramResponse>;
