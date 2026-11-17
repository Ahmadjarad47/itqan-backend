using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Auth.Common;

namespace Erp101.Application.Features.People.Auth.Commands.RefreshSession;

/// <summary>Exchanges a refresh token (from the HttpOnly cookie) for a new session.</summary>
public sealed record RefreshSessionCommand(string RefreshToken) : ICommand<SessionResult>;
