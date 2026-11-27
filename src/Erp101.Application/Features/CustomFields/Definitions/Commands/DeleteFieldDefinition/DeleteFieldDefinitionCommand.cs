using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.CustomFields.Definitions.Commands.DeleteFieldDefinition;

/// <summary>F4: the values already stored in records are kept (hidden); deactivating the field is the gentler option.</summary>
public sealed record DeleteFieldDefinitionCommand(Guid Id, uint ExpectedVersion) : ICommand;
