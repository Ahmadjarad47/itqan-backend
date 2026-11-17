using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Organization.Programs.Commands.DeleteProgram;

/// <summary>P4: refused while projects are under the program.</summary>
public sealed record DeleteProgramCommand(Guid Id, uint ExpectedVersion) : ICommand;
