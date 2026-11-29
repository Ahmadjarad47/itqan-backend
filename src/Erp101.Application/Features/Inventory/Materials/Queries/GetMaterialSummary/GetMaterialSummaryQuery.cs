using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialSummary;

/// <summary>The figures above the product cards list, over every card (not only a page of them).</summary>
public sealed record GetMaterialSummaryQuery : IQuery<MaterialSummaryResponse>;
