using Erp101.Application.Abstractions.Authentication;

namespace Erp101.Application.Features.People.Auth.Common;

/// <summary>Result of login, refresh and password change: new tokens plus whether a password change is required.</summary>
public sealed record SessionResult(AuthTokens Tokens, bool MustChangePassword);
