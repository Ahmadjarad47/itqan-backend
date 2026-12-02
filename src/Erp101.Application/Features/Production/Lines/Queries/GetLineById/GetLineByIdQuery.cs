using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Lines.Common;

namespace Erp101.Application.Features.Production.Lines.Queries.GetLineById;

public sealed record GetLineByIdQuery(Guid Id) : IQuery<LineResponse>;
