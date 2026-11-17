using Erp101.Domain.Common;

namespace Erp101.Application.Features.Organization.Company.Common;

internal static class CompanyErrors
{
    /// <summary>The seed always creates the row; missing means the database was not seeded.</summary>
    public static readonly Error NotSeeded = Error.NotFound("Company.NotFound", "بيانات الشركة غير موجودة. شغّل تهيئة البيانات الأولية.");
}
