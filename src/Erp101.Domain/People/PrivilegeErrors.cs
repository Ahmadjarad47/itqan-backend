using Erp101.Domain.Common;

namespace Erp101.Domain.People;

/// <summary>Rule R12 (docs/modules/01-organization.md): nobody gives out, or acts on, permissions they do not hold.</summary>
public static class PrivilegeErrors
{
    public static readonly Error BeyondOwnPermissions = Error.Forbidden(
        "People.BeyondOwnPermissions", "لا يمكنك منح أو تعديل صلاحيات لا تملكها.");
}
