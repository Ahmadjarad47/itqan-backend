using Erp101.Domain.People;

namespace Erp101.Api.Endpoints.Procurement;

/// <summary>OpenAPI groups of part 06, as shown on /docs.</summary>
internal static class ProcurementTags
{
    public const string Suppliers = "Procurement: Suppliers";
    public const string Purchases = "Procurement: Purchase requests";
    public const string Supply = "Procurement: Supply suggestions";

    /// <summary>Who reads the suppliers: procurement, and warehouse staff who record what a supplier delivered.</summary>
    public const string SupplierReaders = Permissions.ProcurementView + "|" + Permissions.InventoryView;
}
