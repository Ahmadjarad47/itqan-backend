using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.CustomFields;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.CustomFields.Values.Common;

/// <summary>Finds a record of any of the five customizable kinds, and says which permission reads and which writes its values (spec 08 §3).</summary>
internal static class CustomizableRecords
{
    public static string ViewPermission(CustomFieldEntity entity) => entity switch
    {
        CustomFieldEntity.BomNode => Permissions.ProjectsView,
        CustomFieldEntity.Supplier or CustomFieldEntity.Purchase => Permissions.ProcurementView,
        CustomFieldEntity.Material => Permissions.InventoryView,
        _ => Permissions.ProductionView,
    };

    public static string EditPermission(CustomFieldEntity entity) => entity switch
    {
        CustomFieldEntity.BomNode => Permissions.BomEdit,
        CustomFieldEntity.Supplier => Permissions.SuppliersManage,
        CustomFieldEntity.Purchase => Permissions.ProcurementManage,
        CustomFieldEntity.Material => Permissions.InventoryManage,
        _ => Permissions.RoutingEdit,
    };

    /// <summary>§3: the caller holds <paramref name="permission"/> (403 <c>CustomField.Forbidden</c> otherwise).</summary>
    public static async Task<Result> RequireAsync(IUserContext user, IAccessService access, string permission, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } id)
        {
            return Error.Unauthorized("Auth.Required", "سجّل الدخول أولاً.");
        }

        var current = await access.GetAsync(id, cancellationToken);
        return current?.Has(permission) == true ? Result.Success() : CustomFieldErrors.Forbidden;
    }

    /// <summary>The record, tracked when <paramref name="forChange"/> is true; null when it does not exist.</summary>
    public static async Task<ICustomizable?> LoadAsync(
        IApplicationDbContext db, CustomFieldEntity entity, Guid id, bool forChange, CancellationToken cancellationToken)
    {
        switch (entity)
        {
            case CustomFieldEntity.BomNode:
                return await (forChange ? db.BomNodes : db.BomNodes.AsNoTracking()).SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
            case CustomFieldEntity.Supplier:
                return await (forChange ? db.Suppliers : db.Suppliers.AsNoTracking()).SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
            case CustomFieldEntity.Purchase:
                return await (forChange ? db.PurchaseRequests : db.PurchaseRequests.AsNoTracking()).SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
            case CustomFieldEntity.Material:
                return await (forChange ? db.Materials : db.Materials.AsNoTracking()).SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
            default:
                return await (forChange ? db.Operations : db.Operations.AsNoTracking()).SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
        }
    }

    public static Task<List<FieldDefinition>> DefinitionsAsync(IApplicationDbContext db, CustomFieldEntity entity, CancellationToken cancellationToken) =>
        db.FieldDefinitions.AsNoTracking().Where(d => d.Entity == entity).OrderBy(d => d.Position).ToListAsync(cancellationToken);
}
