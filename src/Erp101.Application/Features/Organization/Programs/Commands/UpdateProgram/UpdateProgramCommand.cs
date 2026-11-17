using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Programs.Common;

namespace Erp101.Application.Features.Organization.Programs.Commands.UpdateProgram;

/// <summary><paramref name="ExpectedVersion"/> comes from If-Match.</summary>
public sealed record UpdateProgramCommand(Guid Id, string Code, string Name, string Description, uint ExpectedVersion)
    : ICommand<ProgramResponse>;
