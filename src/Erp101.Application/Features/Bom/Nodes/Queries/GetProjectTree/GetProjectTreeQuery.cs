using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Bom.Nodes.Queries.GetProjectTree;

/// <summary>A project's whole product tree as a flat list, depth first, siblings ordered by code.</summary>
public sealed record GetProjectTreeQuery(Guid ProjectId) : IQuery<ProjectTreeResponse>;
