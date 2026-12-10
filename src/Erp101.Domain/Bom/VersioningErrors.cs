using Erp101.Domain.Common;

namespace Erp101.Domain.Bom;

/// <summary>Rule numbers refer to docs/modules/13-bom-configurations.md §4.</summary>
public static class VersioningErrors
{
    /// <summary>C1.</summary>
    public static readonly Error NotVariable = Error.Failure(
        "BomNode.NotVariable", "الإصدارات للمكوّن المتغير فقط. صنّف المكوّن كمتغير أولاً.");

    /// <summary>C2.</summary>
    public static readonly Error HasVersions = Error.Conflict(
        "BomNode.HasVersions", "لا يمكن تحويل المكوّن إلى ثابت وله أكثر من إصدار فعّال أو إصدار مستعمل.");

    /// <summary>C4: the new role does not fit a relation the node already has.</summary>
    public static readonly Error HasImpacts = Error.Conflict(
        "BomNode.HasImpacts", "الدور الجديد بيتعارض مع علاقات التأثير الحالية للمكوّن. احذف العلاقات المتعارضة أولاً.");

    /// <summary>The role is needed before a relation can be made (C4).</summary>
    public static readonly Error NoRole = Error.Failure(
        "BomNode.NoRole", "حدّد دور المكوّن (مؤثر أو متأثر أو الاثنين) أولاً.");

    public static readonly Error VersionNotFound = Error.NotFound("NodeVersion.NotFound", "الإصدار غير موجود.");

    /// <summary>C3.</summary>
    public static readonly Error VersionInUse = Error.Conflict(
        "NodeVersion.InUse", "هذا الإصدار مستعمل بتهيئة إنتاج. لا يُحذف، بل يُسحب من الاستعمال.");

    public static readonly Error LastVersion = Error.Failure(
        "NodeVersion.LastVersion", "المكوّن المتغير لازم يضل له إصدار فعّال واحد على الأقل.");

    public static readonly Error MaterialNotFound = Error.NotFound("NodeVersion.MaterialNotFound", "بطاقة المنتج المختارة غير موجودة.");

    public static readonly Error ImpactNotFound = Error.NotFound("NodeImpact.NotFound", "علاقة التأثير غير موجودة.");

    /// <summary>C4.</summary>
    public static readonly Error InvalidRoles = Error.Failure(
        "NodeImpact.InvalidRoles", "العلاقة تكون من مكوّن مؤثر (أو مؤثر ومتأثر) إلى مكوّن متأثر (أو مؤثر ومتأثر)، وبنفس المشروع.");

    /// <summary>C4: a component that is both can sit in a chain, but the chain may not come back to where it started.</summary>
    public static readonly Error Cycle = Error.Failure(
        "NodeImpact.Cycle", "هذه العلاقة بتعمل حلقة: المتأثر بيأثر (مباشرة أو عبر غيره) على المؤثر.");

    public static readonly Error ImpactExists = Error.Conflict("NodeImpact.Exists", "علاقة التأثير بين هذين المكوّنين موجودة.");

    /// <summary>C5.</summary>
    public static readonly Error NotLinked = Error.Failure(
        "Compatibility.NotLinked", "المواءمة بين إصدارين لمكوّنين بينهما علاقة تأثير فقط.");

    /// <summary>C6, C7, C8: <paramref name="missing"/> are the codes of the versions left without a partner.</summary>
    public static Error Incomplete(IEnumerable<string> missing) => Error.Failure(
        "Compatibility.Incomplete", $"المواءمة ناقصة: كل إصدار فعّال لازم يتوافق مع إصدار واحد على الأقل من الطرف الثاني. الناقص: {string.Join("، ", missing)}.");

    /// <summary>Spec 19, K1: the current version is one of the component's own active versions.</summary>
    public static readonly Error NotCurrentCandidate = Error.Validation(
        "NodeVersion.NotCurrentCandidate", "الإصدار الحالي لازم يكون إصداراً فعّالاً من إصدارات هذا المكوّن.");
}
