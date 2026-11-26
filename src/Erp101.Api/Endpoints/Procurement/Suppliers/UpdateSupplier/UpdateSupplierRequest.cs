namespace Erp101.Api.Endpoints.Procurement.Suppliers.UpdateSupplier;

public sealed record UpdateSupplierRequest(
    string? Name,
    string? Category,
    int Rating,
    string? ContactPerson,
    string? Phone,
    string? Email,
    string? City);
