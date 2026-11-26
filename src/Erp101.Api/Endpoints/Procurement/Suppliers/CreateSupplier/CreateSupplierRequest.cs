namespace Erp101.Api.Endpoints.Procurement.Suppliers.CreateSupplier;

public sealed record CreateSupplierRequest(
    string? Name,
    string? Category,
    int Rating,
    string? ContactPerson,
    string? Phone,
    string? Email,
    string? City);
