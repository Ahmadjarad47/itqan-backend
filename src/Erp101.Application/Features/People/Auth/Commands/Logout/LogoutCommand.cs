using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.People.Auth.Commands.Logout;

/// <summary>Revokes the refresh token of the current session, if the cookie was sent.</summary>
public sealed record LogoutCommand(string? RefreshToken) : ICommand;
