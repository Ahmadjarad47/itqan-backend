namespace Erp101.Application.Abstractions.Authentication;

/// <summary>What a refresh token stood for when it was exchanged.</summary>
public sealed record RedeemedToken(Guid EmployeeId, Guid FamilyId, string SecurityStamp);
