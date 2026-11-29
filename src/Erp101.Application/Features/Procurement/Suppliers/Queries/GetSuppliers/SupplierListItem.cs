using System.Text.Json;
namespace Erp101.Application.Features.Procurement.Suppliers.Queries.GetSuppliers;

/// <summary>
/// <paramref name="RequestCount"/>: the purchase requests that use the supplier (a contact, a quote or the chosen one);
/// <paramref name="AwardedCount"/>: those it was chosen for.
/// </summary>
public sealed record SupplierListItem(
    Guid Id,
    string Name,
    string Category,
    int Rating,
    string ContactPerson,
    string Phone,
    string Email,
    string City,
    int RequestCount,
    IReadOnlyDictionary<string, JsonElement> CustomFields,
    uint Version,
    int AwardedCount);
