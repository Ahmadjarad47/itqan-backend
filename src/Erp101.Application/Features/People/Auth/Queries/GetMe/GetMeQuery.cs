using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.People.Auth.Queries.GetMe;

/// <summary>The signed-in employee, their department, role and effective permissions.</summary>
public sealed record GetMeQuery : IQuery<MeResponse>;
