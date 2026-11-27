using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Suppliers.Queries.GetSuppliers;

internal sealed class GetSuppliersQueryHandler(IApplicationDbContext db) : IQueryHandler<GetSuppliersQuery, IReadOnlyList<SupplierListItem>>
{
    public async ValueTask<Result<IReadOnlyList<SupplierListItem>>> Handle(GetSuppliersQuery query, CancellationToken cancellationToken)
    {
        var suppliers = db.Suppliers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            suppliers = suppliers.Where(s =>
                s.Name.Contains(term) || s.Category.Contains(term) || s.ContactPerson.Contains(term) || s.City.Contains(term));
        }

        return await suppliers
            .OrderBy(s => s.Name)
            .Select(s => new SupplierListItem(
                s.Id,
                s.Name,
                s.Category,
                s.Rating,
                s.ContactPerson,
                s.Phone,
                s.Email,
                s.City,
                db.PurchaseRequests.Count(p => p.SupplierId == s.Id || p.Contacts.Any(c => c.SupplierId == s.Id) || p.Quotes.Any(q => q.SupplierId == s.Id)),
                s.CustomFields))
            .ToListAsync(cancellationToken);
    }
}
