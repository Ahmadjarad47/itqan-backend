using System.Text.Json;
namespace Erp101.Application.Features.Procurement.Suppliers.Common;

public sealed record SupplierResponse(
    Guid Id,
    string Name,
    string Category,
    int Rating,
    string ContactPerson,
    string Phone,
    string Email,
    string City,
    DateTimeOffset CreatedAt,
    uint Version,
    IReadOnlyDictionary<string, JsonElement> CustomFields);
