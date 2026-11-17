using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Workstations.Common;

namespace Erp101.Application.Features.Production.Workstations.Queries.GetWorkstationById;

public sealed record GetWorkstationByIdQuery(Guid Id) : IQuery<WorkstationResponse>;
