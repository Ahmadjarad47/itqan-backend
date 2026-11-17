using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Auth.Common;

namespace Erp101.Application.Features.People.Auth.Commands.ChangeMyPassword;

/// <summary>Ends every other session and returns fresh tokens so the current one continues.</summary>
public sealed record ChangeMyPasswordCommand(string CurrentPassword, string NewPassword) : ICommand<SessionResult>;
