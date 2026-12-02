namespace Erp101.Api.Endpoints.Bom.Versioning.UpdateNodeVersion;

public sealed record UpdateNodeVersionRequest(string? Description, Guid? MaterialId, bool Retired);
