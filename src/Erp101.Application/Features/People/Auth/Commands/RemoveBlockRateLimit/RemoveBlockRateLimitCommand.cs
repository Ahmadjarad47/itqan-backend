using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.People.Auth.Commands.RemoveBlockRateLimit;

/// <summary>An administrator lifts the sign-in block (too many wrong passwords) from an employee's account.</summary>
public sealed record RemoveBlockRateLimitCommand(Guid Id) : ICommand;
