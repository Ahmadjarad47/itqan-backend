using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Auth.Common;

namespace Erp101.Application.Features.People.Auth.Commands.Login;

/// <param name="Email">The sign-in email.</param>
/// <param name="Password">The password to check.</param>
/// <param name="Client">Where the request comes from (see the API's ClientNetwork); attempts are limited per client.</param>
public sealed record LoginCommand(string Email, string Password, string Client) : ICommand<SessionResult>;
