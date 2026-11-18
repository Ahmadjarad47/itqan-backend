using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialById;

public sealed record GetMaterialByIdQuery(Guid Id) : IQuery<MaterialResponse>;
