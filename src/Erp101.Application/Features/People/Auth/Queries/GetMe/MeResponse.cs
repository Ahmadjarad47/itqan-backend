namespace Erp101.Application.Features.People.Auth.Queries.GetMe;

public sealed record MeResponse(
    Guid Id,
    string Name,
    string Title,
    string Email,
    MeDepartment Department,
    MeRole Role,
    IReadOnlyList<string> Permissions,
    bool MustChangePassword);
