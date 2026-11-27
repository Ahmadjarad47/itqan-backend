using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Suppliers.Common;

internal static class SupplierMapping
{
    public static SupplierResponse ToResponse(this Supplier s) =>
        new(s.Id, s.Name, s.Category, s.Rating, s.ContactPerson, s.Phone, s.Email, s.City, s.CreatedAt, s.Version, s.CustomFields);
}
