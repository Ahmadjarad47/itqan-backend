namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary>
/// What the product tree says about a component request, read when asked (T3). <paramref name="ProductName"/> is the project's
/// name. The specification files are the component's own: download them from <c>/files/{id}/content</c>.
/// </summary>
public sealed record PurchaseComponentResponse(
    string Code,
    string Name,
    string ProductName,
    IReadOnlyList<ComponentFileResponse> SpecificationFiles);
