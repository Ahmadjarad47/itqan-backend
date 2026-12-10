using Erp101.Domain.Common;

namespace Erp101.Domain.Bom;

/// <summary>Rule numbers refer to docs/modules/03-bom.md §4.</summary>
public static class BomNodeErrors
{
    public static readonly Error NotFound = Error.NotFound("BomNode.NotFound", "المكوّن غير موجود.");

    /// <summary>B2.</summary>
    public static readonly Error RootNotDeletable = Error.Failure(
        "BomNode.RootNotDeletable", "لا يمكن حذف المنتج النهائي (المستوى 0). يُحذف مع مشروعه فقط.");

    /// <summary>B4.</summary>
    public static readonly Error CodeTaken = Error.Conflict("BomNode.CodeTaken", "رمز الجزء مستخدم مسبقاً. يجب أن يكون معرّف الجزء فريداً.");

    /// <summary>B7.</summary>
    public static readonly Error OwnerNotFound = Error.Failure("BomNode.OwnerNotFound", "الموظف المسؤول المختار غير موجود.");

    /// <summary>Security review 2026-11-28: a chain deeper than <see cref="BomTree.MaxDepth"/> would make every tree walk (reports, costing) unbounded.</summary>
    public static readonly Error TooDeep = Error.Failure(
        "BomNode.TooDeep", $"لا يمكن إضافة مكوّن تحت المستوى {BomTree.MaxDepth}.");

    /// <summary>Spec 10, I5.</summary>
    public static readonly Error ImageNotFound = Error.NotFound("BomNode.ImageNotFound", "المكوّن ليس له صورة.");

    /// <summary>The units per end product (the quantities along the path multiplied) are bounded.</summary>
    public static readonly Error QuantityTooLarge = Error.Failure(
        "BomNode.QuantityTooLarge", "الكمية لكل منتج نهائي تتجاوز الحد المسموح.");

    /// <summary>Spec 19, T3: the codes the copy would give that already exist.</summary>
    public static Error CodesTaken(IEnumerable<string> codes) => Error.Conflict(
        "BomNode.CodesTaken", $"رموز المكوّنات التالية مستخدمة مسبقاً: {string.Join("، ", codes)}. غيّر رمز المشروع.");
}
