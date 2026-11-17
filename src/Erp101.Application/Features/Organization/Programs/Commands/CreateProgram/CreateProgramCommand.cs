using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Programs.Common;

namespace Erp101.Application.Features.Organization.Programs.Commands.CreateProgram;

public sealed record CreateProgramCommand(string Code, string Name, string Description) : ICommand<ProgramResponse>;
