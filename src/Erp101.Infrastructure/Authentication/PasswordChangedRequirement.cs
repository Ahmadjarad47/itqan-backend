using Microsoft.AspNetCore.Authorization;

namespace Erp101.Infrastructure.Authentication;

/// <summary>Part of the default policy, so it covers every signed-in endpoint and the live hub.</summary>
public sealed class PasswordChangedRequirement : IAuthorizationRequirement;
