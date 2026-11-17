using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Auth.Common;

namespace Erp101.Application.Features.People.Auth.Commands.Login;

public sealed record LoginCommand(string Email, string Password) : ICommand<SessionResult>;
