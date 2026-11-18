using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetSuggestedMaterialCode;

/// <summary>M1: the code the card form shows for the chosen category and nature.</summary>
public sealed record GetSuggestedMaterialCodeQuery(Guid? CategoryId, Guid? NatureId) : IQuery<SuggestedMaterialCodeResponse>;
