namespace Erp101.Application.Features.People.Auth.Queries.GetMe;

public sealed record MeRole(Guid Id, string Name, string Color, bool IsAdministrator);
