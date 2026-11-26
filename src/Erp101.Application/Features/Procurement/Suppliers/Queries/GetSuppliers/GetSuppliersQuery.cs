using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Procurement.Suppliers.Queries.GetSuppliers;

/// <summary>By name. <paramref name="Search"/> matches the name, category, contact person or city.</summary>
public sealed record GetSuppliersQuery(string? Search) : IQuery<IReadOnlyList<SupplierListItem>>;
