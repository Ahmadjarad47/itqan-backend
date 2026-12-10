namespace Erp101.Application.Abstractions.Office;

/// <summary>What a valid Office link token says: the file it is bound to and the employee who opened the session.</summary>
public sealed record OfficeTokenClaims(Guid FileId, Guid UserId);
