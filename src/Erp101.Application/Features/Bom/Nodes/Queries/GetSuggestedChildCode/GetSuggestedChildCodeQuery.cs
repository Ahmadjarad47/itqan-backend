using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Bom.Nodes.Queries.GetSuggestedChildCode;

/// <summary>B5: the code the add-component form shows before the user types one.</summary>
public sealed record GetSuggestedChildCodeQuery(Guid ParentId) : IQuery<SuggestedCodeResponse>;
