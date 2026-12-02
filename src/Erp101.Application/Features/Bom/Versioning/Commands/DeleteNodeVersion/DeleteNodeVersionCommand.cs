using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Bom.Versioning.Commands.DeleteNodeVersion;

/// <summary>Spec 13, C3: a version nobody used. The compatibility rows of it go with it.</summary>
public sealed record DeleteNodeVersionCommand(Guid Id, uint ExpectedVersion) : ICommand;
